"""Locked VieNeu-TTS v3 Turbo model loading for the local PoC."""

from pathlib import Path
from typing import Any

from huggingface_hub import snapshot_download
from vieneu import Vieneu


MODEL_REPOSITORY = "pnnbao-ump/VieNeu-TTS-v3-Turbo"
MODEL_REVISION = "75ff82a72f54d55ed389e1eeb12041d3c4bac7d4"
CANDIDATE_VOICES = ("Phạm Tuyên", "Xuân Vĩnh", "Quang Sơn")


class ModelLoadError(RuntimeError):
    """Raised when the exact locked VieNeu model cannot be loaded."""


def _locked_model_description() -> str:
    return f"{MODEL_REPOSITORY}@{MODEL_REVISION}"


def ensure_model(model_dir: Path) -> Path:
    model_dir.mkdir(parents=True, exist_ok=True)
    try:
        snapshot_download(
            repo_id=MODEL_REPOSITORY,
            revision=MODEL_REVISION,
            local_dir=str(model_dir),
        )
    except Exception as error:
        raise ModelLoadError(
            f"Cannot download locked VieNeu model {_locked_model_description()}: "
            f"{error}"
        ) from error
    return model_dir


def load_engine(model_dir: Path) -> Any:
    local_model = ensure_model(model_dir)
    try:
        return Vieneu(
            mode="v3turbo",
            backbone_repo=str(local_model),
            onnx_dir=str(local_model / "onnx_int8"),
            backend="onnx",
            device="cpu",
            precision="int8",
        )
    except Exception as error:
        raise ModelLoadError(
            f"Cannot initialize locked VieNeu model "
            f"{_locked_model_description()}: {error}"
        ) from error
