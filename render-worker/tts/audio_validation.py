"""WAV inspection and duration-budget validation for the PoC narration."""

from dataclasses import dataclass
from pathlib import Path

import numpy as np
import soundfile as sf


EXPECTED_SAMPLE_RATE = 48_000
MAX_TOTAL_SECONDS = 15.0
SCENE_FRAME_BUDGETS = (135, 135, 180)
COMPOSITION_FPS = 30
SCENE_SECOND_BUDGETS = tuple(
    frame_budget / COMPOSITION_FPS for frame_budget in SCENE_FRAME_BUDGETS
)


class AudioValidationError(ValueError):
    """Raised when generated narration is unsafe to pass to Remotion."""


@dataclass(frozen=True)
class WavInfo:
    path: Path
    sample_rate: int
    frames: int
    duration_seconds: float
    peak: float


def inspect_wav(path: Path) -> WavInfo:
    if not path.is_file() or path.stat().st_size == 0:
        raise AudioValidationError(f"Audio missing or empty: {path}")

    try:
        data, sample_rate = sf.read(path, dtype="float32")
    except (OSError, RuntimeError, sf.LibsndfileError) as error:
        raise AudioValidationError(f"Audio unreadable: {path}: {error}") from error

    if sample_rate != EXPECTED_SAMPLE_RATE:
        raise AudioValidationError(
            f"Expected 48000 Hz but got {sample_rate}: {path}"
        )
    if data.size == 0 or not np.isfinite(data).all():
        raise AudioValidationError(f"Audio unreadable or empty: {path}")

    peak = float(np.max(np.abs(data)))
    if peak <= 1e-5:
        raise AudioValidationError(f"Audio is silent: {path}")

    frames = len(data)
    return WavInfo(
        path=path,
        sample_rate=sample_rate,
        frames=frames,
        duration_seconds=frames / sample_rate,
        peak=peak,
    )


def validate_scene_audio(infos: list[WavInfo]) -> None:
    if len(infos) != 3:
        raise AudioValidationError(
            f"Expected exactly three scene WAV files, got {len(infos)}"
        )

    total_seconds = sum(info.duration_seconds for info in infos)
    if total_seconds > MAX_TOTAL_SECONDS:
        raise AudioValidationError(
            f"Audio exceeds 15-second total budget: {total_seconds:.3f}s"
        )

    for info, frame_budget, second_budget in zip(
        infos,
        SCENE_FRAME_BUDGETS,
        SCENE_SECOND_BUDGETS,
        strict=True,
    ):
        if info.duration_seconds > second_budget:
            raise AudioValidationError(
                f"Audio exceeds {frame_budget}-frame scene budget: "
                f"{info.path.name}={info.duration_seconds:.3f}s"
            )
