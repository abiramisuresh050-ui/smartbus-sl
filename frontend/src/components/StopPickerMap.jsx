import React, { useEffect, useRef } from 'react';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';

const COLOMBO = [6.9271, 79.8612];

/** Small map for choosing a stop position: click to fill in latitude and longitude. */
export default function StopPickerMap({ stops = [], latitude, longitude, onPick }) {
  const containerRef = useRef(null);
  const mapRef = useRef(null);
  const stopLayerRef = useRef(null);
  const pickedRef = useRef(null);
  const onPickRef = useRef(onPick);
  onPickRef.current = onPick;

  useEffect(() => {
    const map = L.map(containerRef.current).setView(COLOMBO, 12);
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
      maxZoom: 19,
    }).addTo(map);

    if (stops.length > 0) {
      map.fitBounds(stops.map((s) => [Number(s.latitude), Number(s.longitude)]), { padding: [30, 30], maxZoom: 15 });
    }

    map.on('click', (e) => {
      const { lat, lng } = e.latlng.wrap();
      onPickRef.current(lat.toFixed(6), lng.toFixed(6));
    });

    stopLayerRef.current = L.layerGroup().addTo(map);
    mapRef.current = map;

    // The modal animates in, so measure the map again once it has its final size
    const timer = setTimeout(() => map.invalidateSize(), 300);

    return () => {
      clearTimeout(timer);
      map.remove();
      mapRef.current = null;
      pickedRef.current = null;
    };
  }, []);

  // Existing stops of the route
  useEffect(() => {
    stopLayerRef.current.clearLayers();
    stops.forEach((stop) => {
      const label = document.createElement('span');
      label.textContent = `${stop.sequenceOrder}. ${stop.name}`;
      L.circleMarker([Number(stop.latitude), Number(stop.longitude)], {
        radius: 6,
        color: '#047857',
        fillColor: '#34d399',
        fillOpacity: 1,
      })
        .bindTooltip(label)
        .addTo(stopLayerRef.current);
    });
  }, [stops]);

  // Position currently in the form
  useEffect(() => {
    const map = mapRef.current;
    const lat = parseFloat(latitude);
    const lng = parseFloat(longitude);

    if (pickedRef.current) {
      pickedRef.current.remove();
      pickedRef.current = null;
    }
    if (Number.isNaN(lat) || Number.isNaN(lng) || Math.abs(lat) > 90 || Math.abs(lng) > 180) return;

    pickedRef.current = L.circleMarker([lat, lng], {
      radius: 9,
      color: '#b91c1c',
      fillColor: '#f87171',
      fillOpacity: 0.9,
    }).addTo(map);

    if (!map.getBounds().contains([lat, lng])) map.panTo([lat, lng]);
  }, [latitude, longitude]);

  // "isolate" keeps Leaflet's high z-indexes inside this box
  return <div ref={containerRef} className="isolate h-64 w-full rounded-xl overflow-hidden border border-slate-800" />;
}
