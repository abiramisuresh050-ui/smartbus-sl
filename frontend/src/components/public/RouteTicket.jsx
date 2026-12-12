import React from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, Clock, Route as RouteIcon } from 'lucide-react';
import { CROWD_LEVELS, crowdInfo } from './crowd';

/** Route card shaped like a paper ticket: number stub, perforation, then the journey. */
export default function RouteTicket({ route, live, className = '' }) {
  const first = route.stops[0]?.name;
  const last = route.stops[route.stops.length - 1]?.name;
  const [origin, destination] = route.routeName.split('→').map((part) => part.trim());
  const buses = live?.buses || [];
  const counts = CROWD_LEVELS.map((level) => ({
    ...level,
    count: buses.filter((bus) => crowdInfo(bus.crowdLevel).key === level.key).length,
  })).filter((level) => level.count > 0);

  return (
    <Link
      to={`/routes?route=${route.routeId}`}
      className={`ticket-card group flex ${className} bg-navy-900 border border-navy-700/80 hover:border-emerald-400/70 motion-safe:transition motion-safe:hover:-translate-y-1`}
    >
      {/* Stub */}
      <div className="relative flex w-24 sm:w-28 shrink-0 flex-col items-center justify-center bg-emerald-400 px-2 py-6 text-navy-950">
        <span className="text-[10px] font-bold uppercase tracking-widest">Route</span>
        <span className="text-3xl sm:text-4xl font-black leading-none">{route.routeNumber}</span>
      </div>
      <div aria-hidden="true" className="w-0 border-l-2 border-dashed border-slate-600" />

      {/* Journey */}
      <div className="min-w-0 flex-1 p-4 sm:p-5">
        <p className="text-[10px] font-bold uppercase tracking-widest text-slate-500">From</p>
        <p className="font-bold leading-tight break-words">{origin || first}</p>
        <p className="mt-2 text-[10px] font-bold uppercase tracking-widest text-slate-500">To</p>
        <p className="font-bold leading-tight break-words">{destination || last}</p>

        <dl className="mt-4 flex flex-wrap gap-x-4 gap-y-1 text-xs text-slate-400">
          <div className="flex items-center gap-1">
            <RouteIcon className="w-3.5 h-3.5 text-emerald-400" aria-hidden="true" />
            <dt className="sr-only">Stops</dt>
            <dd>{route.stops.length} stops{live ? ` · ${Number(live.distanceKm).toFixed(1)} km` : ''}</dd>
          </div>
          {live && (
            <div className="flex items-center gap-1">
              <Clock className="w-3.5 h-3.5 text-emerald-400" aria-hidden="true" />
              <dt className="sr-only">Journey time</dt>
              <dd>about {live.durationMin} min</dd>
            </div>
          )}
        </dl>

        <div className="mt-3 flex items-center justify-between gap-3 border-t border-navy-800 pt-3 text-xs">
          <p className="min-w-0 text-slate-300">
            {!live ? (
              <span className="text-slate-500">Checking buses…</span>
            ) : buses.length === 0 ? (
              <span className="text-slate-500">No bus on a trip right now</span>
            ) : (
              <span className="flex flex-wrap items-center gap-x-2 gap-y-1">
                <strong className="text-white">{buses.length} running now</strong>
                {counts.map((level) => (
                  <span key={level.key} className="inline-flex items-center gap-1">
                    <span className={`w-2 h-2 rounded-full ${level.dot}`} aria-hidden="true" />
                    {level.count} {level.label.toLowerCase()}
                  </span>
                ))}
              </span>
            )}
          </p>
          <span className="inline-flex shrink-0 items-center gap-1 font-semibold text-emerald-400">
            Map <ArrowRight className="w-3.5 h-3.5 motion-safe:transition-transform group-hover:translate-x-0.5" />
          </span>
        </div>
      </div>
    </Link>
  );
}
