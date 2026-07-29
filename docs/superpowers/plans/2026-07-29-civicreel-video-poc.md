# CivicReel Video PoC Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build an isolated 15-second CivicReel AI propaganda clip that uses VieNeu-TTS v3 Turbo for Vietnamese narration and Remotion for a three-scene vertical MP4.

**Architecture:** `render-worker/` is independent from the existing frontend and backend. A Python CPU/ONNX process first downloads a pinned model revision, auditions a preset male voice, and generates three WAV files plus `audio-manifest.json`; Remotion then reads the static video plan and audio manifest to render the clip without invoking TTS during frame rendering.

**Tech Stack:** Python >=3.10, VieNeu-TTS 3.2.3, ONNX Runtime CPU, Node.js, React 19.2.8, TypeScript 7.0.2, Remotion 4.0.500, Zod 4.4.3, Vitest 4.1.10.

## Global Constraints

- Input document is fixed to DocumentId `6295593d-7226-455c-9e6a-f0d24a4167f8`, status `Confirmed`.
- Clip audience is học sinh, sinh viên; topic is phòng, chống tác hại của ma túy.
- Composition is exactly 1080×1920, 30 FPS, 450 frames, approximately 15 seconds, MP4/H.264.
- Visual direction is positive, youthful, approachable, and official; palette is bright blue, white, and green accent.
- VieNeu-TTS must run with CPU/ONNX, preset male voice, no voice cloning, `style="tu_nhien"`, and 48 kHz WAV output.
- Pin `vieneu==3.2.3` and Hugging Face model `pnnbao-ump/VieNeu-TTS-v3-Turbo` at revision `75ff82a72f54d55ed389e1eeb12041d3c4bac7d4`.
- Pin every Remotion package to `4.0.500`; do not mix Remotion versions.
- TTS runs before rendering. Remotion must never call VieNeu during frame rendering.
- Caption timing is phrase-level and derived from WAV durations in `audio-manifest.json`; no WhisperX, forced alignment, or word timestamps.
- Stop with a clear error for model, voice, WAV, media, JSON, duration, or render failures. Never silently change voice, trim narration, or replace media.
- Do not connect ASP.NET Core, MySQL, OpenRouter, or the current frontend.
- Do not add authentication, a render queue, a TTS API, a timeline editor, voice cloning, AI-generated VideoPlan, or production deployment.

---

## Planned File Map

```text
render-worker/
├── .gitignore                         # Ignore local model, WAV, downloaded media, stills, and MP4
├── README.md                          # Exact local PoC commands and manual review checklist
├── package.json                       # Pinned Node/Remotion scripts and dependencies
├── package-lock.json                  # Exact npm dependency graph
├── tsconfig.json                      # Strict TypeScript settings
├── remotion.config.ts                 # Local Remotion rendering configuration
├── video-plan.sample.json             # Fixed three-scene content contract
├── audio-manifest.json                # Generated and validated real WAV timing metadata
├── media-sources.json                 # Source page, author, license page, and local filename
├── selected-voice.json                # User-selected preset male voice
├── tts/
│   ├── requirements.txt               # Pinned direct Python dependencies
│   ├── requirements.lock.txt          # Exact resolved Python environment
│   ├── model-lock.json                # Exact Hugging Face repo and revision
│   ├── __init__.py                    # Python package marker
│   ├── contracts.py                   # Typed JSON loading and validation
│   ├── audio_validation.py            # WAV format, readability, silence, and duration checks
│   ├── vieneu_adapter.py              # Pinned local model loading and VieNeu inference only
│   ├── audition.py                    # Generate short samples for preset male voices
│   ├── select_voice.py                # Interactive exact-name selection
│   ├── synthesize.py                  # Generate three scene WAVs and manifest
│   └── tests/
│       ├── test_contracts.py
│       ├── test_audio_validation.py
│       ├── test_vieneu_adapter.py
│       └── test_synthesize.py
├── public/
│   ├── audio/
│   │   ├── scene-01.wav
│   │   ├── scene-02.wav
│   │   ├── scene-03.wav
│   │   └── voice-samples/
│   ├── images/
│   │   └── young-students.jpg
│   ├── videos/
│   │   └── students-campus.mp4
│   └── music/
│       └── raising-me-higher.mp3
├── scripts/
│   ├── preflight-media.ts              # Fail on missing/unreadable required assets
│   └── verify-output.ts                # Verify final MP4 through Remotion ffprobe
├── src/
│   ├── index.ts                        # Remotion entry point
│   ├── Root.tsx                        # Registers the 450-frame composition
│   ├── CivicReelComposition.tsx        # Top-level media, scenes, and soundtrack
│   ├── styles.ts                       # Shared palette, typography, and safe-area values
│   ├── plan/
│   │   ├── schema.ts                   # Zod schemas and inferred TypeScript types
│   │   ├── load.ts                     # Load and cross-check both JSON inputs
│   │   ├── timing.ts                   # Seconds, frames, phrase windows
│   │   ├── schema.test.ts
│   │   └── timing.test.ts
│   ├── components/
│   │   ├── SceneSequence.tsx
│   │   ├── PhraseCaption.tsx
│   │   ├── KeywordHighlight.tsx
│   │   ├── BackgroundMusic.tsx
│   │   └── BrandMark.tsx
│   └── scenes/
│       ├── OpeningScene.tsx
│       ├── ChoiceScene.tsx
│       └── CallToActionScene.tsx
└── out/
    ├── scene-01.png
    ├── scene-02.png
    ├── scene-03.png
    └── civicreel-poc.mp4
```

The TTS subsystem and Remotion subsystem remain independently testable, but they stay in one plan because the PoC succeeds only when the real WAV artifacts render into the final MP4.

### Locked JSON interfaces

`video-plan.sample.json` uses this shape:

