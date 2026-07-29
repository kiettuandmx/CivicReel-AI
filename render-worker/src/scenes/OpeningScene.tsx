import {
  AbsoluteFill,
  interpolate,
  OffthreadVideo,
  spring,
  useCurrentFrame,
  useVideoConfig,
} from 'remotion';
import {fontFamily, fullFrame, layout, palette} from '../styles';


export const OpeningScene = ({videoSrc}: {videoSrc: string}) => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();
  const entrance = spring({
    frame,
    fps,
    config: {damping: 16, stiffness: 120, mass: 0.8},
  });
  const opacity = interpolate(frame, [0, 12], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill style={{background: palette.navy}}>
      <OffthreadVideo
        src={videoSrc}
        muted
        style={{...fullFrame, objectFit: 'cover'}}
      />
      <AbsoluteFill
        style={{
          background:
            'linear-gradient(180deg, rgba(3,54,96,0.18) 0%, ' +
            `${palette.overlay} 52%, rgba(7,59,102,0.92) 100%)`,
        }}
      />
      <div
        style={{
          position: 'absolute',
          left: layout.safeX,
          right: layout.safeX,
          top: 620,
          color: palette.white,
          fontFamily,
          fontSize: layout.titleFontSize,
          fontWeight: 950,
          lineHeight: 1.02,
          letterSpacing: -3,
          textAlign: 'center',
          opacity,
          transform: `scale(${0.82 + entrance * 0.18})`,
          textShadow: '0 10px 30px rgba(0, 35, 65, 0.62)',
        }}
      >
        ĐỪNG ĐÁNH ĐỔI
        <br />
        <span style={{color: palette.green}}>TƯƠNG LAI</span>
      </div>
    </AbsoluteFill>
  );
};
