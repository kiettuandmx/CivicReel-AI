import hashlib
import json
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf

from tts.audio_validation import AudioValidationError, inspect_wav
from tts.contracts import load_video_plan
from tts.synthesize import (
    SelectedVoiceError,
    load_selected_voice,
    synthesize_all,
    synthesize_scenes,
    write_audio_manifest,
)


PROJECT_ROOT = Path(__file__).resolve().parents[2]
PLAN = load_video_plan(PROJECT_ROOT / "video-plan.sample.json")


class FakeSynthesizer:
    sample_rate = 48_000

    def __init__(self, seconds_by_scene, *, unreadable=False):
        self.seconds_by_scene = iter(seconds_by_scene)
        self.unreadable = unreadable
        self.infer_texts = []

    def infer(self, text, *, voice, style):
        assert voice == "Quang Sơn"
        assert style == "tu_nhien"
        self.infer_texts.append(text)
        seconds = next(self.seconds_by_scene)
        if seconds is None:
            return np.array([], dtype=np.float32)
        frame_count = int(self.sample_rate * seconds)
        timeline = np.arange(frame_count, dtype=np.float32) / self.sample_rate
        return (0.2 * np.sin(2 * np.pi * 440 * timeline)).astype(np.float32)

    def save(self, audio, output_path):
        if self.unreadable:
            output_path.write_text("not a WAV", encoding="utf-8")
            return
        sf.write(output_path, audio, self.sample_rate)


def test_synthesize_writes_one_manifest_entry_per_scene(tmp_path):
    fake = FakeSynthesizer([1.2, 2.1, 2.8])

    manifest = synthesize_all(PLAN, "Quang Sơn", fake, tmp_path)

    assert [item["file"] for item in manifest["scenes"]] == [
        "audio/scene-01.wav",
        "audio/scene-02.wav",
        "audio/scene-03.wav",
    ]
    assert [item["durationInFrames"] for item in manifest["scenes"]] == [
        36,
        63,
        84,
    ]
    assert manifest["totalDurationSeconds"] == pytest.approx(6.1)
    assert manifest["voice"] == "Quang Sơn"
    assert manifest["style"] == "tu_nhien"
    assert manifest["model"] == {
        "package": "vieneu",
        "packageVersion": "3.2.3",
        "repository": "pnnbao-ump/VieNeu-TTS-v3-Turbo",
        "revision": "75ff82a72f54d55ed389e1eeb12041d3c4bac7d4",
        "backend": "onnx-cpu-int8",
    }


def test_load_selected_voice_rejects_missing_file(tmp_path):
    with pytest.raises(SelectedVoiceError, match="missing"):
        load_selected_voice(tmp_path / "selected-voice.json")


def test_load_selected_voice_rejects_changed_style(tmp_path):
    selected_path = tmp_path / "selected-voice.json"
    selected_path.write_text(
        json.dumps({"voice": "Quang Sơn", "style": "other"}),
        encoding="utf-8",
    )

    with pytest.raises(SelectedVoiceError, match="tu_nhien"):
        load_selected_voice(selected_path)


def test_load_selected_voice_rejects_changed_voice(tmp_path):
    selected_path = tmp_path / "selected-voice.json"
    selected_path.write_text(
        json.dumps({"voice": "Phạm Tuyên", "style": "tu_nhien"}),
        encoding="utf-8",
    )

    with pytest.raises(SelectedVoiceError, match="Quang Sơn"):
        load_selected_voice(selected_path)


def test_synthesize_rejects_empty_output(tmp_path):
    fake = FakeSynthesizer([None, 1.0, 1.0])

    with pytest.raises(AudioValidationError, match="scene-01"):
        synthesize_all(PLAN, "Quang Sơn", fake, tmp_path)


def test_synthesize_rejects_unreadable_wav(tmp_path):
    fake = FakeSynthesizer([1.0, 1.0, 1.0], unreadable=True)

    with pytest.raises(AudioValidationError, match="unreadable"):
        synthesize_all(PLAN, "Quang Sơn", fake, tmp_path)


def test_synthesize_rejects_scene_over_frame_budget_without_trimming(tmp_path):
    fake = FakeSynthesizer([4.51, 1.0, 1.0])

    with pytest.raises(AudioValidationError, match="scene-01.wav"):
        synthesize_all(PLAN, "Quang Sơn", fake, tmp_path)

    info = inspect_wav(tmp_path / "scene-01.wav")
    assert info.duration_seconds == pytest.approx(4.51)


def test_synthesize_rejects_total_over_fifteen_seconds(tmp_path):
    fake = FakeSynthesizer([5.0, 5.0, 5.01])

    with pytest.raises(AudioValidationError, match="15-second total"):
        synthesize_all(PLAN, "Quang Sơn", fake, tmp_path)


def test_write_audio_manifest_serializes_validated_result(tmp_path):
    manifest = synthesize_all(
        PLAN,
        "Quang Sơn",
        FakeSynthesizer([1.0, 1.0, 1.0]),
        tmp_path / "audio",
    )
    manifest_path = tmp_path / "audio-manifest.json"

    write_audio_manifest(manifest, manifest_path)

    assert json.loads(manifest_path.read_text(encoding="utf-8")) == manifest


def test_synthesize_selected_scenes_preserves_scene_02_bytes(tmp_path):
    synthesize_all(
        PLAN,
        "Quang Sơn",
        FakeSynthesizer([1.0, 2.0, 3.0]),
        tmp_path,
    )
    scene_02_path = tmp_path / "scene-02.wav"
    scene_02_hash_before = hashlib.sha256(scene_02_path.read_bytes()).hexdigest()
    selective = FakeSynthesizer([1.5, 2.5])

    manifest = synthesize_scenes(
        PLAN,
        "Quang Sơn",
        selective,
        tmp_path,
        scene_ids={"scene-01", "scene-03"},
    )

    assert selective.infer_texts == [
        "Ma túy hủy hoại sức khỏe. Và cả tương lai.",
        (
            "Hãy bảo vệ bản thân và bạn bè. "
            "Gặp nguy cơ, hãy tìm người đáng tin cậy."
        ),
    ]
    assert hashlib.sha256(scene_02_path.read_bytes()).hexdigest() == (
        scene_02_hash_before
    )
    assert [item["durationInFrames"] for item in manifest["scenes"]] == [
        45,
        60,
        75,
    ]