```ts
type VideoPlan = {
  version: 1;
  document: {
    documentId: "6295593d-7226-455c-9e6a-f0d24a4167f8";
    status: "Confirmed";
    topic: "Phòng, chống tác hại của ma túy";
    audience: ["Học sinh", "Sinh viên"];
  };
  composition: {
    id: "CivicReelComposition";
    width: 1080;
    height: 1920;
    fps: 30;
    durationInFrames: 450;
  };
  scenes: Array<{
    id: "scene-01" | "scene-02" | "scene-03";
    fromFrame: 0 | 150 | 300;
    durationInFrames: 150;
    media:
      | {type: "video"; src: "videos/students-campus.mp4"}
      | {type: "image"; src: "images/young-students.jpg"}
      | {type: "motion-graphic"; symbols: ["shield", "friends", "support"]};
    narration: string;
    captions: Array<{text: string; keywords: string[]}>;
    titleLines: string[];
    footer?: string;
  }>;
  music: {
    src: "music/raising-me-higher.mp3";
    volume: 0.12;
  };
};
```

`audio-manifest.json` uses this shape:

```ts
type AudioManifest = {
  version: 1;
  sampleRate: 48000;
  voice: string;
  style: "tu_nhien";
  model: {
    package: "vieneu";
    packageVersion: "3.2.3";
    repository: "pnnbao-ump/VieNeu-TTS-v3-Turbo";
    revision: "75ff82a72f54d55ed389e1eeb12041d3c4bac7d4";
    backend: "onnx-cpu-int8";
  };
  totalDurationSeconds: number;
  scenes: Array<{
    id: "scene-01" | "scene-02" | "scene-03";
    file: "audio/scene-01.wav" | "audio/scene-02.wav" | "audio/scene-03.wav";
    durationSeconds: number;
    durationInFrames: number;
    sampleRate: 48000;
  }>;
};
```

---

### Task 1: Scaffold and validate the fixed video plan

**Files:**
- Create: `render-worker/package.json`
- Create: `render-worker/package-lock.json`
- Create: `render-worker/tsconfig.json`
- Create: `render-worker/remotion.config.ts`
- Create: `render-worker/video-plan.sample.json`
- Create: `render-worker/src/plan/schema.ts`
- Create: `render-worker/src/plan/schema.test.ts`
- Create: `render-worker/src/plan/load.ts`

**Interfaces:**
- Consumes: the approved three-scene copy in the design spec.
- Produces: `VideoPlanSchema`, `VideoPlan`, and `loadVideoPlan(): VideoPlan`.

- [ ] **Step 1: Create the pinned Node manifest and TypeScript configuration**

```json
{
  "name": "civicreel-render-worker",
  "private": true,
  "version": "0.1.0",
  "type": "module",
  "scripts": {
    "test": "vitest run",
    "typecheck": "tsc --noEmit",
    "studio": "remotion studio src/index.ts",
    "preflight": "tsx scripts/preflight-media.ts",
    "render": "remotion render src/index.ts CivicReelComposition out/civicreel-poc.mp4 --codec=h264",
    "verify:output": "tsx scripts/verify-output.ts"
  },
  "dependencies": {
    "@remotion/cli": "4.0.500",
    "@remotion/media": "4.0.500",
    "react": "19.2.8",
    "react-dom": "19.2.8",
    "remotion": "4.0.500",
    "zod": "4.4.3"
  },
  "devDependencies": {
    "@types/node": "26.1.2",
    "@types/react": "19.2.17",
    "@types/react-dom": "19.2.3",
    "tsx": "4.23.1",
    "typescript": "7.0.2",
    "vitest": "4.1.10"
  }
}
```

Use strict TypeScript with `resolveJsonModule`, `esModuleInterop`, JSX `react-jsx`, and no emitted files. Configure Remotion as follows:

```ts
import {Config} from '@remotion/cli/config';

Config.setBrowserExecutable('/usr/bin/google-chrome');
Config.setOverwriteOutput(true);
```

- [ ] **Step 2: Install exactly the locked Node graph**

Run: `cd render-worker && npm install --package-lock-only && npm ci`

Expected: `package-lock.json` is created, all direct Remotion packages resolve to `4.0.500`, and installation exits 0.

- [ ] **Step 3: Write the failing schema test**

```ts
import {describe, expect, it} from 'vitest';
import planJson from '../../video-plan.sample.json';
import {VideoPlanSchema} from './schema';

describe('VideoPlanSchema', () => {
  it('accepts exactly three contiguous 150-frame scenes', () => {
    const plan = VideoPlanSchema.parse(planJson);
    expect(plan.scenes.map((scene) => scene.fromFrame)).toEqual([0, 150, 300]);
    expect(plan.scenes.map((scene) => scene.durationInFrames)).toEqual([150, 150, 150]);
    expect(plan.composition.durationInFrames).toBe(450);
  });

  it('rejects a composition whose scene boundary is not contiguous', () => {
    const invalid = structuredClone(planJson);
    invalid.scenes[1].fromFrame = 151;
    expect(() => VideoPlanSchema.parse(invalid)).toThrow(/contiguous/);
  });
});
```

- [ ] **Step 4: Run the schema test to verify it fails**

Run: `cd render-worker && npm test -- src/plan/schema.test.ts`

Expected: FAIL because `src/plan/schema.ts` does not exist.

- [ ] **Step 5: Create the complete sample plan**

