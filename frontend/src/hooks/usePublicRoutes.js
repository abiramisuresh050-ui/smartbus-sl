import { useEffect, useState } from 'react';
import passengerTransitService from '../services/passengerTransitService';

/** Routes with their ordered stops, built from the public stop list. */
export default function usePublicRoutes() {
  const [routes, setRoutes] = useState([]);
  const [status, setStatus] = useState('loading'); // loading | ready | error

  useEffect(() => {
    passengerTransitService
      .searchStops({ limit: 100 })
      .then((stops) => {
        const byRoute = new Map();
        stops.forEach((stop) => {
          if (!byRoute.has(stop.routeId)) {
            const { routeId, routeNumber, routeName } = stop;
            byRoute.set(routeId, { routeId, routeNumber, routeName, stops: [] });
          }
          byRoute.get(stop.routeId).stops.push(stop);
        });

        const list = [...byRoute.values()];
        list.forEach((route) => route.stops.sort((a, b) => a.sequenceOrder - b.sequenceOrder));
        list.sort((a, b) => a.routeNumber.localeCompare(b.routeNumber));
        setRoutes(list);
        setStatus('ready');
      })
      .catch(() => setStatus('error'));
  }, []);

  return { routes, status };
}
