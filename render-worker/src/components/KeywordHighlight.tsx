import type {CSSProperties} from 'react';
import {palette} from '../styles';


export type CaptionSegment = {
  text: string;
  highlighted: boolean;
};

const escapeRegExp = (value: string): string =>
  value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

export const splitByKeywords = (
  text: string,
  keywords: readonly string[],
): CaptionSegment[] => {
  const exactKeywords = [...new Set(keywords.filter(Boolean))].sort(
    (left, right) => right.length - left.length,
  );
  if (exactKeywords.length === 0) {
    return [{text, highlighted: false}];
  }

  const keywordSet = new Set(exactKeywords);
  const expression = new RegExp(
    `(${exactKeywords.map(escapeRegExp).join('|')})`,
    'g',
  );
  return text
    .split(expression)
    .filter((segment) => segment.length > 0)
    .map((segment) => ({
      text: segment,
      highlighted: keywordSet.has(segment),
    }));
};

export const KeywordHighlight = ({
  text,
  keywords,
  style,
}: {
  text: string;
  keywords: readonly string[];
  style?: CSSProperties;
}) => (
  <span style={style}>
    {splitByKeywords(text, keywords).map((segment, index) => (
      <span
        key={`${segment.text}-${index}`}
        style={{
          color: segment.highlighted ? palette.green : palette.white,
          fontWeight: segment.highlighted ? 900 : 700,
        }}
      >
        {segment.text}
      </span>
    ))}
  </span>
);