```json
{
  "version": 1,
  "document": {
    "documentId": "6295593d-7226-455c-9e6a-f0d24a4167f8",
    "status": "Confirmed",
    "topic": "Phòng, chống tác hại của ma túy",
    "audience": ["Học sinh", "Sinh viên"]
  },
  "composition": {
    "id": "CivicReelComposition",
    "width": 1080,
    "height": 1920,
    "fps": 30,
    "durationInFrames": 450
  },
  "scenes": [
    {
      "id": "scene-01",
      "fromFrame": 0,
      "durationInFrames": 150,
      "media": {"type": "video", "src": "videos/students-campus.mp4"},
      "narration": "Ma túy hủy hoại sức khỏe và tương lai.",
      "captions": [
        {"text": "Ma túy hủy hoại sức khỏe và tương lai.", "keywords": ["sức khỏe", "tương lai"]}
      ],
      "titleLines": ["ĐỪNG ĐÁNH ĐỔI TƯƠNG LAI"]
    },
    {
      "id": "scene-02",
      "fromFrame": 150,
      "durationInFrames": 150,
      "media": {"type": "image", "src": "images/young-students.jpg"},
      "narration": "Bản lĩnh là biết nói không, chủ động tránh xa ma túy.",
      "captions": [
        {"text": "Bản lĩnh là biết nói không,", "keywords": ["Bản lĩnh", "nói không"]},
        {"text": "chủ động tránh xa ma túy.", "keywords": ["tránh xa"]}
      ],
      "titleLines": ["Bản lĩnh không phải là dám thử.", "Bản lĩnh là biết nói không."]
    },
    {
      "id": "scene-03",
      "fromFrame": 300,
      "durationInFrames": 150,
      "media": {"type": "motion-graphic", "symbols": ["shield", "friends", "support"]},
      "narration": "Hãy bảo vệ bản thân, bạn bè và tìm người tin cậy khi gặp nguy cơ.",
      "captions": [
        {"text": "Hãy bảo vệ bản thân, bạn bè", "keywords": ["bảo vệ"]},
        {"text": "và tìm người tin cậy khi gặp nguy cơ.", "keywords": ["người tin cậy"]}
      ],
      "titleLines": ["CHỦ ĐỘNG TRÁNH XA MA TÚY"],
      "footer": "Vì sức khỏe • Vì tương lai • Vì cộng đồng"
    }
  ],
  "music": {
    "src": "music/raising-me-higher.mp3",
    "volume": 0.12
  }
}
```

- [ ] **Step 6: Implement strict Zod validation**

```ts
import {z} from 'zod';

const MediaSchema = z.discriminatedUnion('type', [
  z.object({type: z.literal('video'), src: z.literal('videos/students-campus.mp4')}).strict(),
  z.object({type: z.literal('image'), src: z.literal('images/young-students.jpg')}).strict(),
  z.object({
    type: z.literal('motion-graphic'),
    symbols: z.tuple([z.literal('shield'), z.literal('friends'), z.literal('support')]),
  }).strict(),
]);

const SceneSchema = z.object({
  id: z.enum(['scene-01', 'scene-02', 'scene-03']),
  fromFrame: z.number().int(),
  durationInFrames: z.number().int(),
  media: MediaSchema,
  narration: z.string().trim().min(1),
  captions: z.array(z.object({
    text: z.string().trim().min(1),
    keywords: z.array(z.string().trim().min(1)).min(1),
  }).strict()).min(1),
  titleLines: z.array(z.string().trim().min(1)).min(1),
  footer: z.string().trim().min(1).optional(),
}).strict();

const BaseVideoPlanSchema = z.object({
  version: z.literal(1),
  document: z.object({
    documentId: z.literal('6295593d-7226-455c-9e6a-f0d24a4167f8'),
    status: z.literal('Confirmed'),
    topic: z.literal('Phòng, chống tác hại của ma túy'),
    audience: z.tuple([z.literal('Học sinh'), z.literal('Sinh viên')]),
  }).strict(),
  composition: z.object({
    id: z.literal('CivicReelComposition'),
    width: z.literal(1080),
    height: z.literal(1920),
    fps: z.literal(30),
    durationInFrames: z.literal(450),
  }).strict(),
  scenes: z.tuple([SceneSchema, SceneSchema, SceneSchema]),
  music: z.object({
    src: z.literal('music/raising-me-higher.mp3'),
    volume: z.literal(0.12),
  }).strict(),
}).strict();

const validated = BaseVideoPlanSchema.superRefine((plan, context) => {
  const expectedStarts = [0, 150, 300];
  plan.scenes.forEach((scene, index) => {
    if (scene.fromFrame !== expectedStarts[index]) {
      context.addIssue({code: 'custom', message: 'Scenes must be contiguous at frames 0, 150, 300'});
    }
    if (scene.durationInFrames !== 150) {
      context.addIssue({code: 'custom', message: 'Each scene must be exactly 150 frames'});
    }
  });
  if (plan.composition.durationInFrames !== 450) {
    context.addIssue({code: 'custom', message: 'Composition must be exactly 450 frames'});
  }
});

export const VideoPlanSchema = validated;
export type VideoPlan = z.infer<typeof VideoPlanSchema>;
```

Implement `load.ts` and keep audio-manifest loading out of this task because the real manifest is not generated until Task 5:

```ts
import planJson from '../../video-plan.sample.json';
import {VideoPlanSchema, type VideoPlan} from './schema';

export const loadVideoPlan = (): VideoPlan => VideoPlanSchema.parse(planJson);
```

- [ ] **Step 7: Run schema tests and type checking**

Run: `cd render-worker && npm test -- src/plan/schema.test.ts && npm run typecheck`

Expected: PASS; malformed boundaries and unknown JSON properties are rejected.

- [ ] **Step 8: Commit the contract**

```bash
git add render-worker/package.json render-worker/package-lock.json render-worker/tsconfig.json render-worker/remotion.config.ts render-worker/video-plan.sample.json render-worker/src/plan
git commit -m "feat: define CivicReel video PoC contract"
```

---

### Task 2: Add deterministic media intake and preflight

**Files:**
- Create: `render-worker/media-sources.json`
- Create: `render-worker/scripts/preflight-media.ts`
- Create: `render-worker/scripts/preflight-media.test.ts`
- Create: `render-worker/.gitignore`
- Create locally: `render-worker/public/videos/students-campus.mp4`
- Create locally: `render-worker/public/images/young-students.jpg`
- Create locally: `render-worker/public/music/raising-me-higher.mp3`

**Interfaces:**
- Consumes: media paths from `VideoPlan`.
- Produces: `assertRequiredMedia(plan: VideoPlan, publicDir: string): void`; exits nonzero with every missing path listed.

- [ ] **Step 1: Write the failing media preflight test**

```ts
it('reports every missing external media path', () => {
  const emptyPublic = mkdtempSync(join(tmpdir(), 'civicreel-media-'));
  expect(() => assertRequiredMedia(plan, emptyPublic)).toThrow(
    /videos\/students-campus\.mp4[\s\S]*images\/young-students\.jpg[\s\S]*music\/raising-me-higher\.mp3/,
  );
});
```

