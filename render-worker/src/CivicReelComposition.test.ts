import {describe, expect, it} from 'vitest';
import {COMPOSITION_SPEC} from './Root';
import {splitByKeywords} from './components/KeywordHighlight';
import {buildSceneSequenceSpecs} from './components/SceneSequence';
import {loadInputs} from './plan/load';


describe('CivicReel composition contract', () => {
  it('registers the approved vertical composition metadata', () => {
    expect(COMPOSITION_SPEC).toEqual({
      id: 'CivicReelComposition',
      width: 1080,
      height: 1920,
      fps: 30,
      durationInFrames: 450,
    });
  });

  it('maps all approved boundaries, WAVs, and caption windows', () => {
    const {plan, audio} = loadInputs();

    const specs = buildSceneSequenceSpecs(plan, audio);

    expect(specs.map(({from, durationInFrames}) => ({
      from,
      durationInFrames,
    }))).toEqual([
      {from: 0, durationInFrames: 135},
      {from: 135, durationInFrames: 135},
      {from: 270, durationInFrames: 180},
    ]);
    expect(specs.map((spec) => spec.audioFile)).toEqual([
      'audio/scene-01.wav',
      'audio/scene-02.wav',
      'audio/scene-03.wav',
    ]);
    expect(specs.map((spec) => spec.captionWindows)).toEqual([
      [{from: 0, durationInFrames: 87}],
      [
        {from: 0, durationInFrames: 50},
        {from: 50, durationInFrames: 51},
      ],
      [
        {from: 0, durationInFrames: 77},
        {from: 77, durationInFrames: 77},
      ],
    ]);
  });

  it('splits exact caption keywords without losing surrounding text', () => {
    expect(
      splitByKeywords(
        'Bản lĩnh là biết nói không.',
        ['Bản lĩnh', 'nói không'],
      ),
    ).toEqual([
      {text: 'Bản lĩnh', highlighted: true},
      {text: ' là biết ', highlighted: false},
      {text: 'nói không', highlighted: true},
      {text: '.', highlighted: false},
    ]);
  });
});
