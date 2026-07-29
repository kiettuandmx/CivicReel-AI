import json

import numpy as np
import pytest
import soundfile as sf

from tts import audition, select_voice
from tts import vieneu_adapter as adapter


def test_model_download_uses_locked_revision(monkeypatch, tmp_path):
    calls = []
    monkeypatch.setattr(
        adapter,
        "snapshot_download",
        lambda **kwargs: calls.append(kwargs) or str(tmp_path),
    )

    assert adapter.ensure_model(tmp_path) == tmp_path
    assert calls == [
        {
            "repo_id": "pnnbao-ump/VieNeu-TTS-v3-Turbo",
            "revision": "75ff82a72f54d55ed389e1eeb12041d3c4bac7d4",
            "local_dir": str(tmp_path),
        }
    ]


def test_model_download_error_names_locked_model(monkeypatch, tmp_path):
    def fail_to_download(**_kwargs):
        raise RuntimeError("model download failed")

    monkeypatch.setattr(adapter, "snapshot_download", fail_to_download)

    with pytest.raises(adapter.ModelLoadError) as raised:
        adapter.ensure_model(tmp_path)

    message = str(raised.value)
    assert "pnnbao-ump/VieNeu-TTS-v3-Turbo" in message
    assert "75ff82a72f54d55ed389e1eeb12041d3c4bac7d4" in message


def test_load_engine_forces_locked_cpu_onnx_configuration(monkeypatch, tmp_path):
    sentinel = object()
    calls = []
    monkeypatch.setattr(adapter, "ensure_model", lambda model_dir: model_dir)
    monkeypatch.setattr(
        adapter,
        "Vieneu",
        lambda **kwargs: calls.append(kwargs) or sentinel,
    )

    assert adapter.load_engine(tmp_path) is sentinel
    assert calls == [
        {
            "mode": "v3turbo",
            "backbone_repo": str(tmp_path),
            "onnx_dir": str(tmp_path / "onnx_int8"),
            "backend": "onnx",
            "device": "cpu",
            "precision": "int8",
        }
    ]


def test_model_initialization_error_names_locked_model(monkeypatch, tmp_path):
    monkeypatch.setattr(adapter, "ensure_model", lambda model_dir: model_dir)

    def fail_to_initialize(**_kwargs):
        raise RuntimeError("engine initialization failed")

    monkeypatch.setattr(adapter, "Vieneu", fail_to_initialize)

    with pytest.raises(adapter.ModelLoadError) as raised:
        adapter.load_engine(tmp_path)

    message = str(raised.value)
    assert "pnnbao-ump/VieNeu-TTS-v3-Turbo" in message
    assert "75ff82a72f54d55ed389e1eeb12041d3c4bac7d4" in message


def test_candidate_voices_are_male_and_natural():
    assert adapter.CANDIDATE_VOICES == (
        "Phạm Tuyên",
        "Xuân Vĩnh",
        "Quang Sơn",
    )


class FakeEngine:
    sample_rate = 48_000

    def __init__(self, voices=adapter.CANDIDATE_VOICES):
        self.voices = voices
        self.infer_calls = []

    def list_preset_voices(self):
        return [(name, name) for name in self.voices]

    def infer(self, text, *, voice, style):
        self.infer_calls.append((text, voice, style))
        timeline = np.arange(self.sample_rate, dtype=np.float32) / self.sample_rate
        return (0.2 * np.sin(2 * np.pi * 440 * timeline)).astype(np.float32)

    def save(self, audio, output_path):
        sf.write(output_path, audio, self.sample_rate)


def test_generate_auditions_writes_valid_sample_for_each_candidate(tmp_path):
    engine = FakeEngine()

    generated = audition.generate_auditions(engine, tmp_path)

    assert [path.name for path in generated] == [
        "pham-tuyen.wav",
        "xuan-vinh.wav",
        "quang-son.wav",
    ]
    assert engine.infer_calls == [
        (audition.AUDITION_TEXT, voice, "tu_nhien")
        for voice in adapter.CANDIDATE_VOICES
    ]
    assert all(path.is_file() and path.stat().st_size > 0 for path in generated)


def test_generate_auditions_stops_when_candidate_voice_is_missing(tmp_path):
    engine = FakeEngine(voices=("Phạm Tuyên", "Xuân Vĩnh"))

    with pytest.raises(audition.VoiceNotFoundError, match="Quang Sơn"):
        audition.generate_auditions(engine, tmp_path)

    assert engine.infer_calls == []


def write_voice_sample(path):
    timeline = np.arange(48_000, dtype=np.float32) / 48_000
    waveform = (0.2 * np.sin(2 * np.pi * 440 * timeline)).astype(np.float32)
    sf.write(path, waveform, 48_000)


def test_select_voice_writes_exact_valid_preset(tmp_path):
    samples_dir = tmp_path / "samples"
    samples_dir.mkdir()
    write_voice_sample(samples_dir / "pham-tuyen.wav")
    (samples_dir / "xuan-vinh.wav").write_text("not audio", encoding="utf-8")
    output_path = tmp_path / "selected-voice.json"

    selected = select_voice.select_voice(
        samples_dir,
        output_path,
        prompt=lambda _message: "Phạm Tuyên",
    )

    assert selected == {"voice": "Phạm Tuyên", "style": "tu_nhien"}
    assert json.loads(output_path.read_text(encoding="utf-8")) == selected


def test_select_voice_rejects_name_without_valid_audition(tmp_path):
    samples_dir = tmp_path / "samples"
    samples_dir.mkdir()
    write_voice_sample(samples_dir / "pham-tuyen.wav")
    output_path = tmp_path / "selected-voice.json"

    with pytest.raises(select_voice.VoiceSelectionError, match="Quang Sơn"):
        select_voice.select_voice(
            samples_dir,
            output_path,
            prompt=lambda _message: "Quang Sơn",
        )

    assert not output_path.exists()
