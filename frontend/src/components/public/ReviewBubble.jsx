import React from 'react';
import { FlaskConical } from 'lucide-react';
import Stars from './Stars';

/** Flat review card: stars, quote, then an initial avatar with the name. `badge` marks demo content. */
export default function ReviewBubble({ name, rating, comment, badge, meta }) {
  return (
    <figure className="flex h-full flex-col rounded-3xl border border-navy-800 bg-navy-900 p-6 motion-safe:transition motion-safe:hover:-translate-y-0.5 hover:border-emerald-400/60">
      <div className="flex items-center justify-between gap-3">
        <Stars rating={rating} />
        {badge && (
          <span className="inline-flex items-center gap-1 rounded-full border border-slate-500 px-2.5 py-0.5 text-[11px] font-bold text-slate-200">
            <FlaskConical className="h-3 w-3" aria-hidden="true" />
            {badge}
          </span>
        )}
      </div>
      <blockquote className="mt-4 flex-1 text-sm leading-relaxed text-slate-200 break-words">“{comment}”</blockquote>
      <figcaption className="mt-5 flex items-center gap-3 border-t border-navy-800 pt-4">
        <span aria-hidden="true" className="flex h-9 w-9 items-center justify-center rounded-full bg-emerald-400/15 text-sm font-black text-emerald-300">
          {name.charAt(0).toUpperCase()}
        </span>
        <span className="text-xs">
          <strong className="block text-sm text-white">{name}</strong>
          {meta && <span className="text-slate-500">{meta}</span>}
        </span>
      </figcaption>
    </figure>
  );
}
