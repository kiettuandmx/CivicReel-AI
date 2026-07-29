"""Generate the three approved CivicReel narration WAVs and manifest."""

import argparse
import json
import math
from pathlib import Path
from typing import Any

from tts.audio_validation import (
    AudioValidationError,
    WavInfo,
    inspect_wav,
    validate_scene_audio,
)
from tts.contracts import VideoPlan, load_video_plan
from tts.vieneu_adapter import (
    MODEL_REPOSITORY,
    MODEL_REVISION,
    load_engine,
)


PROJECT_ROOT = Path(__file__).resolve().parents[1]
VIDEO_PLAN_PATH = PROJECT_ROOT / "video-plan.sample.json"
SELECTED_VOICE_PATH = PROJECT_ROOT / "selected-voice.json"
AUDIO_DIR = PROJECT_ROOT / "public" / "audio"
AUDIO_MANIFEST_PATH = PROJECT_ROOT / "audio-manifest.json"
MODEL_DIR = (
    PROJECT_ROOT / "tts" / ".models" / "VieNeu-TTS-v3-Turbo-75ff82a7"
)
APPROVED_VOICE = "Quang Sơn"
APPROVED_STYLE = "tu_nhien"


class SelectedVoiceError(ValueError):
    """Raised when the approved voice selection is missing or changed."""


def load_selected_voice(path: Path) -> str:
    if not path.is_file():
        raise SelectedVoiceError(f"Selected voice file is missing: {path}")
    try:
        selected = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as error:
        raise SelectedVoiceError(f"Selected voice file is unreadable: {path}") from error

    if not isinstance(selected, dict):
        raise SelectedVoiceError("Selected voice must be a JSON object")
    if selected.get("voice") != APPROVED_VOICE:
        raise SelectedVoiceError(
            f"Selected voice must remain {APPROVED_VOICE}: {selected.get('voice')}"
        )
    if selected.get("style") != APPROVED_STYLE:
        raise SelectedVoiceError(
            f"Selected voice style must remain {APPROVED_STYLE}: "
            f"{selected.get('style')}"
        )
    return APPROVED_VOICE


def duration_to_frames(seconds: float, fps: int = 30) -> int:
    return math.ceil(seconds * fps)


def build_audio_manifest(
    plan: VideoPlan,
    infos: list[WavInfo],
    voice: str,
) -> dict[str, Any]:
    scenes = []
    for scene, info in zip(plan.scenes, infos, strict=True):
        scenes.append(
            {
                "id": scene.id,
                "file": f"audio/{info.path.name}",
                "durationSeconds": info.duration_seconds,
                "durationInFrames": duration_to_frames(
                    info.duration_seconds,
                    plan.fps,
                ),
                "sampleRate": info.sample_rate,
            }
        )

    return {
        "version": 1,
        "sampleRate": 48_000,
        "voice": voice,
        "style": APPROVED_STYLE,
        "model": {
            "package": "vieneu",
            "packageVersion": "3.2.3",
            "repository": MODEL_REPOSITORY,
            "revision": MODEL_REVISION,
            "backend": "onnx-cpu-int8",
        },
        "totalDurationSeconds": sum(
            info.duration_seconds for info in infos
        ),
        "scenes": scenes,
    }


def synthesize_all(
    plan: VideoPlan,
    voice: str,
    synthesizer: Any,
    audio_dir: Path,
) -> dict[str, Any]:
    return synthesize_scenes(
        plan,
        voice,
        synthesizer,
        audio_dir,
        scene_ids={scene.id for scene in plan.scenes},
    )


def synthesize_scenes(
    plan: VideoPlan,
    voice: str,
    synthesizer: Any,
    audio_dir: Path,
    *,
    scene_ids: set[str],
) -> dict[str, Any]:
    known_scene_ids = {scene.id for scene in plan.scenes}
    unknown_scene_ids = scene_ids - known_scene_ids
    if unknown_scene_ids:
        raise AudioValidationError(
            f"Unknown scene IDs: {', '.join(sorted(unknown_scene_ids))}"
        )

    audio_dir.mkdir(parents=True, exist_ok=True)
    infos = []
    for index, scene in enumerate(plan.scenes, start=1):
        target = audio_dir / f"scene-{index:02d}.wav"
        if scene.id in scene_ids:
            waveform = synthesizer.infer(
                scene.narration,
                voice=voice,
                style=APPROVED_STYLE,
            )
            if waveform is None or len(waveform) == 0:
                raise AudioValidationError(
                    f"VieNeu returned empty audio for {scene.id}"
                )
            synthesizer.save(waveform, target)
        infos.append(inspect_wav(target))

    validate_scene_audio(infos)
    return build_audio_manifest(plan, infos, voice)


def write_audio_manifest(manifest: dict[str, Any], path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary_path = path.with_name(f".{path.name}.tmp")
    temporary_path.write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    temporary_path.replace(path)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--scene",
        action="append",
        choices=("scene-01", "scene-02", "scene-03"),
        dest="scene_ids",
    )
    arguments = parser.parse_args()

    plan = load_video_plan(VIDEO_PLAN_PATH)
    voice = load_selected_voice(SELECTED_VOICE_PATH)
    synthesizer = load_engine(MODEL_DIR)
    selected_scene_ids = (
        set(arguments.scene_ids)
        if arguments.scene_ids
        else {scene.id for scene in plan.scenes}
    )
    manifest = synthesize_scenes(
        plan,
        voice,
        synthesizer,
        AUDIO_DIR,
        scene_ids=selected_scene_ids,
    )
    write_audio_manifest(manifest, AUDIO_MANIFEST_PATH)
    for scene in manifest["scenes"]:
        print(
            f"{scene['id']}: {scene['durationSeconds']:.3f}s "
            f"({scene['durationInFrames']} frames)"
        )
    print(f"total: {manifest['totalDurationSeconds']:.3f}s")


if __name__ == "__main__":
    main()
