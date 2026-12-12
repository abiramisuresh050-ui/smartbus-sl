import { useEffect, useState } from 'react';
import passengerTransitService from '../services/passengerTransitService';

const REFRESH_MS = 30000;

/**
 * Public live figures per route: distance, duration and the buses on trip right now.
 * Returns { [routeId]: { distanceKm, durationMin, buses } }. Routes that fail to load are left out.
 */
export default function useRouteLive(routes) {
  const [live, setLive] = useState({});
  const key = routes.map((r) => r.routeId).join('|');

  useEffect(() => {
    if (!key) return undefined;
    const ids = key.split('|');
    let cancelled = false;

    const load = async () => {
      if (document.hidden) return;
      const results = await Promise.allSettled(ids.map((id) => passengerTransitService.getRouteLiveMap(id)));
      if (cancelled) return;
      const next = {};
      results.forEach((result, index) => {
        if (result.status !== 'fulfilled') return;
        const map = result.value;
        next[ids[index]] = {
          distanceKm: map.totalDistanceKm,
          durationMin: map.estimatedDurationMin,
          buses: map.activeBuses || [],
        };
      });
      setLive(next);
    };

    load();
    const timer = setInterval(load, REFRESH_MS);
    return () => {
      cancelled = true;
      clearInterval(timer);
    };
  }, [key]);

  return live;
}
