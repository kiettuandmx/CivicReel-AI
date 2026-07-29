import {Audio, interpolate, staticFile} from 'remotion';


export const BackgroundMusic = ({
  src,
  volume,
  durationInFrames,
}: {
  src: string;
  volume: number;
  durationInFrames: number;
}) => (
  <Audio
    name="Background music"
    src={staticFile(src)}
    loop
    loopVolumeCurveBehavior="extend"
    volume={(frame) => {
      const fadeIn = interpolate(frame, [0, 15], [0, 1], {
        extrapolateLeft: 'clamp',
        extrapolateRight: 'clamp',
      });
      const fadeOut = interpolate(
        frame,
        [durationInFrames - 30, durationInFrames],
        [1, 0],
        {
          extrapolateLeft: 'clamp',
          extrapolateRight: 'clamp',
        },
      );
      return volume * Math.min(fadeIn, fadeOut);
    }}
  />
);
