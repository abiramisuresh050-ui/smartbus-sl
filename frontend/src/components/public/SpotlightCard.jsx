import React from 'react';

/** Flat navy card: 1px border, emerald border and a small lift on hover. */
export default function SpotlightCard({ children, className = '' }) {
  return (
    <div
      className={`group relative h-full rounded-3xl border border-navy-800 bg-navy-900 p-6 motion-safe:transition motion-safe:hover:-translate-y-0.5 hover:border-emerald-400/60 ${className}`}
    >
      {children}
    </div>
  );
}
