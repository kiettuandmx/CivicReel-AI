import type {ReactNode} from 'react';
import {
  AbsoluteFill,
  Audio,
  interpolate,
  Sequence,
  staticFile,
  useCurrentFrame,
} from 'remotion';
import type {AudioManifest, VideoPlan} from '../plan/schema';
import {buildPhraseWindows, type PhraseWindow} from '../plan/timing';
import {BrandMark} from './BrandMark';
import {PhraseCaption} from './PhraseCaption';


type PlanScene = VideoPlan['scenes'][number];
type AudioScene = AudioManifest['scenes'][number];

export type SceneSequenceSpec = {
  id: PlanScene['id'];
  from: number;
  durationInFrames: number;
  audioFile: string;
  audioFrames: number;
  captionWindows: PhraseWindow[];
};

export const buildSceneSequenceSpecs = (
  plan: VideoPlan,
  audio: AudioManifest,
): SceneSequenceSpec[] =>
  plan.scenes.map((scene, index) => {
    const audioScene = audio.scenes[index];
    return {
      id: scene.id,
      from: scene.fromFrame,
      durationInFrames: scene.durationInFrames,
      audioFile: audioScene.file,
      audioFrames: audioScene.durationInFrames,
      captionWindows: buildPhraseWindows(
        audioScene.durationInFrames,
        scene.captions.length,
      ),
    };
  });

const SceneLayer = ({
  scene,
  audio,
  children,
}: {
  scene: PlanScene;
  audio: AudioScene;
  children: ReactNode;
}) => {
  const frame = useCurrentFrame();
  const fadeIn =
    scene.fromFrame === 0
      ? 1
      : interpolate(frame, [0, 12], [0, 1], {
          extrapolateLeft: 'clamp',
          extrapolateRight: 'clamp',
        });
  const fadeOut =
    scene.id === 'scene-03'
      ? 1
      : interpolate(
          frame,
          [scene.durationInFrames - 12, scene.durationInFrames],
          [1, 0],
          {
            extrapolateLeft: 'clamp',
            extrapolateRight: 'clamp',
          },
        );
  const captionWindows = buildPhraseWindows(
    audio.durationInFrames,
    scene.captions.length,
  );

  return (
    <AbsoluteFill style={{opacity: Math.min(fadeIn, fadeOut)}}>
      {children}
      <BrandMark />
      <Audio
        name={`${scene.id} voice`}
        src={staticFile(audio.file)}
        volume={1}
      />
      {scene.captions.map((caption, index) => {
        const window = captionWindows[index];
        return (
          <Sequence
            key={`${scene.id}-caption-${index}`}
            from={window.from}
            durationInFrames={window.durationInFrames}
            layout="none"
            name={`${scene.id} caption ${index + 1}`}
          >
            <PhraseCaption
              text={caption.text}
              keywords={caption.keywords}
            />
          </Sequence>
        );
      })}
    </AbsoluteFill>
  );
};

export const SceneSequence = ({
  scene,
  audio,
  children,
}: {
  scene: PlanScene;
  audio: AudioScene;
  children: ReactNode;
}) => (
  <Sequence
    from={scene.fromFrame}
    durationInFrames={scene.durationInFrames}
    name={scene.id}
    premountFor={12}
  >
    <SceneLayer scene={scene} audio={audio}>
      {children}
    </SceneLayer>
  </Sequence>
);
