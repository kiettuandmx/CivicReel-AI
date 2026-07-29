import {fontFamily, layout, palette} from '../styles';


export const BrandMark = () => (
  <div
    style={{
      position: 'absolute',
      top: layout.safeTop,
      left: layout.safeX,
      display: 'flex',
      alignItems: 'center',
      gap: 16,
      color: palette.white,
      fontFamily,
      fontSize: 30,
      fontWeight: 900,
      letterSpacing: 4,
      zIndex: 30,
      textShadow: '0 3px 12px rgba(0, 38, 70, 0.4)',
    }}
  >
    <span
      style={{
        width: 18,
        height: 18,
        borderRadius: 999,
        background: palette.green,
        boxShadow: `0 0 0 8px rgba(51, 209, 122, 0.18)`,
      }}
    />
    CIVICREEL AI
  </div>
);
