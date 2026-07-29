"""Generate deterministic audition WAVs for the approved male presets."""

from pathlib import Path
import re
import unicodedata
from typing import Any

from tts.audio_validation import AudioValidationError, inspect_wav
from tts.vieneu_adapter import CANDIDATE_VOICES, load_engine


AUDITION_TEXT = "Bản lĩnh là biết nói không, chủ động tránh xa ma túy."
PROJECT_ROOT = Path(__file__).resolve().parents[1]
MODEL_DIR = (
    PROJECT_ROOT / "tts" / ".models" / "VieNeu-TTS-v3-Turbo-75ff82a7"
)
OUTPUT_DIR = PROJECT_ROOT / "public" / "audio" / "voice-samples"


class VoiceNotFoundError(ValueError):
    """Raised when the locked VieNeu package lacks an approved preset."""


def slugify_voice(voice: str) -> str:
    normalized = unicodedata.normalize("NFKD", voice).replace("đ", "d").replace(
        "Đ", "D"
    )
    ascii_name = normalized.encode("ascii", "ignore").decode("ascii").lower()
    return re.sub(r"[^a-z0-9]+", "-", ascii_name).strip("-")


def voice_sample_path(output_dir: Path, voice: str) -> Path:
    return output_dir / f"{slugify_voice(voice)}.wav"


def generate_auditions(engine: Any, output_dir: Path) -> list[Path]:
    available_ids = {voice_id for _, voice_id in engine.list_preset_voices()}
    for voice in CANDIDATE_VOICES:
        if voice not in available_ids:
            raise VoiceNotFoundError(f"Preset voice not found: {voice}")

    output_dir.mkdir(parents=True, exist_ok=True)
    generated = []
    for voice in CANDIDATE_VOICES:
        audio = engine.infer(AUDITION_TEXT, voice=voice, style="tu_nhien")
        if audio is None or len(audio) == 0:
            raise AudioValidationError(f"VieNeu returned empty audio for {voice}")
        target = voice_sample_path(output_dir, voice)
        engine.save(audio, target)
        inspect_wav(target)
        generated.append(target)
    return generated


def main() -> None:
    engine = load_engine(MODEL_DIR)
    for path in generate_auditions(engine, OUTPUT_DIR):
        print(path)


if __name__ == "__main__":
    main()
