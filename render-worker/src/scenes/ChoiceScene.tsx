import {
  AbsoluteFill,
  Img,
  interpolate,
  useCurrentFrame,
} from 'remotion';
import {fontFamily, fullFrame, layout, palette} from '../styles';


export const ChoiceScene = ({
  imageSrc,
  durationInFrames,
}: {
  imageSrc: string;
  durationInFrames: number;
}) => {
  const frame = useCurrentFrame();
  const progress = interpolate(
    frame,
    [0, Math.max(1, durationInFrames - 1)],
    [0, 1],
    {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'},
  );
  const firstLine = interpolate(frame, [10, 25], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });
  const secondLine = interpolate(frame, [30, 45], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill style={{background: palette.navy, overflow: 'hidden'}}>
      <Img
        src={imageSrc}
        style={{
          ...fullFrame,
          objectFit: 'cover',
          transform: `translateX(${(progress - 0.5) * 34}px) scale(${
            1 + progress * 0.08
          })`,
        }}
      />
      <AbsoluteFill
        style={{
          background:
            'linear-gradient(180deg, rgba(7,59,102,0.14), ' +
            'rgba(7,59,102,0.88) 72%, rgba(7,59,102,0.98))',
        }}
      />
      <div
        style={{
          position: 'absolute',
          left: layout.safeX,
          right: layout.safeX,
          top: 560,
          color: palette.white,
          fontFamily,
          fontSize: 68,
          fontWeight: 850,
          lineHeight: 1.16,
          textAlign: 'center',
          textShadow: '0 6px 24px rgba(0, 27, 51, 0.66)',
        }}
      >
        <div
          style={{
            opacity: firstLine,
            transform: `translateY(${(1 - firstLine) * 24}px)`,
          }}
        >
          Bản lĩnh không phải là dám thử.
        </div>
        <div
          style={{
            marginTop: 28,
            color: palette.green,
            opacity: secondLine,
            transform: `translateY(${(1 - secondLine) * 24}px)`,
          }}
        >
          Bản lĩnh là biết nói không.
        </div>
      </div>
    </AbsoluteFill>
  );
};
