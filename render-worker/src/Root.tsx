import {Composition} from 'remotion';
import {
  CivicReelComposition,
  type CivicReelCompositionProps,
} from './CivicReelComposition';
import {loadInputs} from './plan/load';


export const COMPOSITION_SPEC = {
  id: 'CivicReelComposition',
  width: 1080,
  height: 1920,
  fps: 30,
  durationInFrames: 450,
} as const;

export const Root = () => {
  const inputs: CivicReelCompositionProps = loadInputs();
  return (
    <Composition
      id={COMPOSITION_SPEC.id}
      component={CivicReelComposition}
      durationInFrames={COMPOSITION_SPEC.durationInFrames}
      fps={COMPOSITION_SPEC.fps}
      width={COMPOSITION_SPEC.width}
      height={COMPOSITION_SPEC.height}
      defaultProps={inputs}
    />
  );
};
