import {describe, expect, it} from 'vitest';
import audioJson from '../../audio-manifest.json';
import planJson from '../../video-plan.sample.json';
import {loadInputsFromJson} from './load';
import {AudioManifestSchema, VideoPlanSchema} from './schema';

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

  it('accepts the measured VieNeu audio manifest', () => {
    const audio = AudioManifestSchema.parse(audioJson);

    expect(audio.voice).toBe('Quang Sơn');
    expect(audio.totalDurationSeconds).toBe(10.56);
    expect(audio.scenes.map((scene) => scene.durationInFrames)).toEqual([
      87, 101, 130,
    ]);
  });

  it('rejects an audio scene ID at the wrong plan index', () => {
    const invalid = structuredClone(audioJson);
    invalid.scenes[0].id = 'scene-02';

    expect(() => loadInputsFromJson(planJson, invalid)).toThrow(
      /mismatch at scene index 0/,
    );
  });
});