- [ ] **Step 2: Run the test to verify it fails**

Run: `cd render-worker && npm test -- scripts/preflight-media.test.ts`

Expected: FAIL because `assertRequiredMedia` is not defined.

- [ ] **Step 3: Implement media preflight**

```ts
export const assertRequiredMedia = (plan: VideoPlan, publicDir: string): void => {
  const relativePaths = [
    ...plan.scenes.flatMap((scene) => ('src' in scene.media ? [scene.media.src] : [])),
    plan.music.src,
  ];
  const missing = relativePaths.filter((relativePath) => {
    const fullPath = resolve(publicDir, relativePath);
    return !existsSync(fullPath) || statSync(fullPath).size === 0;
  });
  if (missing.length > 0) {
    throw new Error(`Missing or empty media:\n${missing.join('\n')}`);
  }
};
```

The command entry point must parse `video-plan.sample.json`, call this function, print only validated filenames, and exit 1 on error.

- [ ] **Step 4: Record exact source pages and local names**

```json
{
  "video": {
    "sourcePage": "https://www.pexels.com/video/students-studying-inside-the-campus-7969378/",
    "author": "George Pak",
    "localFile": "public/videos/students-campus.mp4"
  },
  "image": {
    "sourcePage": "https://www.pexels.com/photo/group-of-students-in-uniforms-standing-in-hallway-32165216/",
    "author": "Green odette",
    "localFile": "public/images/young-students.jpg"
  },
  "music": {
    "sourcePage": "https://mixkit.co/free-stock-music/corporate-music/",
    "track": "Raising Me Higher",
    "author": "Ahjay Stelino",
    "localFile": "public/music/raising-me-higher.mp3"
  }
}
```

Download each item manually from its source page and save it under the exact local filename. Do not automate scraping, substitute another asset, or continue if a source is unavailable; report the unavailable source.

- [ ] **Step 5: Ignore downloaded and generated binaries**

```gitignore
node_modules/
public/audio/*.wav
public/audio/voice-samples/
public/images/*.jpg
public/videos/*.mp4
public/music/*.mp3
tts/.models/
tts/.venv/
out/
```

- [ ] **Step 6: Run preflight**

Run: `cd render-worker && npm test -- scripts/preflight-media.test.ts && npm run preflight`

Expected: PASS and output lists the three required media filenames; no file is empty.

- [ ] **Step 7: Commit metadata and preflight, not media binaries**

```bash
git add render-worker/.gitignore render-worker/media-sources.json render-worker/scripts/preflight-media.ts render-worker/scripts/preflight-media.test.ts
git commit -m "feat: validate CivicReel PoC media inputs"
```

---

### Task 3: Build and test TTS contracts without loading the model

**Files:**
- Create: `render-worker/tts/__init__.py`
- Create: `render-worker/tts/requirements.txt`
- Create: `render-worker/tts/requirements.lock.txt`
- Create: `render-worker/tts/model-lock.json`
- Create: `render-worker/tts/contracts.py`
- Create: `render-worker/tts/audio_validation.py`
- Create: `render-worker/tts/tests/test_contracts.py`
- Create: `render-worker/tts/tests/test_audio_validation.py`

**Interfaces:**
- Consumes: `video-plan.sample.json` and WAV paths.
- Produces: `load_video_plan(path: Path) -> VideoPlan`, `inspect_wav(path: Path) -> WavInfo`, and `validate_scene_audio(infos: list[WavInfo]) -> None`.

- [ ] **Step 1: Pin Python dependencies**

```text
vieneu==3.2.3
pytest==9.1.1
jsonschema==4.26.0
```

```json
{
  "repository": "pnnbao-ump/VieNeu-TTS-v3-Turbo",
  "revision": "75ff82a72f54d55ed389e1eeb12041d3c4bac7d4",
  "backend": "onnx",
  "device": "cpu",
  "precision": "int8",
  "sampleRate": 48000
}
```

- [ ] **Step 2: Create the isolated environment**

Run:

```bash
cd render-worker
python3 -c 'import sys; assert sys.version_info >= (3, 10), sys.version'
python3 -m venv tts/.venv
tts/.venv/bin/python -m pip install --upgrade pip
tts/.venv/bin/python -m pip install -r tts/requirements.txt
tts/.venv/bin/python -m pip freeze > tts/requirements.lock.txt
```

Expected: Python version check passes, `vieneu==3.2.3` is present in the freeze output, and no GPU extra is installed.

- [ ] **Step 3: Write failing JSON and WAV tests**

```python
def test_load_video_plan_returns_three_narrations(tmp_path):
    plan = load_video_plan(PROJECT_ROOT / "video-plan.sample.json")
    assert [scene.id for scene in plan.scenes] == ["scene-01", "scene-02", "scene-03"]
    assert all(scene.narration.strip() for scene in plan.scenes)


def test_rejects_wav_with_wrong_sample_rate(tmp_path):
    path = write_test_wav(tmp_path / "wrong.wav", sample_rate=24_000, seconds=1.0)
    with pytest.raises(AudioValidationError, match="48000"):
        inspect_wav(path)
```

Also cover an empty waveform, unreadable file, a scene longer than 5.0 seconds, and total narration longer than 15.0 seconds.

- [ ] **Step 4: Run tests to verify they fail**

Run: `cd render-worker && tts/.venv/bin/python -m pytest tts/tests/test_contracts.py tts/tests/test_audio_validation.py -v`

Expected: FAIL because `contracts.py` and `audio_validation.py` do not exist.

- [ ] **Step 5: Implement strict Python contracts and WAV inspection**

```python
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
    data, sample_rate = sf.read(path, dtype="float32")
    if sample_rate != 48_000:
        raise AudioValidationError(f"Expected 48000 Hz: {path}")
    if data.size == 0 or not np.isfinite(data).all():
        raise AudioValidationError(f"Audio unreadable or empty: {path}")
    peak = float(np.max(np.abs(data)))
    if peak <= 1e-5:
        raise AudioValidationError(f"Audio is silent: {path}")
    return WavInfo(path, sample_rate, len(data), len(data) / sample_rate, peak)
```

