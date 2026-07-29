import type {CSSProperties} from 'react';


export const palette = {
  blue: '#0878D1',
  blueLight: '#5CC8FF',
  white: '#FFFFFF',
  green: '#33D17A',
  navy: '#073B66',
  overlay: 'rgba(3, 54, 96, 0.42)',
} as const;

export const layout = {
  safeX: 72,
  safeTop: 120,
  safeBottom: 150,
  captionFontSize: 58,
  titleFontSize: 86,
} as const;

export const fontFamily =
  'Inter, ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, ' +
  '"Segoe UI", sans-serif';

export const fullFrame: CSSProperties = {
  position: 'absolute',
  inset: 0,
  width: '100%',
  height: '100%',
};
