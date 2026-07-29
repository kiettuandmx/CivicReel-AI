"""Strict input contracts shared by the local TTS commands."""

from dataclasses import dataclass
import json
from pathlib import Path
from typing import Any

from jsonschema import Draft202012Validator


class PlanValidationError(ValueError):
    """Raised when the static video plan is missing required TTS inputs."""


@dataclass(frozen=True)
class ScenePlan:
    id: str
    narration: str


@dataclass(frozen=True)
class VideoPlan:
    fps: int
    scenes: tuple[ScenePlan, ScenePlan, ScenePlan]


VIDEO_PLAN_SCHEMA: dict[str, Any] = {
    "type": "object",
    "required": ["version", "composition", "scenes"],
    "properties": {
        "version": {"const": 1},
        "composition": {
            "type": "object",
            "required": ["fps", "durationInFrames"],
            "properties": {
                "fps": {"const": 30},
                "durationInFrames": {"const": 450},
            },
        },
        "scenes": {
            "type": "array",
            "minItems": 3,
            "maxItems": 3,
            "prefixItems": [
                {
                    "type": "object",
                    "required": ["id", "narration"],
                    "properties": {
                        "id": {"const": "scene-01"},
                        "narration": {"type": "string", "minLength": 1},
                    },
                },
                {
                    "type": "object",
                    "required": ["id", "narration"],
                    "properties": {
                        "id": {"const": "scene-02"},
                        "narration": {"type": "string", "minLength": 1},
                    },
                },
                {
                    "type": "object",
                    "required": ["id", "narration"],
                    "properties": {
                        "id": {"const": "scene-03"},
                        "narration": {"type": "string", "minLength": 1},
                    },
                },
            ],
        },
    },
}


def load_video_plan(path: Path) -> VideoPlan:
    try:
        payload = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as error:
        raise PlanValidationError(f"Cannot read video plan {path}: {error}") from error

    errors = sorted(
        Draft202012Validator(VIDEO_PLAN_SCHEMA).iter_errors(payload),
        key=lambda error: list(error.absolute_path),
    )
    if errors:
        details = "; ".join(
            f"{'.'.join(map(str, error.absolute_path)) or '<root>'}: {error.message}"
            for error in errors
        )
        raise PlanValidationError(f"Invalid video plan: {details}")

    scenes = tuple(
        ScenePlan(id=scene["id"], narration=scene["narration"].strip())
        for scene in payload["scenes"]
    )
    if any(not scene.narration for scene in scenes):
        raise PlanValidationError("Invalid video plan: narration must not be blank")

    return VideoPlan(
        fps=payload["composition"]["fps"],
        scenes=scenes,
    )