`validate_scene_audio()` must require exactly three files, reject any duration over 5.0 seconds, and reject a total over 15.0 seconds. It must never trim or rewrite a WAV.

- [ ] **Step 6: Run the Python tests**

Run: `cd render-worker && tts/.venv/bin/python -m pytest tts/tests/test_contracts.py tts/tests/test_audio_validation.py -v`

Expected: PASS for valid 48 kHz fixtures and explicit failures for empty, unreadable, silent, wrong-rate, and over-budget audio.

- [ ] **Step 7: Commit the testable TTS boundary**

```bash
git add render-worker/tts/requirements.txt render-worker/tts/requirements.lock.txt render-worker/tts/model-lock.json render-worker/tts/contracts.py render-worker/tts/audio_validation.py render-worker/tts/tests
git commit -m "feat: validate CivicReel TTS inputs and audio"
```

---

### Task 4: Pin the VieNeu model and select a preset male voice

**Files:**
- Create: `render-worker/tts/vieneu_adapter.py`
- Create: `render-worker/tts/audition.py`
- Create: `render-worker/tts/select_voice.py`
- Create: `render-worker/tts/tests/test_vieneu_adapter.py`
- Create: `render-worker/selected-voice.json`
- Create locally: `render-worker/tts/.models/VieNeu-TTS-v3-Turbo-75ff82a7/`
- Create locally: `render-worker/public/audio/voice-samples/*.wav`

**Interfaces:**
- Consumes: `model-lock.json` and the fixed audition text.
- Produces: `load_engine() -> V3TurboVieNeuTTS`, `synthesize(text: str, voice: str) -> numpy.ndarray`, three audition WAVs, and `selected-voice.json` containing one verified male preset.

- [ ] **Step 1: Write the failing adapter tests**

```python
def test_model_download_uses_locked_revision(monkeypatch, tmp_path):
    calls = []
    monkeypatch.setattr(adapter, "snapshot_download", lambda **kwargs: calls.append(kwargs) or str(tmp_path))
    adapter.ensure_model(tmp_path)
    assert calls == [{
        "repo_id": "pnnbao-ump/VieNeu-TTS-v3-Turbo",
        "revision": "75ff82a72f54d55ed389e1eeb12041d3c4bac7d4",
        "local_dir": str(tmp_path),
    }]


def test_candidate_voices_are_male_and_natural():
    assert CANDIDATE_VOICES == ("Phạm Tuyên", "Xuân Vĩnh", "Quang Sơn")
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `cd render-worker && tts/.venv/bin/python -m pytest tts/tests/test_vieneu_adapter.py -v`

Expected: FAIL because `vieneu_adapter.py` does not exist.

- [ ] **Step 3: Implement locked local model loading**

```python
MODEL_REPOSITORY = "pnnbao-ump/VieNeu-TTS-v3-Turbo"
MODEL_REVISION = "75ff82a72f54d55ed389e1eeb12041d3c4bac7d4"


def ensure_model(model_dir: Path) -> Path:
    model_dir.mkdir(parents=True, exist_ok=True)
    snapshot_download(
        repo_id=MODEL_REPOSITORY,
        revision=MODEL_REVISION,
        local_dir=str(model_dir),
    )
    return model_dir


def load_engine(model_dir: Path):
    local_model = ensure_model(model_dir)
    return Vieneu(
        mode="v3turbo",
        backbone_repo=str(local_model),
        backend="onnx",
        device="cpu",
        precision="int8",
    )
```

Wrap model download and engine initialization errors with a message containing the repository and revision, but no automatic backend or model fallback.

- [ ] **Step 4: Implement deterministic voice auditions**

```python
CANDIDATE_VOICES = ("Phạm Tuyên", "Xuân Vĩnh", "Quang Sơn")
AUDITION_TEXT = "Bản lĩnh là biết nói không, chủ động tránh xa ma túy."

for voice in CANDIDATE_VOICES:
    available_ids = {voice_id for _, voice_id in engine.list_preset_voices()}
    if voice not in available_ids:
        raise VoiceNotFoundError(f"Preset voice not found: {voice}")
    audio = engine.infer(AUDITION_TEXT, voice=voice, style="tu_nhien")
    engine.save(audio, output_dir / f"{slugify(voice)}.wav")
```

After each save, call `inspect_wav()` and stop immediately on invalid output.

- [ ] **Step 5: Run unit tests, then generate real audition WAVs**

Run:

```bash
cd render-worker
tts/.venv/bin/python -m pytest tts/tests/test_vieneu_adapter.py -v
tts/.venv/bin/python -m tts.audition
```

Expected: tests pass; three nonempty 48 kHz files appear under `public/audio/voice-samples/`. A model or preset failure stops the command without changing to another model or voice.

- [ ] **Step 6: Listen and select one exact preset**

Run: `cd render-worker && tts/.venv/bin/python -m tts.select_voice`

`select_voice.py` must list only audition files that pass `inspect_wav()`, prompt for one exact preset name, reject any name outside `CANDIDATE_VOICES`, and write:

```ts
type SelectedVoice = {
  voice: 'Phạm Tuyên' | 'Xuân Vĩnh' | 'Quang Sơn';
  style: 'tu_nhien';
};
```

This is a required human checkpoint. Do not continue until the user has listened and the script has written a valid selection.

- [ ] **Step 7: Commit scripts and the actual selected preset name**

```bash
git add render-worker/tts/vieneu_adapter.py render-worker/tts/audition.py render-worker/tts/select_voice.py render-worker/tts/tests/test_vieneu_adapter.py render-worker/selected-voice.json
git commit -m "feat: add pinned VieNeu male voice selection"
```

---

### Task 5: Generate three real WAVs and the audio manifest

**Files:**
- Create: `render-worker/tts/synthesize.py`
- Create: `render-worker/tts/tests/test_synthesize.py`
- Modify: `render-worker/src/plan/schema.ts`
- Modify: `render-worker/src/plan/schema.test.ts`
- Modify: `render-worker/src/plan/load.ts`
- Create locally: `render-worker/public/audio/scene-01.wav`
- Create locally: `render-worker/public/audio/scene-02.wav`
- Create locally: `render-worker/public/audio/scene-03.wav`
- Create: `render-worker/audio-manifest.json`

**Interfaces:**
- Consumes: `VideoPlan`, `selected-voice.json`, and `load_engine()`.
- Produces: `build_audio_manifest(plan, infos, voice) -> dict` and the exact `AudioManifest` interface consumed by Remotion.

- [ ] **Step 1: Write the failing synthesis orchestration test**

```python
def test_synthesize_writes_one_manifest_entry_per_scene(tmp_path):
    fake = FakeSynthesizer(sample_rate=48_000, seconds_by_scene=[1.2, 2.1, 2.8])
    manifest = synthesize_all(PLAN, "Phạm Tuyên", fake, tmp_path)
    assert [item["file"] for item in manifest["scenes"]] == [
        "audio/scene-01.wav",
        "audio/scene-02.wav",
        "audio/scene-03.wav",
    ]
    assert [item["durationInFrames"] for item in manifest["scenes"]] == [36, 63, 84]
    assert manifest["totalDurationSeconds"] == pytest.approx(6.1)
