import React, { useState, useEffect, useRef, useMemo } from 'react';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';
import trackingService from '../../services/trackingService';
import telemetryService from '../../services/telemetryService';
import SimulationControlBar from '../../components/SimulationControlBar';
import {
  MapPin,
  Bus,
  Activity,
  Play,
  Square,
  RefreshCw,
  RotateCcw,
  Search,
  Filter,
  Navigation,
  Gauge,
  Users,
  Compass,
  ArrowRight,
  Layers,
  Zap,
  Phone,
  User,
  CheckCircle2,
  AlertCircle,
  X,
  Clock,
  Eye,
  SlidersHorizontal,
  Radio,
} from 'lucide-react';

export default function AdminTrackingPage() {
  const [telemetry, setTelemetry] = useState([]);
  const [corridors, setCorridors] = useState([]);
  const [loading, setLoading] = useState(true);
  const [searchQuery, setSearchQuery] = useState('');
  const [routeFilter, setRouteFilter] = useState('all');
  const [statusFilter, setStatusFilter] = useState('all'); // all, moving, stationary, offline
  const [selectedBusId, setSelectedBusId] = useState(null);
  const [breadcrumbTrail, setBreadcrumbTrail] = useState([]);
  const [feedback, setFeedback] = useState({ type: null, message: null });

  // Auto-refresh interval (in seconds)
  const [refreshInterval, setRefreshInterval] = useState(5);
  // Auto-simulation toggle
  const [showSimStudio, setShowSimStudio] = useState(true);
  const [isSimulating, setIsSimulating] = useState(false);
  const [simulationLoading, setSimulationLoading] = useState(false);

  // Map refs
  const mapContainerRef = useRef(null);
  const mapInstanceRef = useRef(null);
  const markersRef = useRef({});
  const polylinesRef = useRef([]);
  const breadcrumbLineRef = useRef(null);

  // Auto-dismiss feedback
  useEffect(() => {
    if (feedback.message) {
      const timer = setTimeout(() => {
        setFeedback({ type: null, message: null });
      }, 4000);
      return () => clearTimeout(timer);
    }
  }, [feedback]);

  // Fetch telemetry & corridors
  const fetchTelemetryData = async (isBackground = false) => {
    if (!isBackground) setLoading(true);
    try {
      const [telemetryData, corridorsData] = await Promise.all([
        trackingService.getLiveTelemetry(),
        corridors.length === 0 ? trackingService.getCorridors() : Promise.resolve(corridors),
      ]);
      setTelemetry(telemetryData);
      if (corridors.length === 0) setCorridors(corridorsData);
    } catch (err) {
      console.error('Failed to load live tracking data:', err);
      if (!isBackground) {
        setFeedback({
          type: 'error',
          message: 'Failed to fetch live GPS telemetry. Check server connection.',
        });
      }
    } finally {
      if (!isBackground) setLoading(false);
    }
  };

  useEffect(() => {
    fetchTelemetryData();
  }, []);

  // Periodic polling
  useEffect(() => {
    if (!refreshInterval || refreshInterval <= 0) return;
    const intervalId = setInterval(() => {
      fetchTelemetryData(true);
    }, refreshInterval * 1000);

    return () => clearInterval(intervalId);
  }, [refreshInterval]);

  // Periodic simulation step
  useEffect(() => {
    if (!isSimulating) return;

    const simInterval = setInterval(async () => {
      try {
        await trackingService.advanceSimulation();
        fetchTelemetryData(true);
      } catch (err) {
        console.error('Simulation step error:', err);
      }
    }, 3500);

    return () => clearInterval(simInterval);
  }, [isSimulating]);

  // One-click manual simulation step
  const handleManualSimulateStep = async () => {
    setSimulationLoading(true);
    try {
      const result = await trackingService.advanceSimulation();
      setFeedback({
        type: 'success',
        message: result.message || 'Advanced fleet simulation step successfully!',
      });
      await fetchTelemetryData(true);
    } catch (err) {
      console.error('Failed to step simulation:', err);
      setFeedback({ type: 'error', message: 'Could not advance simulation.' });
    } finally {
      setSimulationLoading(false);
    }
  };

  // -------------------------------------------------------------------------
  // LEAFLET MAP INITIALIZATION & TILE SETUP
  // -------------------------------------------------------------------------
  useEffect(() => {
    if (!mapContainerRef.current) return;
    if (mapInstanceRef.current) return; // Already initialized

    // Default center on Sri Lanka Western Province (Colombo)
    const map = L.map(mapContainerRef.current, {
      center: [6.865, 79.915],
      zoom: 12,
      zoomControl: false,
    });

    // Custom zoom control in bottom right
    L.control.zoom({ position: 'bottomright' }).addTo(map);

    // OpenStreetMap tiles (free, no API key)
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution:
        '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
      maxZoom: 19,
    }).addTo(map);

    mapInstanceRef.current = map;

    return () => {
      map.remove();
      mapInstanceRef.current = null;
    };
  }, []);

  // -------------------------------------------------------------------------
  // DRAW CORRIDOR WAYPOINT LINES & STATION PINS
  // -------------------------------------------------------------------------
  useEffect(() => {
    const map = mapInstanceRef.current;
    if (!map || corridors.length === 0) return;

    // Remove existing polylines & stops
    polylinesRef.current.forEach((layer) => map.removeLayer(layer));
    polylinesRef.current = [];

    const corridorColors = ['#38bdf8', '#818cf8', '#a855f7', '#34d399', '#f59e0b'];

    corridors.forEach((corridor, idx) => {
      const stops = corridor.stops || [];
      if (stops.length < 2) return;

      // Road geometry from the API; straight lines between stops if it is missing
      const latlngs = corridor.path?.length
        ? corridor.path
        : stops.map((s) => [parseFloat(s.latitude), parseFloat(s.longitude)]);
      const color = corridorColors[idx % corridorColors.length];

      // Draw polyline
      const line = L.polyline(latlngs, {
        color: color,
        weight: 4,
        opacity: 0.65,
        dashArray: '8, 8',
      }).addTo(map);

      line.bindPopup(`
        <div style="font-family: inherit; color: #0f172a; padding: 4px;">
          <strong style="color: #0284c7; font-size: 13px;">Route ${corridor.routeNumber}</strong><br />
          <span style="font-size: 12px; font-weight: 600;">${corridor.origin} ↔ ${corridor.destination}</span><br />
          <span style="font-size: 11px; color: #64748b;">${stops.length} Station Waypoints • ${corridor.totalDistanceKm} km</span>
        </div>
      `);

      polylinesRef.current.push(line);

      // Draw Station Pins
      stops.forEach((st) => {
        const stopMarker = L.circleMarker([parseFloat(st.latitude), parseFloat(st.longitude)], {
          radius: 5,
          fillColor: '#0f172a',
          color: color,
          weight: 2,
          opacity: 0.9,
          fillOpacity: 1,
        }).addTo(map);

        stopMarker.bindPopup(`
          <div style="font-family: inherit; color: #0f172a; padding: 4px;">
            <div style="font-size: 10px; font-weight: 700; text-transform: uppercase; color: #64748b;">Station Waypoint #${st.sequenceOrder}</div>
            <strong style="font-size: 13px; color: #0f172a;">${st.name}</strong><br />
            <span style="font-size: 11px; color: #0284c7; font-weight: 600;">Route ${corridor.routeNumber}</span>
          </div>
        `);

        polylinesRef.current.push(stopMarker);
      });
    });
  }, [corridors]);

  // -------------------------------------------------------------------------
  // UPDATE LIVE BUS MARKERS WITH GLIDING & ANIMATIONS
  // -------------------------------------------------------------------------
  useEffect(() => {
    const map = mapInstanceRef.current;
    if (!map) return;

    const currentMarkers = markersRef.current;
    const seenBusIds = new Set();
    const bounds = [];

    telemetry.forEach((bus) => {
      seenBusIds.add(bus.busId);
      const hasCoords = bus.latitude !== null && bus.longitude !== null;
      if (!hasCoords) return;

      const lat = parseFloat(bus.latitude);
      const lng = parseFloat(bus.longitude);
      bounds.push([lat, lng]);

      const isMoving = bus.telemetryStatus === 'Moving';
      const isStationary = bus.telemetryStatus === 'Stationary';

      // Status-specific styling
      const pulseColor = isMoving ? 'rgba(16, 185, 129, 0.4)' : isStationary ? 'rgba(245, 158, 11, 0.4)' : 'rgba(100, 116, 139, 0.3)';
      const badgeBg = isMoving ? 'background: #10b981;' : isStationary ? 'background: #f59e0b;' : 'background: #64748b;';
      const speedBadge = isMoving ? `${Math.round(bus.speedKmh)} km/h` : isStationary ? '0 km/h' : 'Off';

      // Custom HTML Marker Icon
      const customHtml = `
        <div class="custom-bus-marker" style="position: relative; width: 44px; height: 44px; display: flex; align-items: center; justify-content: center; cursor: pointer; transition: transform 0.4s ease-out;">
          ${
            isMoving
              ? `<div style="position: absolute; width: 42px; height: 42px; border-radius: 9999px; background: ${pulseColor}; animation: ping 1.8s cubic-bezier(0, 0, 0.2, 1) infinite;"></div>`
              : ''
          }
          <div style="width: 32px; height: 32px; border-radius: 12px; ${badgeBg} color: #0f172a; display: flex; align-items: center; justify-content: center; box-shadow: 0 4px 14px rgba(0,0,0,0.5); border: 2px solid #ffffff; z-index: 10;">
            <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="#0f172a" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round">
              <path d="M8 6v6"></path><path d="M15 6v6"></path><path d="M2 12h19.6"></path>
              <path d="M18 18h3s.5-1.7.8-2.8c.1-.4.2-.8.2-1.2 0-.4-.1-.8-.2-1.2l-1.4-5C20.1 6.8 19.1 6 18 6H4c-1.1 0-2.1.8-2.4 1.8L.2 12.8c-.1.4-.2.8-.2 1.2 0 .4.1.8.2 1.2.3 1.1.8 2.8.8 2.8h3"></path>
              <circle cx="7" cy="18" r="2"></circle><circle cx="17" cy="18" r="2"></circle>
            </svg>
          </div>
          <div style="position: absolute; bottom: -8px; background: #0f172a; color: #f8fafc; font-size: 9px; font-weight: 800; padding: 1px 5px; border-radius: 6px; border: 1px solid #334155; white-space: nowrap; z-index: 11; font-family: monospace;">
            ${speedBadge}
          </div>
        </div>
      `;

      const icon = L.divIcon({
        html: customHtml,
        className: 'bus-pin-wrapper',
        iconSize: [44, 44],
        iconAnchor: [22, 22],
        popupAnchor: [0, -20],
      });

      // Popup Content
      const popupContent = `
        <div style="font-family: inherit; color: #0f172a; min-width: 210px; padding: 4px;">
          <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 4px;">
            <strong style="font-size: 14px; color: #0f172a;">${bus.registrationNumber}</strong>
            <span style="font-size: 10px; font-weight: 700; padding: 2px 6px; border-radius: 6px; ${
              isMoving ? 'background: #d1fae5; color: #065f46;' : 'background: #fef3c7; color: #92400e;'
            }">${bus.telemetryStatus.toUpperCase()}</span>
          </div>

          <div style="font-size: 11px; color: #0284c7; font-weight: 700; margin-bottom: 6px;">
            Route ${bus.currentRouteNumber || 'N/A'}: ${bus.currentRouteName || 'Unassigned'}
          </div>

          <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 6px; background: #f1f5f9; padding: 6px; border-radius: 8px; margin-bottom: 6px; font-size: 11px;">
            <div>
              <span style="color: #64748b; font-size: 10px;">Speed</span><br />
              <strong style="color: #0f172a; font-size: 12px;">${bus.speedKmh} km/h</strong>
            </div>
            <div>
              <span style="color: #64748b; font-size: 10px;">Occupancy</span><br />
              <strong style="color: #0f172a; font-size: 12px;">${bus.currentOccupancy} / ${bus.capacity} (${bus.crowdLevel})</strong>
            </div>
          </div>

          <div style="font-size: 11px; color: #334155; margin-bottom: 4px;">
            <strong>Driver:</strong> ${bus.assignedDriverName || 'No driver assigned'}
          </div>

          <div style="font-size: 10px; color: #94a3b8; font-family: monospace;">
            Last sync: ${bus.secondsSinceLastPing !== null ? `${bus.secondsSinceLastPing}s ago` : 'Never'}
          </div>
        </div>
      `;

      if (currentMarkers[bus.busId]) {
        // Smoothly glide marker to new position
        const existingMarker = currentMarkers[bus.busId];
        existingMarker.setLatLng([lat, lng]);
        existingMarker.setIcon(icon);
        existingMarker.setPopupContent(popupContent);
      } else {
        // Create new marker
        const newMarker = L.marker([lat, lng], { icon }).addTo(map);
        newMarker.bindPopup(popupContent);
        newMarker.on('click', () => {
          setSelectedBusId(bus.busId);
          loadBreadcrumbs(bus.busId);
        });
        currentMarkers[bus.busId] = newMarker;
      }
    });

    // Cleanup markers for removed buses
    Object.keys(currentMarkers).forEach((id) => {
      if (!seenBusIds.has(id)) {
        map.removeLayer(currentMarkers[id]);
        delete currentMarkers[id];
      }
    });
  }, [telemetry]);

  // Load and draw breadcrumb path for selected bus
  const loadBreadcrumbs = async (busId) => {
    try {
      const history = await trackingService.getBusHistory(busId);
      setBreadcrumbTrail(history);

      const map = mapInstanceRef.current;
      if (!map) return;

      if (breadcrumbLineRef.current) {
        map.removeLayer(breadcrumbLineRef.current);
      }

      if (history.length > 1) {
        const coords = history.map((p) => [parseFloat(p.latitude), parseFloat(p.longitude)]);
        const line = L.polyline(coords, {
          color: '#10b981',
          weight: 4,
          opacity: 0.8,
          smoothFactor: 1,
        }).addTo(map);

        breadcrumbLineRef.current = line;
      }
    } catch (err) {
      console.error('Failed to load breadcrumbs:', err);
    }
  };

  // Center and focus map on a specific bus
  const focusBusOnMap = (bus) => {
    if (bus.latitude === null || bus.longitude === null) {
      setFeedback({ type: 'error', message: `Bus ${bus.registrationNumber} has no GPS signal.` });
      return;
    }
    const map = mapInstanceRef.current;
    if (!map) return;

    setSelectedBusId(bus.busId);
    map.flyTo([parseFloat(bus.latitude), parseFloat(bus.longitude)], 15, {
      duration: 1.2,
      easeLinearity: 0.25,
    });

    // Open popup
    const marker = markersRef.current[bus.busId];
    if (marker) {
      marker.openPopup();
    }
    loadBreadcrumbs(bus.busId);
  };

  const handleResetOccupancy = async (e, busId, regNumber) => {
    e.stopPropagation();
    if (!window.confirm(`Reset passenger count to 0 for bus ${regNumber || busId}? This will record a terminal calibration event.`)) return;

    try {
      await telemetryService.resetBusOccupancy(busId);
      setTelemetry((prev) =>
        prev.map((b) =>
          b.busId === busId
            ? { ...b, currentOccupancy: 0, occupancyRate: 0, crowdLevel: 'Low' }
            : b
        )
      );
      setFeedback({
        type: 'success',
        message: `Bus ${regNumber || busId} occupancy reset to 0 (Low crowd).`,
      });
    } catch (err) {
      console.error('Failed to reset bus occupancy:', err);
      setFeedback({ type: 'error', message: 'Could not reset bus occupancy.' });
    }
  };

  // Filtered Telemetry List
  const filteredBuses = useMemo(() => {
    return telemetry.filter((b) => {
      if (routeFilter !== 'all' && b.currentRouteId !== routeFilter) return false;
      if (statusFilter === 'moving' && b.telemetryStatus !== 'Moving') return false;
      if (statusFilter === 'stationary' && b.telemetryStatus !== 'Stationary') return false;
      if (statusFilter === 'offline' && b.telemetryStatus !== 'Offline') return false;

      if (searchQuery.trim()) {
        const q = searchQuery.toLowerCase().trim();
        const matchesId = b.busId?.toLowerCase().includes(q);
        const matchesReg = b.registrationNumber?.toLowerCase().includes(q);
        const matchesRoute = b.currentRouteNumber?.toLowerCase().includes(q) ||
                             b.currentRouteName?.toLowerCase().includes(q);
        const matchesDriver = b.assignedDriverName?.toLowerCase().includes(q);

        if (!matchesId && !matchesReg && !matchesRoute && !matchesDriver) {
          return false;
        }
      }
      return true;
    });
  }, [telemetry, routeFilter, statusFilter, searchQuery]);

  // Telemetry KPIs
  const movingCount = useMemo(() => telemetry.filter((b) => b.telemetryStatus === 'Moving').length, [telemetry]);
  const stationaryCount = useMemo(() => telemetry.filter((b) => b.telemetryStatus === 'Stationary').length, [telemetry]);
  const offlineCount = useMemo(() => telemetry.filter((b) => b.telemetryStatus === 'Offline').length, [telemetry]);

  return (
    <div className="h-[calc(100vh-5rem)] flex flex-col font-sans -m-6 overflow-hidden">
      {/* Toast Feedback */}
      {feedback.message && (
        <div
          className={`fixed top-5 right-5 z-50 flex items-center space-x-3 px-4 py-3 rounded-xl shadow-2xl border backdrop-blur-md transition-all duration-300 animate-slide-in ${
            feedback.type === 'success'
              ? 'bg-emerald-950/90 border-emerald-500/50 text-emerald-200'
              : 'bg-rose-950/90 border-rose-500/50 text-rose-200'
          }`}
        >
          {feedback.type === 'success' ? (
            <CheckCircle2 className="w-5 h-5 text-emerald-400 shrink-0" />
          ) : (
            <AlertCircle className="w-5 h-5 text-rose-400 shrink-0" />
          )}
          <span className="text-sm font-medium">{feedback.message}</span>
          <button
            onClick={() => setFeedback({ type: null, message: null })}
            className="p-1 rounded-lg hover:bg-white/10 text-slate-400 hover:text-white"
          >
            <X className="w-4 h-4" />
          </button>
        </div>
      )}

      {/* Top Telemetry & Control Bar */}
      <div className="bg-slate-900 border-b border-slate-800 px-6 py-3 flex flex-wrap items-center justify-between gap-4 shrink-0 z-10">
        <div className="flex items-center space-x-4">
          <div className="flex items-center space-x-2.5">
            <div className="w-9 h-9 rounded-xl bg-gradient-to-tr from-emerald-500 to-teal-400 flex items-center justify-center shadow-lg shadow-emerald-500/20 text-slate-950">
              <Compass className="w-5 h-5 font-bold" />
            </div>
            <div>
              <h2 className="text-base font-bold text-white flex items-center space-x-2">
                <span>Live Fleet Radar</span>
                <span className="flex h-2 w-2 relative">
                  <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-emerald-400 opacity-75"></span>
                  <span className="relative inline-flex rounded-full h-2 w-2 bg-emerald-500"></span>
                </span>
              </h2>
              <p className="text-[11px] text-slate-400">OpenStreetMap GPS Live Tracking Engine</p>
            </div>
          </div>

          {/* Quick Metrics Badges */}
          <div className="hidden lg:flex items-center space-x-2 pl-4 border-l border-slate-800">
            <div className="flex items-center space-x-1.5 px-2.5 py-1 rounded-lg bg-emerald-950/40 border border-emerald-500/30 text-emerald-400 text-xs font-semibold">
              <span className="w-2 h-2 rounded-full bg-emerald-400 animate-pulse"></span>
              <span>{movingCount} Moving</span>
            </div>
            <div className="flex items-center space-x-1.5 px-2.5 py-1 rounded-lg bg-amber-950/40 border border-amber-500/30 text-amber-400 text-xs font-semibold">
              <span className="w-2 h-2 rounded-full bg-amber-400"></span>
              <span>{stationaryCount} Stationary</span>
            </div>
            <div className="flex items-center space-x-1.5 px-2.5 py-1 rounded-lg bg-slate-800 border border-slate-700 text-slate-400 text-xs font-semibold">
              <span className="w-2 h-2 rounded-full bg-slate-500"></span>
              <span>{offlineCount} Offline</span>
            </div>
          </div>
        </div>

        {/* Controls (Simulation Studio & Auto-refresh) */}
        <div className="flex items-center space-x-3">
          {/* Simulation Studio Toggle Button */}
          <button
            onClick={() => setShowSimStudio(!showSimStudio)}
            className={`flex items-center space-x-1.5 px-3 py-1.5 rounded-xl text-xs font-bold transition border cursor-pointer ${
              showSimStudio
                ? 'bg-indigo-600 text-white border-indigo-500 shadow-md shadow-indigo-600/30'
                : 'bg-slate-950 text-slate-300 hover:text-white hover:bg-slate-800 border-slate-800'
            }`}
            title="Toggle Live Fleet Simulation Control Studio"
          >
            <Radio className={`w-3.5 h-3.5 ${showSimStudio ? 'animate-pulse' : 'text-indigo-400'}`} />
            <span>Simulation Studio</span>
          </button>

          {/* Refresh Polling Dropdown */}
          <div className="flex items-center space-x-1.5 bg-slate-950 border border-slate-800 rounded-xl px-2.5 py-1.5 text-xs text-slate-300">
            <Clock className="w-3.5 h-3.5 text-slate-500" />
            <span className="text-slate-500">Sync:</span>
            <select
              value={refreshInterval}
              onChange={(e) => setRefreshInterval(Number(e.target.value))}
              className="bg-transparent text-slate-200 font-medium focus:outline-none cursor-pointer"
            >
              <option value="3" className="bg-slate-900">3s</option>
              <option value="5" className="bg-slate-900">5s</option>
              <option value="10" className="bg-slate-900">10s</option>
              <option value="30" className="bg-slate-900">30s</option>
              <option value="0" className="bg-slate-900">Paused</option>
            </select>
          </div>

          <button
            onClick={() => fetchTelemetryData(false)}
            disabled={loading}
            className="p-2 rounded-xl bg-slate-950 border border-slate-800 text-slate-400 hover:text-white hover:bg-slate-800 transition disabled:opacity-50 cursor-pointer"
            title="Manual refresh"
          >
            <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin text-emerald-400' : ''}`} />
          </button>
        </div>
      </div>

      {/* Embedded Simulation Studio Control Bar */}
      {showSimStudio && (
        <div className="px-6 py-2.5 bg-slate-950/95 border-b border-slate-800 shrink-0">
          <SimulationControlBar onTickCompleted={() => fetchTelemetryData(true)} />
        </div>
      )}

      {/* Main Workspace (Map on Left + Telemetry List on Right) */}
      <div className="flex-1 flex flex-col md:flex-row relative min-h-0 overflow-hidden">
        {/* Leaflet Map Canvas */}
        <div className="flex-1 h-full w-full relative z-0">
          <div ref={mapContainerRef} className="w-full h-full bg-slate-950" />

          {/* Map Overlay Badge */}
          <div className="absolute top-4 left-4 z-[400] bg-slate-900/90 border border-slate-800 backdrop-blur-md rounded-2xl p-3 shadow-2xl flex items-center space-x-3 pointer-events-none">
            <div className="w-8 h-8 rounded-xl bg-sky-500/10 border border-sky-500/20 flex items-center justify-center text-sky-400 shrink-0">
              <Layers className="w-4 h-4" />
            </div>
            <div>
              <div className="text-xs font-bold text-white">Colombo Transit Grid</div>
              <div className="text-[10px] text-slate-400">
                {corridors.length} Corridors Active • {telemetry.length} Fleet Vehicles
              </div>
            </div>
          </div>
        </div>

        {/* Fleet Telemetry Radar Sidebar */}
        <div className="w-full md:w-96 bg-slate-900/95 border-l border-slate-800 flex flex-col shrink-0 z-10 backdrop-blur-md">
          {/* Sidebar Search & Filters */}
          <div className="p-4 border-b border-slate-800 space-y-2.5">
            <div className="relative">
              <Search className="w-3.5 h-3.5 absolute left-3 top-1/2 -translate-y-1/2 text-slate-500" />
              <input
                type="text"
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                placeholder="Search bus, route, or driver..."
                className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-9 pr-3 py-1.5 text-xs text-white placeholder-slate-500 focus:outline-none focus:border-emerald-500"
              />
              {searchQuery && (
                <button
                  onClick={() => setSearchQuery('')}
                  className="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-500 hover:text-white"
                >
                  <X className="w-3 h-3" />
                </button>
              )}
            </div>

            <div className="flex items-center space-x-2">
              <select
                value={statusFilter}
                onChange={(e) => setStatusFilter(e.target.value)}
                className="flex-1 bg-slate-950 border border-slate-800 rounded-xl px-2.5 py-1.5 text-xs text-slate-200 focus:outline-none focus:border-emerald-500 cursor-pointer"
              >
                <option value="all">All Statuses ({telemetry.length})</option>
                <option value="moving">Moving ({movingCount})</option>
                <option value="stationary">Stationary ({stationaryCount})</option>
                <option value="offline">Offline ({offlineCount})</option>
              </select>

              <select
                value={routeFilter}
                onChange={(e) => setRouteFilter(e.target.value)}
                className="flex-1 bg-slate-950 border border-slate-800 rounded-xl px-2.5 py-1.5 text-xs text-slate-200 focus:outline-none focus:border-emerald-500 cursor-pointer"
              >
                <option value="all">All Corridors</option>
                {corridors.map((c) => (
                  <option key={c.routeId} value={c.routeId}>
                    Route {c.routeNumber}
                  </option>
                ))}
              </select>
            </div>
          </div>

          {/* Vehicle Telemetry List */}
          <div className="flex-1 overflow-y-auto p-3 space-y-2.5 min-h-0">
            {filteredBuses.length === 0 ? (
              <div className="py-12 text-center text-xs text-slate-500 italic">
                No vehicles matching current filters.
              </div>
            ) : (
              filteredBuses.map((bus) => {
                const isSelected = selectedBusId === bus.busId;
                const isMoving = bus.telemetryStatus === 'Moving';
                const isStationary = bus.telemetryStatus === 'Stationary';

                return (
                  <div
                    key={bus.busId}
                    onClick={() => focusBusOnMap(bus)}
                    className={`p-3.5 rounded-2xl border transition cursor-pointer ${
                      isSelected
                        ? 'bg-slate-800/90 border-emerald-500/80 shadow-lg shadow-emerald-500/10'
                        : 'bg-slate-950/60 border-slate-800/80 hover:border-slate-700 hover:bg-slate-950/90'
                    }`}
                  >
                    {/* Top Row: Reg, Status, Speed */}
                    <div className="flex items-center justify-between mb-2">
                      <div className="flex items-center space-x-2">
                        <div
                          className={`w-7 h-7 rounded-lg flex items-center justify-center font-bold text-xs ${
                            isMoving
                              ? 'bg-emerald-500/20 text-emerald-400'
                              : isStationary
                              ? 'bg-amber-500/20 text-amber-400'
                              : 'bg-slate-800 text-slate-500'
                          }`}
                        >
                          <Bus className="w-3.5 h-3.5" />
                        </div>
                        <div>
                          <div className="text-xs font-bold text-white">{bus.registrationNumber}</div>
                          <div className="text-[10px] text-slate-500 font-mono">{bus.busId}</div>
                        </div>
                      </div>

                      <div className="flex items-center space-x-2">
                        <span
                          className={`text-[10px] font-bold px-2 py-0.5 rounded-full border ${
                            isMoving
                              ? 'bg-emerald-950/40 border-emerald-500/40 text-emerald-400'
                              : isStationary
                              ? 'bg-amber-950/40 border-amber-500/40 text-amber-400'
                              : 'bg-slate-800 border-slate-700 text-slate-400'
                          }`}
                        >
                          {bus.telemetryStatus}
                        </span>

                        <div className="text-right">
                          <div className="text-xs font-extrabold text-white font-mono">{Math.round(bus.speedKmh)} km/h</div>
                        </div>
                      </div>
                    </div>

                    {/* Corridor Line Info */}
                    <div className="text-[11px] font-medium text-slate-300 flex items-center space-x-1.5 mb-2">
                      <span className="px-1.5 py-0.5 rounded bg-sky-500/10 text-sky-400 font-bold text-[10px]">
                        R-{bus.currentRouteNumber || 'N/A'}
                      </span>
                      <span className="truncate">{bus.currentRouteName || 'Unassigned Corridor'}</span>
                    </div>

                    {/* Driver & Occupancy Meter */}
                    <div className="pt-2 border-t border-slate-800/80 flex items-center justify-between text-[11px] text-slate-400">
                      <div className="flex items-center space-x-1 truncate max-w-[130px]">
                        <User className="w-3 h-3 text-purple-400 shrink-0" />
                        <span className="truncate">{bus.assignedDriverName || 'No Driver'}</span>
                      </div>

                      <div className="flex items-center space-x-2 font-mono">
                        <span
                          className={`px-1.5 py-0.5 rounded text-[10px] font-bold ${
                            bus.crowdLevel === 'Low'
                              ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20'
                              : bus.crowdLevel === 'Moderate'
                              ? 'bg-amber-500/10 text-amber-400 border border-amber-500/20'
                              : 'bg-rose-500/10 text-rose-400 border border-rose-500/20'
                          }`}
                        >
                          {bus.crowdLevel}
                        </span>

                        <div className="flex items-center space-x-1">
                          <Users className="w-3 h-3 text-teal-400 shrink-0" />
                          <span>{bus.currentOccupancy}/{bus.capacity}</span>
                        </div>

                        <button
                          onClick={(e) => handleResetOccupancy(e, bus.busId, bus.registrationNumber)}
                          title="Reset occupancy to 0 (terminal calibration)"
                          className="p-1 rounded bg-slate-800 hover:bg-slate-700 text-slate-400 hover:text-amber-400 transition cursor-pointer"
                        >
                          <RotateCcw className="w-2.5 h-2.5" />
                        </button>
                      </div>
                    </div>
                  </div>
                );
              })
            )}
          </div>
        </div>
      </div>
    </div>
  );
}

