import React from 'react';
import { Cpu, Clock } from 'lucide-react';

/**
 * Small caption saying where an arrival estimate came from:
 * "model" (trained on real trip data, route 654 only) or "timetable" (stop count and route duration).
 */
export default function EtaSourceTag({ source, className = '' }) {
  if (source !== 'model' && source !== 'timetable') return null;
  const model = source === 'model';
  const Icon = model ? Cpu : Clock;
  return (
    <span
      title={model ? 'Estimated by a model trained on real trip data' : 'Estimated from the timetable and live speed'}
      className={`inline-flex items-center gap-1 whitespace-nowrap text-[9px] font-medium ${model ? 'text-emerald-400' : 'text-slate-500'} ${className}`}
    >
      <Icon className="w-2.5 h-2.5" aria-hidden="true" />
      {model ? 'model ETA' : 'timetable ETA'}
    </span>
  );
}
