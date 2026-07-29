import {
  AbsoluteFill,
  interpolate,
  spring,
  useCurrentFrame,
  useVideoConfig,
} from 'remotion';
import {fontFamily, layout, palette} from '../styles';


type SymbolName = 'shield' | 'friends' | 'support';

const SymbolGraphic = ({symbol}: {symbol: SymbolName}) => {
  if (symbol === 'shield') {
    return (
      <svg viewBox="0 0 120 120" width="130" height="130">
        <path
          d="M60 8 103 25v31c0 27-18 47-43 57C35 103 17 83 17 56V25Z"
          fill={palette.green}
        />
        <path
          d="m39 59 14 14 29-31"
          fill="none"
          stroke={palette.white}
          strokeWidth="9"
          strokeLinecap="round"
          strokeLinejoin="round"
        />
      </svg>
    );
  }
  if (symbol === 'friends') {
    return (
      <svg viewBox="0 0 120 120" width="130" height="130">
        <circle cx="42" cy="39" r="17" fill={palette.white} />
        <circle cx="78" cy="39" r="17" fill={palette.green} />
        <path
          d="M12 103c2-28 14-42 33-42s31 14 33 42"
          fill={palette.white}
        />
        <path
          d="M53 103c2-28 14-42 33-42 13 0 23 7 29 21v21"
          fill={palette.green}
        />
      </svg>
    );
  }
  return (
    <svg viewBox="0 0 120 120" width="130" height="130">
      <circle
        cx="60"
        cy="60"
        r="44"
        fill="none"
        stroke={palette.green}
        strokeWidth="14"
      />
      <path
        d="M60 29v62M29 60h62"
        stroke={palette.white}
        strokeWidth="12"
        strokeLinecap="round"
      />
    </svg>
  );
};

export const CallToActionScene = ({
  symbols,
}: {
  symbols: readonly SymbolName[];
}) => {
  const frame = useCurrentFrame();
  const {fps} = useVideoConfig();
  const titleOpacity = interpolate(frame, [24, 42], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });
  const footerOpacity = interpolate(frame, [48, 64], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill
      style={{
        background:
          `radial-gradient(circle at 50% 34%, ${palette.blueLight}, ` +
          `${palette.blue} 44%, ${palette.navy} 100%)`,
        color: palette.white,
        fontFamily,
      }}
    >
      <div
        style={{
          position: 'absolute',
          top: 390,
          left: layout.safeX,
          right: layout.safeX,
          display: 'flex',
          justifyContent: 'center',
          gap: 54,
        }}
      >
        {symbols.map((symbol, index) => {
          const entrance = spring({
            frame: frame - index * 5,
            fps,
            config: {damping: 14, stiffness: 130},
          });
          return (
            <div
              key={symbol}
              style={{
                width: 190,
                height: 190,
                display: 'grid',
                placeItems: 'center',
                borderRadius: 48,
                background: 'rgba(7, 59, 102, 0.62)',
                border: '2px solid rgba(255,255,255,0.34)',
                opacity: entrance,
                transform: `translateY(${(1 - entrance) * 40}px)`,
                boxShadow: '0 20px 48px rgba(2, 34, 62, 0.34)',
              }}
            >
              <SymbolGraphic symbol={symbol} />
            </div>
          );
        })}
      </div>
      <div
        style={{
          position: 'absolute',
          top: 690,
          left: layout.safeX,
          right: layout.safeX,
          textAlign: 'center',
          fontSize: 78,
          fontWeight: 950,
          lineHeight: 1.06,
          letterSpacing: -2,
          opacity: titleOpacity,
          textShadow: '0 8px 28px rgba(1, 28, 52, 0.5)',
        }}
      >
        CHỦ ĐỘNG TRÁNH XA
        <br />
        <span style={{color: palette.green}}>MA TÚY</span>
      </div>
      <div
        style={{
          position: 'absolute',
          top: 950,
          left: layout.safeX,
          right: layout.safeX,
          textAlign: 'center',
          color: palette.white,
          fontSize: 34,
          fontWeight: 750,
          letterSpacing: 1.5,
          opacity: footerOpacity,
        }}
      >
        Vì sức khỏe • Vì tương lai • Vì cộng đồng
      </div>
    </AbsoluteFill>
  );
};
