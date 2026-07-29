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