```

Add failure tests for a missing selected voice, empty output, unreadable WAV, a scene over 5 seconds, and a total over 15 seconds.

- [ ] **Step 2: Run the test to verify it fails**

Run: `cd render-worker && tts/.venv/bin/python -m pytest tts/tests/test_synthesize.py -v`

Expected: FAIL because `synthesize.py` does not exist.

- [ ] **Step 3: Implement generation without trimming or fallback**

```python
def duration_to_frames(seconds: float, fps: int = 30) -> int:
    return math.ceil(seconds * fps)


def synthesize_all(plan, voice, synthesizer, audio_dir: Path) -> dict:
    infos = []
    for index, scene in enumerate(plan.scenes, start=1):
        target = audio_dir / f"scene-{index:02d}.wav"
        waveform = synthesizer.infer(scene.narration, voice=voice, style="tu_nhien")
        if waveform is None or len(waveform) == 0:
            raise AudioValidationError(f"VieNeu returned empty audio for {scene.id}")
        synthesizer.save(waveform, target)
        infos.append(inspect_wav(target))
    validate_scene_audio(infos)
    return build_audio_manifest(plan, infos, voice)
```

Write `audio-manifest.json` atomically only after all three WAVs pass validation. Include the exact package, repository, revision, backend, voice, style, sample rate, measured seconds, and ceiling frame counts.

- [ ] **Step 4: Run isolated synthesis tests**

Run: `cd render-worker && tts/.venv/bin/python -m pytest tts/tests/test_synthesize.py -v`

Expected: PASS without downloading or loading the real model because tests inject `FakeSynthesizer`.

- [ ] **Step 5: Generate the real scene WAVs**

Run: `cd render-worker && tts/.venv/bin/python -m tts.synthesize`

Expected: three valid 48 kHz WAVs and a valid `audio-manifest.json`; every scene is at most 5.0 seconds and total narration is at most 15.0 seconds. Any violation stops and names the failing scene; no narration is cut.

- [ ] **Step 6: Cross-validate the generated manifest in both runtimes**

Add the exact TypeScript manifest schema and combined loader:

```ts
const AudioSceneSchema = z.object({
  id: z.enum(['scene-01', 'scene-02', 'scene-03']),
  file: z.enum(['audio/scene-01.wav', 'audio/scene-02.wav', 'audio/scene-03.wav']),
  durationSeconds: z.number().positive().max(5),
  durationInFrames: z.number().int().positive().max(150),
  sampleRate: z.literal(48000),
}).strict();

export const AudioManifestSchema = z.object({
  version: z.literal(1),
  sampleRate: z.literal(48000),
  voice: z.string().trim().min(1),
  style: z.literal('tu_nhien'),
  model: z.object({
    package: z.literal('vieneu'),
    packageVersion: z.literal('3.2.3'),
    repository: z.literal('pnnbao-ump/VieNeu-TTS-v3-Turbo'),
    revision: z.literal('75ff82a72f54d55ed389e1eeb12041d3c4bac7d4'),
    backend: z.literal('onnx-cpu-int8'),
  }).strict(),
  totalDurationSeconds: z.number().positive().max(15),
  scenes: z.tuple([
    AudioSceneSchema,
    AudioSceneSchema,
    AudioSceneSchema,
  ]),
}).strict();

export type AudioManifest = z.infer<typeof AudioManifestSchema>;
```

Implement the combined loader:

```ts
import audioJson from '../../audio-manifest.json';

export const loadInputs = (): {plan: VideoPlan; audio: AudioManifest} => {
  const plan = loadVideoPlan();
  const audio = AudioManifestSchema.parse(audioJson);
  plan.scenes.forEach((scene, index) => {
    const item = audio.scenes[index];
    const expectedFile = `audio/scene-${String(index + 1).padStart(2, '0')}.wav`;
    if (item.id !== scene.id || item.file !== expectedFile) {
      throw new Error(`Audio manifest mismatch at scene index ${index}`);
    }
  });
  return {plan, audio};
};
```

Add a test that mutates an audio scene ID and expects `loadInputs()` validation logic to throw.

Run:

```bash
cd render-worker
tts/.venv/bin/python -m pytest tts/tests -v
npm test -- src/plan/schema.test.ts
npm run typecheck
```

Expected: Python validates physical WAVs and TypeScript accepts the same manifest with matching scene IDs and filenames.

- [ ] **Step 7: Commit the generator and measured manifest**

```bash
git add render-worker/tts/synthesize.py render-worker/tts/tests/test_synthesize.py render-worker/audio-manifest.json
git commit -m "feat: generate CivicReel scene narration"
```

---

### Task 6: Build the 450-frame Remotion composition

**Files:**
- Create: `render-worker/src/index.ts`
- Create: `render-worker/src/Root.tsx`
- Create: `render-worker/src/CivicReelComposition.tsx`
- Create: `render-worker/src/styles.ts`
- Create: `render-worker/src/plan/timing.ts`
- Create: `render-worker/src/plan/timing.test.ts`
- Create: `render-worker/src/components/SceneSequence.tsx`
- Create: `render-worker/src/components/PhraseCaption.tsx`
- Create: `render-worker/src/components/KeywordHighlight.tsx`
- Create: `render-worker/src/components/BackgroundMusic.tsx`
- Create: `render-worker/src/components/BrandMark.tsx`
- Create: `render-worker/src/scenes/OpeningScene.tsx`
- Create: `render-worker/src/scenes/ChoiceScene.tsx`
- Create: `render-worker/src/scenes/CallToActionScene.tsx`

**Interfaces:**
- Consumes: `loadInputs()`, static media paths, measured `durationInFrames`, and phrase lists.
- Produces: composition ID `CivicReelComposition`, exactly 1080×1920 at 30 FPS for 450 frames.

- [ ] **Step 1: Write failing frame and caption-window tests**

```ts
describe('timing', () => {
  it('converts exact scene seconds to frame boundaries', () => {
    expect(secondsToFrames(5, 30)).toBe(150);
    expect(secondsToFrames(10, 30)).toBe(300);
    expect(secondsToFrames(15, 30)).toBe(450);
  });

  it('splits measured audio into phrase-level windows', () => {
    expect(buildPhraseWindows(84, 2)).toEqual([
      {from: 0, durationInFrames: 42},
      {from: 42, durationInFrames: 42},
    ]);
  });
});
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `cd render-worker && npm test -- src/plan/timing.test.ts`

