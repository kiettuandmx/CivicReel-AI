import json
from pathlib import Path

import pytest

from tts.contracts import PlanValidationError, load_video_plan


PROJECT_ROOT = Path(__file__).resolve().parents[2]


def test_load_video_plan_returns_three_narrations():
    plan = load_video_plan(PROJECT_ROOT / "video-plan.sample.json")

    assert [scene.id for scene in plan.scenes] == [
        "scene-01",
        "scene-02",
        "scene-03",
    ]
    assert all(scene.narration.strip() for scene in plan.scenes)
    assert plan.fps == 30


def test_load_video_plan_rejects_missing_narration(tmp_path):
    source = json.loads(
        (PROJECT_ROOT / "video-plan.sample.json").read_text(encoding="utf-8")
    )
    del source["scenes"][1]["narration"]
    invalid_path = tmp_path / "invalid-plan.json"
    invalid_path.write_text(
        json.dumps(source, ensure_ascii=False),
        encoding="utf-8",
    )

    with pytest.raises(PlanValidationError, match="narration"):
        load_video_plan(invalid_path)
