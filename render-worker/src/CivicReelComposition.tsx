import {AbsoluteFill, staticFile} from 'remotion';
import {BackgroundMusic} from './components/BackgroundMusic';
import {SceneSequence} from './components/SceneSequence';
import type {AudioManifest, VideoPlan} from './plan/schema';
import {CallToActionScene} from './scenes/CallToActionScene';
import {ChoiceScene} from './scenes/ChoiceScene';
import {OpeningScene} from './scenes/OpeningScene';
import {palette} from './styles';


export type CivicReelCompositionProps = {
  plan: VideoPlan;
  audio: AudioManifest;
};

export const CivicReelComposition = ({
  plan,
  audio,
}: CivicReelCompositionProps) => (
  <AbsoluteFill style={{background: palette.navy}}>
    <SceneSequence scene={plan.scenes[0]} audio={audio.scenes[0]}>
      <OpeningScene videoSrc={staticFile('videos/students-campus.mp4')} />
    </SceneSequence>
    <SceneSequence scene={plan.scenes[1]} audio={audio.scenes[1]}>
      <ChoiceScene
        imageSrc={staticFile('images/young-students.jpg')}
        durationInFrames={plan.scenes[1].durationInFrames}
      />
    </SceneSequence>
    <SceneSequence scene={plan.scenes[2]} audio={audio.scenes[2]}>
      <CallToActionScene symbols={['shield', 'friends', 'support']} />
    </SceneSequence>
    <BackgroundMusic
      src={plan.music.src}
      volume={plan.music.volume}
      durationInFrames={plan.composition.durationInFrames}
    />
  </AbsoluteFill>
);
