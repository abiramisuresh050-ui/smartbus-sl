import React, { useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';
import { Bus, Clock, MapPin, Navigation } from 'lucide-react';
import passengerTransitService from '../../services/passengerTransitService';

/** Public list of routes with their stops and a map. */
export default function PublicRoutesPage() {
  const [routes, setRoutes] = useState([]);
  const [routeId, setRouteId] = useState('');
  const [searchParams] = useSearchParams();
  const [route, setRoute] = useState(null);
  const [error, setError] = useState('');
  const containerRef = useRef(null);
  const mapRef = useRef(null);
  const layerRef = useRef(null);

  useEffect(() => {
    const map = L.map(containerRef.current).setView([7.1, 80.2], 9);
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
      maxZoom: 19,
    }).addTo(map);
    layerRef.current = L.layerGroup().addTo(map);
    mapRef.current = map;
    return () => map.remove();
  }, []);

  // Routes are taken from the public stop list
  useEffect(() => {
    passengerTransitService
      .searchStops({ limit: 100 })
      .then((stops) => {
        const unique = [...new Map(stops.map((s) => [s.routeId, s])).values()];
        unique.sort((a, b) => a.routeNumber.localeCompare(b.routeNumber));
        setRoutes(unique);
        const wanted = searchParams.get('route');
        if (unique.length > 0) setRouteId(unique.some((r) => r.routeId === wanted) ? wanted : unique[0].routeId);
        else setError('No routes have been published yet.');
      })
      .catch(() => setError('Could not load routes. Please try again later.'));
  }, []);

  useEffect(() => {
    if (!routeId) return undefined;
    let current = true;
    setRoute(null);
    setError('');
    passengerTransitService
      .getRouteLiveMap(routeId)
      .then((data) => current && setRoute(data))
      .catch(() => current && setError('Could not load this route.'));
    return () => {
      current = false;
    };
  }, [routeId]);

  useEffect(() => {
    const layer = layerRef.current;
    layer.clearLayers();
    if (!route?.stops?.length) return;

    const stopPoints = route.stops.map((s) => [Number(s.latitude), Number(s.longitude)]);
    const line = route.path?.length ? route.path : stopPoints;
    L.polyline(line, { color: '#059669', weight: 5, opacity: 0.85 }).addTo(layer);

    route.stops.forEach((stop, index) => {
      const label = document.createElement('span');
      label.textContent = `${index + 1}. ${stop.name}`;
      L.circleMarker(stopPoints[index], { radius: 6, color: '#047857', fillColor: '#ffffff', fillOpacity: 1 })
        .bindTooltip(label)
        .addTo(layer);
    });

    mapRef.current.invalidateSize();
    mapRef.current.fitBounds(line, { padding: [30, 30], animate: false });
  }, [route]);

  return (
    <div className="max-w-6xl mx-auto px-4 sm:px-6 py-10 space-y-6">
      <div>
        <h1 className="text-3xl font-black">Bus routes</h1>
        <p className="mt-2 text-sm text-slate-400">
          Choose a route to see its stops. Sign in to follow buses live and buy tickets.
        </p>
      </div>

      <div className="flex flex-wrap gap-3">
        {routes.map((r) => (
          <button
            key={r.routeId}
            type="button"
            onClick={() => setRouteId(r.routeId)}
            className={`px-4 py-2.5 rounded-xl border text-left text-sm cursor-pointer ${
              r.routeId === routeId
                ? 'border-emerald-500 bg-emerald-500/10'
                : 'border-navy-800 bg-navy-900 hover:border-navy-700'
            }`}
          >
            <span className="font-bold text-emerald-400">Route {r.routeNumber}</span>
            <span className="block text-xs text-slate-300">{r.routeName}</span>
          </button>
        ))}
      </div>

      {error && <p className="text-sm text-amber-400">{error}</p>}

      {route && (
        <div className="flex flex-wrap gap-x-6 gap-y-2 text-sm text-slate-300">
          <span className="flex items-center gap-2">
            <Navigation className="w-4 h-4 text-emerald-400" />
            {route.totalDistanceKm} km
          </span>
          <span className="flex items-center gap-2">
            <Clock className="w-4 h-4 text-emerald-400" />
            About {route.estimatedDurationMin} minutes
          </span>
          <span className="flex items-center gap-2">
            <MapPin className="w-4 h-4 text-emerald-400" />
            {route.stops.length} stops
          </span>
          <span className="flex items-center gap-2">
            <Bus className="w-4 h-4 text-emerald-400" />
            {route.activeBuses.length} on a trip now
          </span>
        </div>
      )}

      <div className="grid lg:grid-cols-3 gap-6">
        {/* "isolate" keeps Leaflet's high z-indexes inside this box */}
        <div
          ref={containerRef}
          className="isolate lg:col-span-2 h-80 sm:h-[480px] rounded-2xl overflow-hidden border border-navy-800"
        />
        <ol className="lg:h-[480px] lg:overflow-y-auto space-y-2">
          {route?.stops.map((stop, index) => (
            <li key={stop.stopId} className="flex items-center gap-3 p-3 rounded-xl bg-navy-900 border border-navy-800">
              <span className="w-7 h-7 shrink-0 rounded-full bg-emerald-500/10 text-emerald-400 text-xs font-bold flex items-center justify-center">
                {index + 1}
              </span>
              <span className="text-sm">{stop.name}</span>
            </li>
          ))}
        </ol>
      </div>

      <p className="text-xs text-slate-500">
        Route lines are approximate road paths and may differ from the roads buses use.
      </p>
    </div>
  );
}
