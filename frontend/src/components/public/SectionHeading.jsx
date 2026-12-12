import React from 'react';

export default function SectionHeading({ eyebrow, title, text, as: Tag = 'h2' }) {
  return (
    <div className="text-center max-w-2xl mx-auto">
      <p className="text-xs font-bold uppercase tracking-[0.2em] text-emerald-400">{eyebrow}</p>
      <Tag className="mt-2 text-2xl sm:text-4xl font-black text-white">{title}</Tag>
      {text && <p className="mt-3 text-sm sm:text-base text-slate-400">{text}</p>}
    </div>
  );
}
