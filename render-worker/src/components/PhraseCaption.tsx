import {KeywordHighlight} from './KeywordHighlight';
import {fontFamily, layout, palette} from '../styles';


export const PhraseCaption = ({
  text,
  keywords,
}: {
  text: string;
  keywords: readonly string[];
}) => (
  <div
    style={{
      position: 'absolute',
      left: layout.safeX,
      right: layout.safeX,
      bottom: layout.safeBottom,
      display: 'flex',
      justifyContent: 'center',
      textAlign: 'center',
      fontFamily,
      fontSize: layout.captionFontSize,
      lineHeight: 1.18,
      letterSpacing: -1,
      textShadow: '0 4px 18px rgba(0, 26, 49, 0.78)',
      zIndex: 20,
    }}
  >
    <div
      style={{
        borderRadius: 30,
        padding: '24px 34px 28px',
        background: 'rgba(7, 59, 102, 0.78)',
        border: `2px solid ${palette.blueLight}`,
        boxShadow: '0 16px 42px rgba(0, 28, 52, 0.28)',
      }}
    >
      <KeywordHighlight text={text} keywords={keywords} />
    </div>
  </div>
);
