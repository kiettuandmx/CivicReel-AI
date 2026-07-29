from pathlib import Path

import numpy as np
import pytest
import soundfile as sf

from tts.audio_validation import (
    AudioValidationError,
    inspect_wav,
    validate_scene_audio,
)


def write_test_wav(
    path: Path,
    *,
    sample_rate: int = 48_000,
    seconds: float = 1.0,
    silent: bool = False,
) -> Path:
    frame_count = int(sample_rate * seconds)
    if silent:
        samples = np.zeros(frame_count, dtype=np.float32)
    else:
        timeline = np.arange(frame_count, dtype=np.float32) / sample_rate
        samples = (0.2 * np.sin(2 * np.pi * 440 * timeline)).astype(np.float32)
    sf.write(path, samples, sample_rate)
    return path


def test_inspect_wav_accepts_non_silent_48khz_audio(tmp_path):
    info = inspect_wav(write_test_wav(tmp_path / "valid.wav", seconds=1.25))

    assert info.sample_rate == 48_000
    assert info.duration_seconds == pytest.approx(1.25)
    assert info.peak > 0.1


def test_inspect_wav_rejects_wrong_sample_rate(tmp_path):
    path = write_test_wav(tmp_path / "wrong.wav", sample_rate=24_000)

    with pytest.raises(AudioValidationError, match="48000"):
        inspect_wav(path)


@pytest.mark.parametrize("kind", ["missing", "empty", "unreadable", "silent"])
def test_inspect_wav_rejects_invalid_audio(tmp_path, kind):
    path = tmp_path / f"{kind}.wav"
    if kind == "empty":
        path.touch()
    elif kind == "unreadable":
        path.write_text("not a wav", encoding="utf-8")
    elif kind == "silent":
        write_test_wav(path, silent=True)

    with pytest.raises(AudioValidationError):
        inspect_wav(path)


def test_validate_scene_audio_requires_exactly_three_files(tmp_path):
    infos = [
        inspect_wav(write_test_wav(tmp_path / f"scene-{index}.wav"))
        for index in range(2)
    ]

    with pytest.raises(AudioValidationError, match="exactly three"):
        validate_scene_audio(infos)


def test_validate_scene_audio_rejects_scene_over_its_frame_budget(tmp_path):
    infos = [
        inspect_wav(write_test_wav(tmp_path / "scene-1.wav", seconds=4.51)),
        inspect_wav(write_test_wav(tmp_path / "scene-2.wav", seconds=1.0)),
        inspect_wav(write_test_wav(tmp_path / "scene-3.wav", seconds=1.0)),
    ]

    with pytest.raises(AudioValidationError, match="scene-1.wav"):
        validate_scene_audio(infos)


def test_validate_scene_audio_accepts_scene_three_up_to_six_seconds(tmp_path):
    infos = [
        inspect_wav(write_test_wav(tmp_path / "scene-1.wav", seconds=2.88)),
        inspect_wav(write_test_wav(tmp_path / "scene-2.wav", seconds=3.36)),
        inspect_wav(write_test_wav(tmp_path / "scene-3.wav", seconds=5.12)),
    ]

    validate_scene_audio(infos)


def test_validate_scene_audio_rejects_total_over_fifteen_seconds(tmp_path):
    infos = [
        inspect_wav(write_test_wav(tmp_path / "scene-1.wav", seconds=4.5)),
        inspect_wav(write_test_wav(tmp_path / "scene-2.wav", seconds=4.5)),
        inspect_wav(write_test_wav(tmp_path / "scene-3.wav", seconds=6.0)),
    ]
    over_budget = list(infos)
    last = over_budget[-1]
    over_budget[-1] = last.__class__(
        path=last.path,
        sample_rate=last.sample_rate,
        frames=last.frames + 1,
        duration_seconds=last.duration_seconds + 0.01,
        peak=last.peak,
    )

    with pytest.raises(AudioValidationError, match="15"):
        validate_scene_audio(over_budget)
