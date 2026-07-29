import {describe, expect, it} from 'vitest';
import audioJson from '../../audio-manifest.json';
import planJson from '../../video-plan.sample.json';
import {loadInputsFromJson} from './load';
import {AudioManifestSchema, VideoPlanSchema} from './schema';

describe('VideoPlanSchema', () => {
  it('accepts three contiguous scenes totaling 450 frames', () => {
    const plan = VideoPlanSchema.parse(planJson);
    expect(plan.scenes.map((scene) => scene.fromFrame)).toEqual([0, 135, 270]);
    expect(plan.scenes.map((scene) => scene.durationInFrames)).toEqual([
      135, 135, 180,
    ]);
    expect(plan.composition.durationInFrames).toBe(450);
  });

  it('rejects a composition whose scene boundary is not contiguous', () => {
    const invalid = structuredClone(planJson);
    invalid.scenes[1].fromFrame = 136;
    expect(() => VideoPlanSchema.parse(invalid)).toThrow(/contiguous/);
  });

  it('accepts the measured VieNeu audio manifest', () => {
    const audio = AudioManifestSchema.parse(audioJson);

    expect(audio.voice).toBe('Quang Sơn');
    expect(audio.totalDurationSeconds).toBe(11.36);
    expect(audio.scenes.map((scene) => scene.id)).toEqual([
      'scene-01',
      'scene-02',
      'scene-03',
    ]);
    expect(audio.scenes.map((scene) => scene.durationInFrames)).toEqual([
      87, 101, 154,
    ]);
  });

  it('rejects an audio scene ID at the wrong plan index', () => {
    const invalid = structuredClone(audioJson);
    invalid.scenes[0].id = 'scene-02';

    expect(() => loadInputsFromJson(planJson, invalid)).toThrow(/scene-01/);
  });
});