Expected: FAIL because `timing.ts` does not exist.

- [ ] **Step 3: Implement deterministic timing**

```ts
export const secondsToFrames = (seconds: number, fps: number): number =>
  Math.round(seconds * fps);

export const buildPhraseWindows = (audioFrames: number, phraseCount: number) => {
  if (phraseCount < 1 || audioFrames < phraseCount) {
    throw new Error('Caption phrases require at least one frame each');
  }
  const base = Math.floor(audioFrames / phraseCount);
  return Array.from({length: phraseCount}, (_, index) => {
    const from = index * base;
    const end = index === phraseCount - 1 ? audioFrames : from + base;
    return {from, durationInFrames: end - from};
  });
};
```

- [ ] **Step 4: Register the exact composition**

```tsx
export const Root = () => {
  const {plan, audio} = loadInputs();
  return (
    <Composition
      id="CivicReelComposition"
      component={CivicReelComposition}
      durationInFrames={450}
      fps={30}
      width={1080}
      height={1920}
      defaultProps={{plan, audio}}
    />
  );
};
```

`src/index.ts` must call `registerRoot(Root)`.

- [ ] **Step 5: Implement shared visual rules**

```ts
export const palette = {
  blue: '#0878D1',
  blueLight: '#5CC8FF',
  white: '#FFFFFF',
  green: '#33D17A',
  navy: '#073B66',
  overlay: 'rgba(3, 54, 96, 0.42)',
} as const;

export const layout = {
  safeX: 72,
  safeTop: 120,
  safeBottom: 150,
  captionFontSize: 58,
  titleFontSize: 86,
} as const;
```

Use a clean sans-serif system stack. `BrandMark` renders the text `CIVICREEL AI` in the top safe area. `KeywordHighlight` splits caption text by the exact keyword strings and renders keyword spans in `palette.green`.

- [ ] **Step 6: Implement the three scene components**

```tsx
<SceneSequence scene={plan.scenes[0]} audio={audio.scenes[0]}>
  <OpeningScene videoSrc={staticFile('videos/students-campus.mp4')} />
</SceneSequence>
<SceneSequence scene={plan.scenes[1]} audio={audio.scenes[1]}>
  <ChoiceScene imageSrc={staticFile('images/young-students.jpg')} />
</SceneSequence>
<SceneSequence scene={plan.scenes[2]} audio={audio.scenes[2]}>
  <CallToActionScene symbols={['shield', 'friends', 'support']} />
</SceneSequence>
```

- `OpeningScene` fills the frame with muted stock video, applies the blue gradient overlay, and animates “ĐỪNG ĐÁNH ĐỔI TƯƠNG LAI” with scale and opacity.
- `ChoiceScene` uses a 1.00→1.08 scale and a gentle horizontal pan across 150 frames, then reveals the two approved text lines in order.
- `CallToActionScene` draws shield, friend-group, and support symbols as CSS/SVG motion graphics, then reveals the approved closing line and footer.
- `SceneSequence` places each scene at frames 0, 150, and 300, attaches its scene WAV at frame 0 relative to the scene, derives caption phrase windows from the measured audio frames, and applies a 12-frame opacity transition at scene boundaries.

- [ ] **Step 7: Add voice and background music**

```tsx
export const BackgroundMusic = ({src, volume}: {src: string; volume: number}) => (
  <Audio src={staticFile(src)} volume={volume} />
);
```

Use scene voice at volume `1.0` and music at the plan value `0.12`. Loop or trim music declaratively to the 450-frame composition, with a 15-frame fade-in and 30-frame fade-out. Do not modify the source music file.

- [ ] **Step 8: Run tests, type checking, and Studio inspection**

Run:

```bash
cd render-worker
npm test
npm run typecheck
npm run preflight
npm run studio
```

Expected: tests and checks pass; Studio lists one 1080×1920, 30 FPS, 450-frame composition with all three scenes, captions, three voice tracks, music, and transitions.

- [ ] **Step 9: Commit the composition**

```bash
git add render-worker/src
git commit -m "feat: compose CivicReel vertical video PoC"
```

---

### Task 7: Render representative frames and verify the final MP4

**Files:**
- Create: `render-worker/scripts/verify-output.ts`
- Modify: `render-worker/package.json`
- Create locally: `render-worker/out/scene-01.png`
- Create locally: `render-worker/out/scene-02.png`
- Create locally: `render-worker/out/scene-03.png`
- Create locally: `render-worker/out/civicreel-poc.mp4`
- Create: `render-worker/README.md`

**Interfaces:**
- Consumes: composition ID `CivicReelComposition` and final MP4.
- Produces: three representative stills, one H.264 MP4, machine-readable media verification, and the manual acceptance checklist.

