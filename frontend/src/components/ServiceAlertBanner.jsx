import React, { useState, useEffect } from 'react';
import passengerTransitService from '../services/passengerTransitService';
import {
  AlertTriangle,
  Flame,
  CloudRain,
  Clock,
  Info,
  X,
  ChevronDown,
  ChevronUp,
  ShieldAlert,
  Radio,
} from 'lucide-react';

export default function ServiceAlertBanner({ routeId = null }) {
  const [alerts, setAlerts] = useState([]);
  const [currentIndex, setCurrentIndex] = useState(0);
  const [expanded, setExpanded] = useState(false);
  const [dismissed, setDismissed] = useState(false);

  useEffect(() => {
    let isMounted = true;
    const fetchAlerts = async () => {
      try {
        const data = await passengerTransitService.getPublicAlerts(routeId);
        if (isMounted) {
          setAlerts(data || []);
        }
      } catch (err) {
        console.warn('Could not fetch transit alerts:', err);
      }
    };

    fetchAlerts();
    const interval = setInterval(fetchAlerts, 20000); // Check every 20s

    return () => {
      isMounted = false;
      clearInterval(interval);
    };
  }, [routeId]);

  if (dismissed || alerts.length === 0) return null;

  const currentAlert = alerts[currentIndex] || alerts[0];
  const severity = (currentAlert.severity || 'Medium').toLowerCase();

  const isCritical = severity === 'critical';
  const isHigh = severity === 'high';

  const themeClasses = isCritical
    ? 'bg-rose-950/95 border-rose-500/60 text-rose-200'
    : isHigh
    ? 'bg-amber-950/95 border-amber-500/60 text-amber-200'
    : 'bg-indigo-950/95 border-indigo-500/60 text-indigo-200';

  const badgeClasses = isCritical
    ? 'bg-rose-500/20 text-rose-300 border-rose-500/40'
    : isHigh
    ? 'bg-amber-500/20 text-amber-300 border-amber-500/40'
    : 'bg-indigo-500/20 text-indigo-300 border-indigo-500/40';

  const iconColor = isCritical ? 'text-rose-400' : isHigh ? 'text-amber-400' : 'text-indigo-400';

  return (
    <div
      className={`border rounded-2xl shadow-xl p-3 sm:p-4 backdrop-blur-md transition-all ${themeClasses}`}
    >
      <div className="flex items-start justify-between gap-3">
        <div className="flex items-start gap-3">
          <div className="mt-0.5 shrink-0">
            {isCritical ? (
              <ShieldAlert className={`w-5 h-5 ${iconColor} animate-bounce`} />
            ) : isHigh ? (
              <AlertTriangle className={`w-5 h-5 ${iconColor} animate-pulse`} />
            ) : (
              <Info className={`w-5 h-5 ${iconColor}`} />
            )}
          </div>

          <div className="space-y-1">
            <div className="flex flex-wrap items-center gap-2">
              <span className={`px-2 py-0.5 rounded-full text-[10px] font-extrabold uppercase border ${badgeClasses}`}>
                {currentAlert.severity} Alert
              </span>

              {currentAlert.affectedRouteNumber && (
                <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-slate-900/80 text-white border border-slate-700">
                  Route {currentAlert.affectedRouteNumber}
                </span>
              )}

              {currentAlert.expectedDelayMinutes && (
                <span className="inline-flex items-center gap-1 text-[11px] font-semibold text-amber-300">
                  <Clock className="w-3 h-3" />
                  +{currentAlert.expectedDelayMinutes}m delay
                </span>
              )}
            </div>

            <h4 className="text-xs sm:text-sm font-bold text-white leading-tight">
              {currentAlert.headline}
            </h4>

            {expanded && (
              <p className="text-xs opacity-90 pt-1 border-t border-white/10 leading-relaxed">
                {currentAlert.description}
              </p>
            )}
          </div>
        </div>

        {/* Right Action Controls */}
        <div className="flex items-center gap-1 shrink-0">
          {alerts.length > 1 && (
            <div className="text-[10px] font-mono opacity-75 mr-1">
              {currentIndex + 1}/{alerts.length}
            </div>
          )}

          <button
            onClick={() => setExpanded(!expanded)}
            className="p-1 rounded-lg hover:bg-white/10 transition text-xs flex items-center"
            title={expanded ? 'Collapse notice' : 'Expand details'}
          >
            {expanded ? <ChevronUp className="w-4 h-4" /> : <ChevronDown className="w-4 h-4" />}
          </button>

          <button
            onClick={() => setDismissed(true)}
            className="p-1 rounded-lg hover:bg-white/10 transition text-xs"
            title="Dismiss notice"
          >
            <X className="w-4 h-4" />
          </button>
        </div>
      </div>

      {/* Multiple Alerts Indicator Pager */}
      {alerts.length > 1 && (
        <div className="mt-2 pt-2 border-t border-white/10 flex items-center justify-between text-[11px]">
          <span className="opacity-75">Multiple corridor notices active</span>
          <div className="flex items-center gap-1">
            {alerts.map((_, idx) => (
              <button
                key={idx}
                onClick={() => setCurrentIndex(idx)}
                className={`w-2 h-2 rounded-full transition-all ${
                  idx === currentIndex ? 'bg-white w-4' : 'bg-white/40'
                }`}
              />
            ))}
          </div>
        </div>
      )}
    </div>
  );
}

