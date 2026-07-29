import {describe, expect, it} from 'vitest';
import {buildPhraseWindows, secondsToFrames} from './timing';

describe('timing', () => {
  it('converts the approved scene boundaries to exact frames', () => {
    expect(secondsToFrames(4.5, 30)).toBe(135);
    expect(secondsToFrames(9, 30)).toBe(270);
    expect(secondsToFrames(15, 30)).toBe(450);
  });

  it('splits measured audio into contiguous phrase-level windows', () => {
    expect(buildPhraseWindows(101, 2)).toEqual([
      {from: 0, durationInFrames: 50},
      {from: 50, durationInFrames: 51},
    ]);
  });

  it('rejects phrase windows that cannot receive one frame each', () => {
    expect(() => buildPhraseWindows(1, 2)).toThrow(
      /at least one frame each/,
    );
  });
});
