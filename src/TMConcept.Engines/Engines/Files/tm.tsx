// The app's file (TM Concept): template helpers for Scene.tsx; not changed by the model.
import React from 'react';
import type {ConceptInput} from './input';

export type TmColorName = 'background' | 'surface' | 'accent' | 'accent2' | 'text' | 'muted';

export const tmColor = (input: ConceptInput, name: TmColorName): string => {
  const colors = input.style?.colors;
  if (colors) {
    return colors[name];
  }

  return name === 'background' ? input.theme.background : name === 'accent' || name === 'accent2' ? input.theme.accent : input.theme.text;
};

export const tmFont = (input: ConceptInput): string => (input.style ? `"${input.style.font}", sans-serif` : 'sans-serif');

export const TmTitle: React.FC<{input: ConceptInput; text: string; style?: React.CSSProperties}> = ({input, text, style}) => {
  const s = input.style;
  const unit = Math.min(input.width, input.height);
  const margin = (s?.safeMargin ?? 0.08) * unit;
  const bottom = (s?.safeBottom ?? 0.08) * input.height;
  const x = s?.titleX ?? 0.5;
  const y = s?.titleY ?? 0;
  const kind = s?.titleStyle ?? 'plain';
  const align: React.CSSProperties['textAlign'] = x < 0.25 ? 'left' : x > 0.75 ? 'right' : 'center';
  const place: React.CSSProperties = kind === 'band'
    ? {left: 0, right: 0, padding: `${unit * 0.025}px ${margin}px`, background: tmColor(input, 'surface'), transform: `translateY(${-y * 100}%)`}
    : {left: margin + x * (input.width - 2 * margin), maxWidth: input.width - 2 * margin, transform: `translate(${-x * 100}%, ${-y * 100}%)`};
  const look: React.CSSProperties = kind === 'boxed'
    ? {background: tmColor(input, 'accent'), color: tmColor(input, 'background'), padding: `${unit * 0.02}px ${unit * 0.04}px`, borderRadius: unit * 0.025}
    : kind === 'outline'
      ? {WebkitTextStroke: `${unit * 0.005}px ${tmColor(input, 'background')}`, paintOrder: 'stroke fill'}
      : {};
  return (
    <div style={{position: 'absolute', top: margin + y * (input.height - margin - bottom), fontFamily: tmFont(input), fontWeight: s?.titleWeight ?? 700,
      fontStyle: s?.textStyle ?? 'normal',
      fontSize: unit * 0.075, lineHeight: 1.15, color: tmColor(input, 'text'), textAlign: align, ...place, ...look, ...style}}>
      {text}
      {kind === 'underline' ? (
        <div style={{width: unit * 0.16, height: unit * 0.009, marginTop: unit * 0.015, background: tmColor(input, 'accent'),
          marginLeft: align === 'left' ? 0 : 'auto', marginRight: align === 'right' ? 0 : 'auto'}} />
      ) : null}
    </div>
  );
};
