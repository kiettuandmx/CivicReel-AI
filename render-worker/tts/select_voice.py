"""Select one validated VieNeu audition without automatic fallback."""

import json
from pathlib import Path
from typing import Callable

from tts.audio_validation import AudioValidationError, inspect_wav
from tts.audition import OUTPUT_DIR, PROJECT_ROOT, voice_sample_path
from tts.vieneu_adapter import CANDIDATE_VOICES


SELECTED_VOICE_PATH = PROJECT_ROOT / "selected-voice.json"


class VoiceSelectionError(ValueError):
    """Raised when a requested preset has no valid audition WAV."""


def available_voice_samples(samples_dir: Path) -> dict[str, Path]:
    valid = {}
    for voice in CANDIDATE_VOICES:
        path = voice_sample_path(samples_dir, voice)
        try:
            inspect_wav(path)
        except AudioValidationError:
            continue
        valid[voice] = path
    return valid


def select_voice(
    samples_dir: Path,
    output_path: Path,
    *,
    prompt: Callable[[str], str] = input,
) -> dict[str, str]:
    valid_samples = available_voice_samples(samples_dir)
    if not valid_samples:
        raise VoiceSelectionError("No valid VieNeu audition WAV is available")

    names = ", ".join(valid_samples)
    selected_name = prompt(f"Chọn chính xác một giọng ({names}): ").strip()
    if selected_name not in CANDIDATE_VOICES:
        raise VoiceSelectionError(f"Unknown preset voice: {selected_name}")
    if selected_name not in valid_samples:
        raise VoiceSelectionError(
            f"Preset voice has no valid audition WAV: {selected_name}"
        )

    selected = {"voice": selected_name, "style": "tu_nhien"}
    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_text(
        json.dumps(selected, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    return selected


def main() -> None:
    selected = select_voice(OUTPUT_DIR, SELECTED_VOICE_PATH)
    print(f"Đã chọn: {selected['voice']}")


if __name__ == "__main__":
    main()
