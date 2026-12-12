import React from 'react';
import { ChevronDown } from 'lucide-react';

export default function FaqList({ items }) {
  return (
    <div className="space-y-3">
      {items.map((item) => (
        <details key={item.question} className="group rounded-2xl bg-navy-900 border border-navy-800 open:border-emerald-500/50">
          <summary className="flex items-center justify-between gap-4 cursor-pointer list-none p-4 sm:p-5 font-semibold text-sm sm:text-base [&::-webkit-details-marker]:hidden">
            {item.question}
            <ChevronDown className="w-5 h-5 shrink-0 text-emerald-400 transition-transform group-open:rotate-180" />
          </summary>
          <p className="px-4 sm:px-5 pb-5 text-sm text-slate-400 leading-relaxed">{item.answer}</p>
        </details>
      ))}
    </div>
  );
}