- [ ] **Step 1: Add exact still-render commands**

```json
{
  "scripts": {
    "render:scene-01": "remotion still src/index.ts CivicReelComposition out/scene-01.png --frame=75",
    "render:scene-02": "remotion still src/index.ts CivicReelComposition out/scene-02.png --frame=225",
    "render:scene-03": "remotion still src/index.ts CivicReelComposition out/scene-03.png --frame=375"
  }
}
```

- [ ] **Step 2: Render the representative frame from each scene**

Run:

```bash
cd render-worker
npm run render:scene-01
npm run render:scene-02
npm run render:scene-03
```

Expected: all three PNGs are nonempty. Scene 1 contains stock video and headline, Scene 2 contains moving-photo framing and both text lines, and Scene 3 contains the shield/friends/support graphic and closing copy.

- [ ] **Step 3: Inspect all three stills manually**

Open:

```text
render-worker/out/scene-01.png
render-worker/out/scene-02.png
render-worker/out/scene-03.png
```

Confirm no clipped safe-area text, caption contrast is readable, keyword green is visible, and the three frames do not look like the same static slide. If any check fails, stop and report the exact frame and visual defect before changing one visual variable.

- [ ] **Step 4: Render the final MP4**

Run: `cd render-worker && npm run render`

Expected: `out/civicreel-poc.mp4` exists and is nonempty; Remotion exits 0. A render error stops the PoC and preserves the full error output.

- [ ] **Step 5: Implement output verification using Remotion ffprobe**

```ts
const result = spawnSync(
  'npx',
  [
    'remotion',
    'ffprobe',
    '-v',
    'error',
    '-show_entries',
    'stream=codec_type,width,height,r_frame_rate:format=duration',
    '-of',
    'json',
    'out/civicreel-poc.mp4',
  ],
  {cwd: projectRoot, encoding: 'utf8'},
);

if (result.status !== 0) throw new Error(result.stderr);
const metadata = JSON.parse(result.stdout);
const video = metadata.streams.find((stream: {codec_type: string}) => stream.codec_type === 'video');
const audio = metadata.streams.find((stream: {codec_type: string}) => stream.codec_type === 'audio');
if (video?.width !== 1080 || video?.height !== 1920 || video?.r_frame_rate !== '30/1') {
  throw new Error(`Unexpected video stream: ${JSON.stringify(video)}`);
}
const duration = Number(metadata.format.duration);
if (duration < 14.9 || duration > 15.1 || !audio) {
  throw new Error(`Expected ~15s with audio; duration=${duration}, audio=${Boolean(audio)}`);
}
```

Do not depend on system `ffprobe`; use the pinned Remotion CLI binary.

- [ ] **Step 6: Run the complete automated verification**

Run:

```bash
cd render-worker
tts/.venv/bin/python -m pytest tts/tests -v
npm test
npm run typecheck
npm run preflight
npm run verify:output
```

Expected: all tests pass; composition math is 450 frames; every required media and WAV exists; MP4 is 1080×1920, 30 FPS, 14.9–15.1 seconds, and contains an audio stream.

- [ ] **Step 7: Perform the manual acceptance review**

Review `out/civicreel-poc.mp4` from beginning to end and record pass/fail for:

```text
[ ] Giọng nam tự nhiên và phù hợp sinh viên
[ ] Caption dễ đọc và xuất hiện đúng cụm
[ ] Từ khóa được làm nổi đúng
[ ] Nhạc không lấn voice
[ ] Chuyển cảnh mượt
[ ] Có video, ảnh chuyển động và motion graphic
[ ] Không có cảm giác slideshow đơn giản
[ ] Nội dung đúng tinh thần tài liệu đã xác nhận
```

Do not claim PoC success while any item fails.

- [ ] **Step 8: Document exact reproduction commands**

`README.md` must list, in order: Python environment setup, model/voice audition, interactive selection, narration generation, media preflight, tests, still renders, MP4 render, automated verification, and manual checklist. It must explicitly state that ASP.NET Core, MySQL, OpenRouter, and production deployment are not involved.

- [ ] **Step 9: Commit implementation sources, not generated binaries**

```bash
git add render-worker/package.json render-worker/package-lock.json render-worker/scripts/verify-output.ts render-worker/README.md
git commit -m "test: verify CivicReel video PoC render"
```

---

## Final Verification Gate

Run from the repository root:

```bash
cd render-worker
tts/.venv/bin/python -m pytest tts/tests -v
npm test
npm run typecheck
npm run preflight
npm run render:scene-01
npm run render:scene-02
npm run render:scene-03
npm run render
npm run verify:output
```

Completion evidence must include:

- Exact selected preset voice and `style="tu_nhien"`.
- `vieneu==3.2.3` and model revision `75ff82a72f54d55ed389e1eeb12041d3c4bac7d4`.
- Measured duration of each WAV and total narration duration.
- Three representative still paths.
- Final MP4 path and verified stream metadata.
- Manual checklist result.

## Reference Sources

- [VieNeu 3.2.3 on PyPI](https://pypi.org/project/vieneu/3.2.3/) — Python floor, ONNX/CPU default, 48 kHz, preset voices, and `style` API.
- [VieNeu-TTS repository](https://github.com/pnnbao97/VieNeu-TTS) — v3 Turbo CPU/ONNX behavior and early-access status.
- [Pinned VieNeu-TTS v3 Turbo model](https://huggingface.co/pnnbao-ump/VieNeu-TTS-v3-Turbo/tree/75ff82a72f54d55ed389e1eeb12041d3c4bac7d4) — exact model revision.
- [Remotion documentation](https://www.remotion.dev/docs/) — composition, Studio, still, and video rendering.
- [Remotion transitions](https://www.remotion.dev/docs/transitions/) — transition primitives.
- [Pexels campus video](https://www.pexels.com/video/students-studying-inside-the-campus-7969378/) and [student photo](https://www.pexels.com/photo/group-of-students-in-uniforms-standing-in-hallway-32165216/) — planned local media.
- [Mixkit corporate music](https://mixkit.co/free-stock-music/corporate-music/) — planned “Raising Me Higher” background track.
