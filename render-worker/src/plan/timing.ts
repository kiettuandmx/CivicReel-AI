export type PhraseWindow = {
  from: number;
  durationInFrames: number;
};

export const secondsToFrames = (seconds: number, fps: number): number =>
  Math.round(seconds * fps);

export const buildPhraseWindows = (
  audioFrames: number,
  phraseCount: number,
): PhraseWindow[] => {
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
