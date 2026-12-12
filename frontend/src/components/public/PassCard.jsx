import React from 'react';
import { Ticket } from 'lucide-react';

/**
 * Pass-shaped card: flat navy surface, large validity figure, perforated tear-off footer.
 * `featured` fills the card with solid emerald (use for one card per section).
 */
export default function PassCard({ name, validity, price, note, featured = false, tag }) {
  const [amount, ...unit] = validity.split(' ');
  const base = featured ? 'bg-emerald-400 text-navy-950 border-emerald-400' : 'bg-navy-900 text-white border-navy-800 hover:border-emerald-400/60';
  const muted = featured ? 'text-navy-950/70' : 'text-slate-400';
  const rule = featured ? 'border-navy-950/30' : 'border-navy-700';

  return (
    <div className={`relative flex h-full flex-col overflow-hidden rounded-3xl border motion-safe:transition motion-safe:hover:-translate-y-0.5 ${base}`}>
      <div className="p-6 pb-5">
        <div className="flex items-center justify-between gap-2">
          <span className={`flex h-9 w-9 items-center justify-center rounded-xl ${featured ? 'bg-navy-950 text-emerald-400' : 'bg-emerald-400/10 text-emerald-400'}`}>
            <Ticket className="h-4 w-4" aria-hidden="true" />
          </span>
          {tag && <span className="rounded-full bg-navy-950 px-2.5 py-1 text-[11px] font-bold text-emerald-400">{tag}</span>}
        </div>
        <h3 className="mt-4 text-lg font-bold">{name}</h3>
        <p className="mt-4 flex items-baseline gap-2">
          <span className="text-6xl font-black leading-none">{amount}</span>
          <span className={`text-lg font-bold capitalize ${featured ? '' : 'text-emerald-400'}`}>{unit.join(' ')}</span>
        </p>
        <p className={`text-[11px] font-semibold uppercase tracking-widest ${muted}`}>validity after purchase</p>
      </div>

      {/* Tear-off footer */}
      <div className="relative mt-auto">
        <span aria-hidden="true" className={`absolute -left-3 top-0 h-6 w-6 -translate-y-1/2 rounded-full border bg-navy-950 ${featured ? 'border-emerald-400' : 'border-navy-800'}`} />
        <span aria-hidden="true" className={`absolute -right-3 top-0 h-6 w-6 -translate-y-1/2 rounded-full border bg-navy-950 ${featured ? 'border-emerald-400' : 'border-navy-800'}`} />
        <div className={`border-t-2 border-dashed ${rule}`} />
        <div className="px-6 py-4">
          <p className="text-sm font-bold">{price}</p>
          <p className={`mt-1 text-sm ${muted}`}>{note}</p>
        </div>
      </div>
    </div>
  );
}
