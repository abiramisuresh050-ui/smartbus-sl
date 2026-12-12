import React, { useState, useEffect, useRef, useMemo } from 'react';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';
import { usePassengerAuth } from '../../contexts/PassengerAuthContext';
import passengerTransitService from '../../services/passengerTransitService';
import ServiceAlertBanner from '../../components/ServiceAlertBanner';
import EtaSourceTag from '../../components/EtaSourceTag';
import {
  Bus,
  MapPin,
  Clock,
  Users,
  Navigation,
  ArrowRight,
  ArrowLeftRight,
  Search,
  Star,
  RefreshCw,
  AlertCircle,
  CheckCircle2,
  Sparkles,
  ShieldCheck,
  ChevronDown,
  ChevronUp,
  Compass,
  LocateFixed,
  Eye,
  CreditCard,
  Phone,
  Calendar,
  Layers,
  X,
  Gauge,
  Radio,
} from 'lucide-react';

export default function PassengerDashboardPage() {
  const { passenger } = usePassengerAuth();

  // Active top navigation tab: 'finder', 'map', 'arrivals'
  const [activeTab, setActiveTab] = useState('finder');

  // Commuter Feedback notification
  const [feedback, setFeedback] = useState({ type: null, message: null });

  // -------------------------------------------------------------------------
  // TAB 1: ROUTE FINDER / JOURNEY PLANNER STATE
  // -------------------------------------------------------------------------
  const [originInput, setOriginInput] = useState('');
  const [selectedOrigin, setSelectedOrigin] = useState(null);
  const [originSuggestions, setOriginSuggestions] = useState([]);
  const [showOriginSuggestions, setShowOriginSuggestions] = useState(false);

  const [destInput, setDestInput] = useState('');
  const [selectedDest, setSelectedDest] = useState(null);
  const [destSuggestions, setDestSuggestions] = useState([]);
  const [showDestSuggestions, setShowDestSuggestions] = useState(false);

  const [locatingUser, setLocatingUser] = useState(false);
  const [searchingRoutes, setSearchingRoutes] = useState(false);
  const [journeyResults, setJourneyResults] = useState(null);
  const [expandedStops, setExpandedStops] = useState({});

  // -------------------------------------------------------------------------
  // TAB 2: LIVE CORRIDOR MAP STATE
  // -------------------------------------------------------------------------
  const [allStopsList, setAllStopsList] = useState([]);
  const [selectedRouteId, setSelectedRouteId] = useState('');
  const [routeCorridorMap, setRouteCorridorMap] = useState(null);
  const [mapLoading, setMapLoading] = useState(false);
  const [autoRefreshMap, setAutoRefreshMap] = useState(true);

  // Map DOM refs
  const mapContainerRef = useRef(null);
  const mapInstanceRef = useRef(null);
  const markersRef = useRef({});
  const polylineRef = useRef(null);
  const stationMarkersRef = useRef([]);

  // -------------------------------------------------------------------------
  // TAB 3: STATION ARRIVALS BOARD STATE
  // -------------------------------------------------------------------------
  const [selectedStationStopId, setSelectedStationStopId] = useState('');
  const [stationArrivals, setStationArrivals] = useState(null);
  const [arrivalsLoading, setArrivalsLoading] = useState(false);

  // -------------------------------------------------------------------------
  // COMMUTER FAVORITES STATE
  // -------------------------------------------------------------------------
  const [favorites, setFavorites] = useState([]);
  const [favoritesLoading, setFavoritesLoading] = useState(false);

  // -------------------------------------------------------------------------
  // MODAL: LIVE BUS TRACKING DRILL-DOWN
  // -------------------------------------------------------------------------
  const [trackingBusId, setTrackingBusId] = useState(null);
  const [busLiveDetail, setBusLiveDetail] = useState(null);
  const [busDetailLoading, setBusDetailLoading] = useState(false);

  // Auto-dismiss feedback
  useEffect(() => {
    if (feedback.message) {
      const timer = setTimeout(() => {
        setFeedback({ type: null, message: null });
      }, 4000);
      return () => clearTimeout(timer);
    }
  }, [feedback]);

  // Load initial stops and favorites
  useEffect(() => {
    loadInitialData();
  }, []);

  const loadInitialData = async () => {
    try {
      const [stopsData, favData] = await Promise.allSettled([
        passengerTransitService.searchStops({ limit: 100 }),
        passenger ? passengerTransitService.getFavorites() : Promise.resolve([]),
      ]);

      if (stopsData.status === 'fulfilled') {
        setAllStopsList(stopsData.value);
        if (stopsData.value.length > 0) {
          // Pre-select first stop for arrivals board
          setSelectedStationStopId(stopsData.value[0].stopId);
          // Pre-select first route for corridor map
          setSelectedRouteId(stopsData.value[0].routeId);
        }
      }

      if (favData.status === 'fulfilled' && Array.isArray(favData.value)) {
        setFavorites(favData.value);
      }
    } catch (err) {
      console.error('Error loading initial passenger data:', err);
    }
  };

  // -------------------------------------------------------------------------
  // AUTOCOMPLETE SUGGESTIONS: ORIGIN & DESTINATION
  // -------------------------------------------------------------------------
  useEffect(() => {
    if (!originInput.trim() || selectedOrigin?.name === originInput) {
      setOriginSuggestions([]);
      return;
    }
    const timer = setTimeout(async () => {
      try {
        const results = await passengerTransitService.searchStops({ search: originInput, limit: 6 });
        setOriginSuggestions(results);
        setShowOriginSuggestions(true);
      } catch (err) {
        console.error('Autocomplete origin error:', err);
      }
    }, 250);
    return () => clearTimeout(timer);
  }, [originInput]);

  useEffect(() => {
    if (!destInput.trim() || selectedDest?.name === destInput) {
      setDestSuggestions([]);
      return;
    }
    const timer = setTimeout(async () => {
      try {
        const results = await passengerTransitService.searchStops({ search: destInput, limit: 6 });
        setDestSuggestions(results);
        setShowDestSuggestions(true);
      } catch (err) {
        console.error('Autocomplete dest error:', err);
      }
    }, 250);
    return () => clearTimeout(timer);
  }, [destInput]);

  // Handle Geolocation to find closest station
  const handleDetectLocation = () => {
    if (!navigator.geolocation) {
      setFeedback({ type: 'error', message: 'Geolocation is not supported by your browser.' });
      return;
    }

    setLocatingUser(true);
    navigator.geolocation.getCurrentPosition(
      async (pos) => {
        try {
          const nearest = await passengerTransitService.searchStops({
            lat: pos.coords.latitude,
            lng: pos.coords.longitude,
            limit: 1,
          });
          if (nearest && nearest.length > 0) {
            const stop = nearest[0];
            setSelectedOrigin(stop);
            setOriginInput(stop.name);
            setFeedback({
              type: 'success',
              message: `Located nearest departure station: ${stop.name} (${Math.round(stop.distanceMeters || 0)}m away)`,
            });
          }
        } catch (err) {
          console.error('GPS stop resolve error:', err);
          setFeedback({ type: 'error', message: 'Could not resolve closest transit station.' });
        } finally {
          setLocatingUser(false);
        }
      },
      (err) => {
        console.error('GPS permission error:', err);
        setLocatingUser(false);
        setFeedback({ type: 'error', message: 'Unable to access your GPS position. Please select manually.' });
      },
      { timeout: 8000, enableHighAccuracy: true }
    );
  };

  // Swap Origin and Destination
  const handleSwapStops = () => {
    const tempOrigin = selectedOrigin;
    const tempOriginText = originInput;

    setSelectedOrigin(selectedDest);
    setOriginInput(destInput);

    setSelectedDest(tempOrigin);
    setDestInput(tempOriginText);
  };

  // Execute Route Search
  const handleFindRoutes = async (e) => {
    if (e) e.preventDefault();

    const orig = selectedOrigin?.stopId || originInput.trim();
    const dest = selectedDest?.stopId || destInput.trim();

    if (!orig || !dest) {
      setFeedback({ type: 'error', message: 'Please specify both Origin and Destination stations.' });
      return;
    }

    setSearchingRoutes(true);
    try {
      const results = await passengerTransitService.findRoutes({
        originStopId: selectedOrigin?.stopId,
        originQuery: !selectedOrigin ? originInput : null,
        destinationStopId: selectedDest?.stopId,
        destinationQuery: !selectedDest ? destInput : null,
      });

      setJourneyResults(results);

      if (results.foundRoutesCount === 0) {
        setFeedback({
          type: 'info',
          message: 'No direct corridor found between these stations. Try major terminals (e.g. Fort, Pettah, Panadura).',
        });
      }
    } catch (err) {
      console.error('Journey search error:', err);
      setFeedback({ type: 'error', message: 'Failed to search routes. Please try again.' });
    } finally {
      setSearchingRoutes(false);
    }
  };

  // Toggle intermediate stops dropdown
  const toggleStopsAccordion = (routeId) => {
    setExpandedStops((prev) => ({
      ...prev,
      [routeId]: !prev[routeId],
    }));
  };

  // -------------------------------------------------------------------------
  // TAB 2: LEAFLET MAP LOGIC FOR CORRIDOR TRACKING
  // -------------------------------------------------------------------------
  useEffect(() => {
    if (activeTab !== 'map') return;
    if (!mapContainerRef.current) return;
    if (mapInstanceRef.current) return; // already initialized

    const map = L.map(mapContainerRef.current, {
      center: [6.865, 79.915],
      zoom: 12,
      zoomControl: false,
    });

    L.control.zoom({ position: 'bottomright' }).addTo(map);

    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution:
        '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
      maxZoom: 19,
    }).addTo(map);

    mapInstanceRef.current = map;

    return () => {
      map.remove();
      mapInstanceRef.current = null;
    };
  }, [activeTab]);

  // Load Corridor Map when route changes or tab switched
  useEffect(() => {
    if (activeTab !== 'map' || !selectedRouteId) return;

    fetchCorridorMap(selectedRouteId);

    // Auto-refresh timer every 8s
    let intervalId = null;
    if (autoRefreshMap) {
      intervalId = setInterval(() => {
        fetchCorridorMap(selectedRouteId, true);
      }, 8000);
    }

    return () => {
      if (intervalId) clearInterval(intervalId);
    };
  }, [activeTab, selectedRouteId, autoRefreshMap]);

  const fetchCorridorMap = async (routeId, isBackground = false) => {
    if (!isBackground) setMapLoading(true);
    try {
      const data = await passengerTransitService.getRouteLiveMap(routeId);
      setRouteCorridorMap(data);
      renderMapElements(data);
    } catch (err) {
      console.error('Corridor map load error:', err);
    } finally {
      if (!isBackground) setMapLoading(false);
    }
  };

  const renderMapElements = (data) => {
    const map = mapInstanceRef.current;
    if (!map) return;

    // Clear old station markers
    stationMarkersRef.current.forEach((m) => map.removeLayer(m));
    stationMarkersRef.current = [];

    // Clear old polyline
    if (polylineRef.current) {
      map.removeLayer(polylineRef.current);
      polylineRef.current = null;
    }

    // 1. Draw Polyline Corridor
    if (data.stops && data.stops.length > 0) {
      // Road geometry from the API; straight lines between stops if it is missing
      const latLngs = data.path?.length
        ? data.path
        : data.stops.map((s) => [Number(s.latitude), Number(s.longitude)]);
      const poly = L.polyline(latLngs, {
        color: '#10b981',
        weight: 5,
        opacity: 0.85,
        dashArray: '8, 8',
      }).addTo(map);

      polylineRef.current = poly;

      // Fit map bounds
      map.fitBounds(poly.getBounds(), { padding: [40, 40] });

      // 2. Draw Waypoint Station Pins
      data.stops.forEach((stop, idx) => {
        const isTerminal = idx === 0 || idx === data.stops.length - 1;
        const iconHtml = `
          <div class="relative flex items-center justify-center">
            <div class="w-6 h-6 rounded-full ${
              isTerminal ? 'bg-emerald-400 text-slate-950 font-black' : 'bg-slate-800 text-emerald-400 border border-emerald-500/50'
            } shadow-lg flex items-center justify-center text-[10px] font-mono">
              ${stop.sequenceOrder}
            </div>
          </div>
        `;

        const stopIcon = L.divIcon({
          html: iconHtml,
          className: 'custom-stop-marker',
          iconSize: [24, 24],
          iconAnchor: [12, 12],
        });

        const marker = L.marker([Number(stop.latitude), Number(stop.longitude)], { icon: stopIcon })
          .addTo(map)
          .bindPopup(`
            <div style="font-family: sans-serif; padding: 2px;">
              <strong style="color: #10b981;">#${stop.sequenceOrder} ${stop.name}</strong><br/>
              <span style="font-size: 11px; color: #94a3b8;">${data.routeName}</span>
            </div>
          `);

        stationMarkersRef.current.push(marker);
      });
    }

    // 3. Draw Active Buses
    if (data.activeBuses) {
      const activeIds = new Set(data.activeBuses.map((b) => b.busId));

      // Remove markers no longer active
      Object.keys(markersRef.current).forEach((busId) => {
        if (!activeIds.has(busId)) {
          map.removeLayer(markersRef.current[busId]);
          delete markersRef.current[busId];
        }
      });

      // Update or create bus markers
      data.activeBuses.forEach((bus) => {
        const crowdColor =
          bus.crowdLevel === 'Low'
            ? '#10b981'
            : bus.crowdLevel === 'Moderate'
            ? '#f59e0b'
            : '#ef4444';

        const busHtml = `
          <div style="position: relative; display: flex; flex-direction: column; align-items: center; cursor: pointer;">
            <div style="background-color: #0f172a; border: 2px solid ${crowdColor}; color: #ffffff; padding: 4px 8px; border-radius: 9999px; font-weight: 800; font-size: 11px; box-shadow: 0 4px 12px rgba(0,0,0,0.5); display: flex; items-center; gap: 4px; white-space: nowrap;">
              <span style="display: inline-block; width: 6px; height: 6px; border-radius: 9999px; background-color: ${crowdColor};"></span>
              <span>${bus.registrationNumber}</span>
            </div>
            <div style="width: 2px; height: 8px; background-color: ${crowdColor};"></div>
          </div>
        `;

        const busIcon = L.divIcon({
          html: busHtml,
          className: 'custom-bus-marker',
          iconSize: [80, 40],
          iconAnchor: [40, 40],
        });

        const lat = Number(bus.latitude);
        const lng = Number(bus.longitude);

        if (markersRef.current[bus.busId]) {
          markersRef.current[bus.busId].setLatLng([lat, lng]);
          markersRef.current[bus.busId].setIcon(busIcon);
        } else {
          const marker = L.marker([lat, lng], { icon: busIcon })
            .addTo(map)
            .bindPopup(`
              <div style="font-family: sans-serif; min-width: 160px;">
                <div style="font-weight: 800; color: #10b981; font-size: 13px;">${bus.registrationNumber}</div>
                <div style="font-size: 11px; color: #94a3b8; margin-bottom: 6px;">${bus.model || 'Standard Bus'}</div>
                <div style="font-size: 12px; margin-bottom: 2px;"><strong>Speed:</strong> ${bus.speedKmh} km/h</div>
                <div style="font-size: 12px; margin-bottom: 2px;"><strong>Crowd:</strong> <span style="color: ${crowdColor}; font-weight: bold;">${bus.crowdLevel} (${bus.currentOccupancy}/${bus.capacity})</span></div>
                <div style="font-size: 12px;"><strong>Current:</strong> ${bus.currentStopName || 'En Route'}</div>
              </div>
            `);

          marker.on('click', () => {
            handleOpenBusDetail(bus.busId);
          });

          markersRef.current[bus.busId] = marker;
        }
      });
    }
  };

  // -------------------------------------------------------------------------
  // TAB 3: STATION ARRIVALS BOARD LOGIC
  // -------------------------------------------------------------------------
  useEffect(() => {
    if (activeTab !== 'arrivals' || !selectedStationStopId) return;

    fetchStationArrivals(selectedStationStopId);

    // Auto-poll arrivals board every 10s
    const timer = setInterval(() => {
      fetchStationArrivals(selectedStationStopId, true);
    }, 10000);

    return () => clearInterval(timer);
  }, [activeTab, selectedStationStopId]);

  const fetchStationArrivals = async (stopId, isBackground = false) => {
    if (!isBackground) setArrivalsLoading(true);
    try {
      const data = await passengerTransitService.getStationArrivals(stopId);
      setStationArrivals(data);
    } catch (err) {
      console.error('Station arrivals error:', err);
    } finally {
      if (!isBackground) setArrivalsLoading(false);
    }
  };

  // -------------------------------------------------------------------------
  // DRILL-DOWN MODAL: BUS LIVE TRACKING
  // -------------------------------------------------------------------------
  const handleOpenBusDetail = async (busId) => {
    setTrackingBusId(busId);
    setBusDetailLoading(true);
    try {
      const detail = await passengerTransitService.getBusLiveTracking(busId);
      setBusLiveDetail(detail);
    } catch (err) {
      console.error('Bus detail error:', err);
      setFeedback({ type: 'error', message: 'Could not fetch live bus telemetry.' });
    } finally {
      setBusDetailLoading(false);
    }
  };

  // -------------------------------------------------------------------------
  // FAVORITES MANAGEMENT
  // -------------------------------------------------------------------------
  const handleToggleFavoriteRoute = async (routeId, routeName) => {
    if (!passenger) {
      setFeedback({ type: 'info', message: 'Please sign in to save favorite commute routes.' });
      return;
    }

    const existing = favorites.find((f) => f.type === 'Route' && f.routeId === routeId);
    if (existing) {
      try {
        await passengerTransitService.deleteFavorite(existing.id);
        setFavorites((prev) => prev.filter((f) => f.id !== existing.id));
        setFeedback({ type: 'success', message: `Removed ${routeName || 'Route'} from favorites.` });
      } catch (err) {
        setFeedback({ type: 'error', message: 'Failed to remove favorite.' });
      }
    } else {
      try {
        const created = await passengerTransitService.addFavorite({
          type: 'Route',
          routeId,
          customLabel: routeName,
        });
        setFavorites((prev) => [created, ...prev]);
        setFeedback({ type: 'success', message: `Saved ${routeName || 'Route'} to your daily favorites!` });
      } catch (err) {
        setFeedback({ type: 'error', message: 'Failed to save favorite.' });
      }
    }
  };

  const getCrowdBreadcrumb = (level) => {
    switch (level) {
      case 'Low':
        return {
          bg: 'bg-emerald-500/10 text-emerald-400 border-emerald-500/20',
          dot: 'bg-emerald-400',
          label: 'Low Crowd (Seats Free)',
        };
      case 'Moderate':
        return {
          bg: 'bg-amber-500/10 text-amber-400 border-amber-500/20',
          dot: 'bg-amber-400',
          label: 'Moderate (Few Seats)',
        };
      case 'Crowded':
        return {
          bg: 'bg-rose-500/10 text-rose-400 border-rose-500/20',
          dot: 'bg-rose-400',
          label: 'Crowded (Standing Only)',
        };
      case 'Full':
        return {
          bg: 'bg-red-600/20 text-red-400 border-red-500/30',
          dot: 'bg-red-500',
          label: 'Full (At Capacity)',
        };
      default:
        return {
          bg: 'bg-slate-500/10 text-slate-400 border-slate-500/20',
          dot: 'bg-slate-400',
          label: 'Normal',
        };
    }
  };

  // Distinct routes list for selector
  const distinctRoutes = useMemo(() => {
    const map = new Map();
    allStopsList.forEach((s) => {
      if (s.routeId && !map.has(s.routeId)) {
        map.set(s.routeId, {
          routeId: s.routeId,
          routeNumber: s.routeNumber,
          routeName: s.routeName,
        });
      }
    });
    return Array.from(map.values());
  }, [allStopsList]);

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-8 font-sans">
      {/* Toast Feedback */}
      {feedback.message && (
        <div
          className={`fixed top-5 right-5 z-50 flex items-center space-x-3 px-4 py-3 rounded-xl shadow-2xl text-xs font-semibold backdrop-blur-md border animate-in slide-in-from-top-2 ${
            feedback.type === 'error'
              ? 'bg-rose-950/90 text-rose-200 border-rose-500/40'
              : feedback.type === 'success'
              ? 'bg-emerald-950/90 text-emerald-200 border-emerald-500/40'
              : 'bg-sky-950/90 text-sky-200 border-sky-500/40'
          }`}
        >
          {feedback.type === 'error' ? (
            <AlertCircle className="w-4 h-4 text-rose-400 shrink-0" />
          ) : (
            <CheckCircle2 className="w-4 h-4 text-emerald-400 shrink-0" />
          )}
          <span>{feedback.message}</span>
          <button
            onClick={() => setFeedback({ type: null, message: null })}
            className="text-slate-400 hover:text-white"
          >
            <X className="w-3.5 h-3.5" />
          </button>
        </div>
      )}

      {/* 1. Commuter Welcome Header */}
      <div className="relative rounded-2xl overflow-hidden bg-gradient-to-r from-slate-900 via-slate-900/90 to-slate-900 border border-slate-800 p-6 sm:p-8 shadow-xl">
        <div className="absolute top-0 right-0 -mr-16 -mt-16 w-64 h-64 bg-emerald-500/10 rounded-full blur-3xl pointer-events-none" />

        <div className="flex flex-col md:flex-row md:items-center justify-between gap-6 relative z-10">
          <div>
            <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 text-xs font-semibold mb-3">
              <Sparkles className="w-3.5 h-3.5" />
              <span>SmartBus SL Real-Time Commuter Portal</span>
            </div>
            <h1 className="text-2xl sm:text-3xl font-extrabold text-white tracking-tight">
              Ayubowan, {passenger?.fullName || 'Transit Commuter'}!
            </h1>
            <p className="mt-1 text-sm text-slate-400">
              Live GPS fleet tracking, station arrival countdowns, and dynamic crowd density telemetry across Sri Lankan transit corridors.
            </p>
          </div>

          {/* Tab Navigation Pill Bar */}
          <div className="flex items-center bg-slate-950/80 p-1.5 rounded-xl border border-slate-800 self-start md:self-auto">
            <button
              onClick={() => setActiveTab('finder')}
              className={`flex items-center space-x-2 px-3.5 py-2 rounded-lg text-xs font-bold transition-all cursor-pointer ${
                activeTab === 'finder'
                  ? 'bg-emerald-500 text-slate-950 shadow-md'
                  : 'text-slate-400 hover:text-white hover:bg-slate-800/60'
              }`}
            >
              <Search className="w-3.5 h-3.5" />
              <span>Route Finder</span>
            </button>
            <button
              onClick={() => setActiveTab('map')}
              className={`flex items-center space-x-2 px-3.5 py-2 rounded-lg text-xs font-bold transition-all cursor-pointer ${
                activeTab === 'map'
                  ? 'bg-emerald-500 text-slate-950 shadow-md'
                  : 'text-slate-400 hover:text-white hover:bg-slate-800/60'
              }`}
            >
              <Compass className="w-3.5 h-3.5" />
              <span>Live Map</span>
            </button>
            <button
              onClick={() => setActiveTab('arrivals')}
              className={`flex items-center space-x-2 px-3.5 py-2 rounded-lg text-xs font-bold transition-all cursor-pointer ${
                activeTab === 'arrivals'
                  ? 'bg-emerald-500 text-slate-950 shadow-md'
                  : 'text-slate-400 hover:text-white hover:bg-slate-800/60'
              }`}
            >
              <Clock className="w-3.5 h-3.5" />
              <span>Arrivals Board</span>
            </button>
          </div>
        </div>

        {/* Real-Time Public Service Alerts Banner */}
        <ServiceAlertBanner routeId={selectedRouteId || null} />

        {/* Saved Daily Favorites Quick Strip */}
        {favorites.length > 0 && (
          <div className="mt-5 pt-4 border-t border-slate-800/80 flex items-center gap-2 overflow-x-auto pb-1 text-xs">
            <span className="text-slate-500 font-medium flex items-center space-x-1 shrink-0">
              <Star className="w-3.5 h-3.5 text-amber-400 fill-amber-400" />
              <span>Quick Commute:</span>
            </span>
            {favorites.map((fav) => (
              <button
                key={fav.id}
                onClick={() => {
                  if (fav.type === 'Route' && fav.routeNumber) {
                    setActiveTab('map');
                    setSelectedRouteId(fav.routeId);
                  } else if (fav.type === 'Stop' && fav.stopName) {
                    setSelectedOrigin({ stopId: fav.stopId, name: fav.stopName });
                    setOriginInput(fav.stopName);
                    setActiveTab('finder');
                  }
                }}
                className="shrink-0 px-2.5 py-1 rounded-lg bg-slate-800/80 hover:bg-slate-700/80 text-slate-300 border border-slate-700/80 flex items-center space-x-1.5 transition-colors cursor-pointer"
              >
                <span className="font-semibold text-emerald-400">{fav.customLabel || fav.routeName || fav.stopName}</span>
                <span className="text-[10px] text-slate-400">({fav.type})</span>
              </button>
            ))}
          </div>
        )}
      </div>

      {/* ===================================================================== */}
      {/* TAB 1: ROUTE FINDER & DYNAMIC ARRIVAL ETAS                            */}
      {/* ===================================================================== */}
      {activeTab === 'finder' && (
        <div className="space-y-6">
          {/* Origin & Destination Search Card */}
          <div className="rounded-2xl bg-slate-900/90 border border-slate-800 p-6 shadow-xl relative">
            <h2 className="text-base font-bold text-white mb-4 flex items-center space-x-2">
              <Navigation className="w-4 h-4 text-emerald-400" />
              <span>Find Transit Route & Live Bus Telemetry</span>
            </h2>

            <form onSubmit={handleFindRoutes} className="space-y-4">
              <div className="grid grid-cols-1 md:grid-cols-12 gap-3 items-center">
                {/* Origin Input */}
                <div className="md:col-span-5 relative">
                  <label className="block text-[11px] font-bold text-slate-400 uppercase tracking-wider mb-1">
                    Origin Station / Departure Point
                  </label>
                  <div className="relative">
                    <MapPin className="w-4 h-4 text-emerald-400 absolute left-3 top-1/2 -translate-y-1/2" />
                    <input
                      type="text"
                      value={originInput}
                      onChange={(e) => {
                        setOriginInput(e.target.value);
                        setSelectedOrigin(null);
                      }}
                      onFocus={() => setShowOriginSuggestions(true)}
                      placeholder="e.g. Panadura, Fort, Homagama..."
                      className="w-full pl-9 pr-10 py-2.5 bg-slate-950/80 border border-slate-800 rounded-xl text-sm text-white placeholder-slate-500 focus:outline-none focus:border-emerald-500 transition-colors"
                    />
                    <button
                      type="button"
                      onClick={handleDetectLocation}
                      disabled={locatingUser}
                      title="Use My GPS Location"
                      className="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-emerald-400 transition-colors cursor-pointer"
                    >
                      <LocateFixed className={`w-4 h-4 ${locatingUser ? 'animate-spin text-emerald-400' : ''}`} />
                    </button>
                  </div>

                  {/* Origin Suggestions Dropdown */}
                  {showOriginSuggestions && originSuggestions.length > 0 && (
                    <div className="absolute top-full left-0 right-0 mt-1 bg-slate-950 border border-slate-800 rounded-xl shadow-2xl z-30 overflow-hidden divide-y divide-slate-800/60">
                      {originSuggestions.map((s) => (
                        <div
                          key={s.stopId}
                          onClick={() => {
                            setSelectedOrigin(s);
                            setOriginInput(s.name);
                            setShowOriginSuggestions(false);
                          }}
                          className="px-3.5 py-2 hover:bg-slate-900 cursor-pointer flex items-center justify-between transition-colors"
                        >
                          <div>
                            <span className="text-xs font-semibold text-white">{s.name}</span>
                            <span className="block text-[10px] text-slate-400">{s.routeName || `Route ${s.routeNumber}`}</span>
                          </div>
                          <span className="text-[10px] font-mono text-emerald-400">Stop #{s.sequenceOrder}</span>
                        </div>
                      ))}
                    </div>
                  )}
                </div>

                {/* Swap Button */}
                <div className="md:col-span-1 flex justify-center">
                  <button
                    type="button"
                    onClick={handleSwapStops}
                    title="Swap Origin and Destination"
                    className="p-2.5 rounded-xl bg-slate-800/80 hover:bg-slate-700 text-slate-300 hover:text-white border border-slate-700 transition-colors cursor-pointer mt-5 md:mt-0"
                  >
                    <ArrowLeftRight className="w-4 h-4" />
                  </button>
                </div>

                {/* Destination Input */}
                <div className="md:col-span-5 relative">
                  <label className="block text-[11px] font-bold text-slate-400 uppercase tracking-wider mb-1">
                    Destination Station / Arrival Point
                  </label>
                  <div className="relative">
                    <MapPin className="w-4 h-4 text-rose-400 absolute left-3 top-1/2 -translate-y-1/2" />
                    <input
                      type="text"
                      value={destInput}
                      onChange={(e) => {
                        setDestInput(e.target.value);
                        setSelectedDest(null);
                      }}
                      onFocus={() => setShowDestSuggestions(true)}
                      placeholder="e.g. Colombo Fort Terminal, Pettah..."
                      className="w-full pl-9 pr-3 py-2.5 bg-slate-950/80 border border-slate-800 rounded-xl text-sm text-white placeholder-slate-500 focus:outline-none focus:border-emerald-500 transition-colors"
                    />
                  </div>

                  {/* Dest Suggestions Dropdown */}
                  {showDestSuggestions && destSuggestions.length > 0 && (
                    <div className="absolute top-full left-0 right-0 mt-1 bg-slate-950 border border-slate-800 rounded-xl shadow-2xl z-30 overflow-hidden divide-y divide-slate-800/60">
                      {destSuggestions.map((s) => (
                        <div
                          key={s.stopId}
                          onClick={() => {
                            setSelectedDest(s);
                            setDestInput(s.name);
                            setShowDestSuggestions(false);
                          }}
                          className="px-3.5 py-2 hover:bg-slate-900 cursor-pointer flex items-center justify-between transition-colors"
                        >
                          <div>
                            <span className="text-xs font-semibold text-white">{s.name}</span>
                            <span className="block text-[10px] text-slate-400">{s.routeName || `Route ${s.routeNumber}`}</span>
                          </div>
                          <span className="text-[10px] font-mono text-emerald-400">Stop #{s.sequenceOrder}</span>
                        </div>
                      ))}
                    </div>
                  )}
                </div>

                {/* Search Button */}
                <div className="md:col-span-1 flex md:items-end">
                  <button
                    type="submit"
                    disabled={searchingRoutes}
                    className="w-full py-2.5 px-4 bg-gradient-to-r from-emerald-500 to-teal-500 hover:from-emerald-400 hover:to-teal-400 text-slate-950 font-bold text-xs rounded-xl shadow-lg shadow-emerald-500/20 transition-all flex items-center justify-center space-x-1.5 cursor-pointer mt-5 md:mt-0"
                  >
                    {searchingRoutes ? (
                      <RefreshCw className="w-4 h-4 animate-spin" />
                    ) : (
                      <>
                        <Search className="w-4 h-4" />
                        <span className="hidden lg:inline">Find</span>
                      </>
                    )}
                  </button>
                </div>
              </div>
            </form>
          </div>

          {/* Journey Plan Search Results */}
          {journeyResults && (
            <div className="space-y-4">
              <div className="flex items-center justify-between px-1">
                <span className="text-xs font-bold uppercase tracking-wider text-slate-400">
                  {journeyResults.foundRoutesCount} Corridor Option(s) Available
                </span>
                <span className="text-xs text-slate-500">
                  {journeyResults.originQuery} → {journeyResults.destinationQuery}
                </span>
              </div>

              {journeyResults.foundRoutesCount === 0 ? (
                <div className="text-center py-12 rounded-2xl bg-slate-900/60 border border-slate-800 p-6">
                  <Bus className="w-10 h-10 text-slate-600 mx-auto mb-3" />
                  <h3 className="text-sm font-bold text-white mb-1">No Direct Corridor Between Stations</h3>
                  <p className="text-xs text-slate-400 max-w-md mx-auto">
                    Try searching for major transit exchange hubs like "Panadura Stand", "Colombo Fort Terminal", or "Homagama Station".
                  </p>
                </div>
              ) : (
                journeyResults.options.map((option) => {
                  const isFavorited = favorites.some((f) => f.type === 'Route' && f.routeId === option.routeId);
                  const isStopsExpanded = !!expandedStops[option.routeId];

                  return (
                    <div
                      key={option.routeId}
                      className="rounded-2xl bg-slate-900/90 border border-slate-800 p-6 shadow-xl space-y-6"
                    >
                      {/* Corridor Header */}
                      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 pb-4 border-b border-slate-800/80">
                        <div className="flex items-center space-x-3">
                          <div className={`w-12 h-12 rounded-xl flex items-center justify-center font-black text-sm font-mono ${
                            option.isTransferTrip
                              ? 'bg-indigo-500/20 border border-indigo-500/40 text-indigo-300'
                              : 'bg-emerald-500/10 border border-emerald-500/20 text-emerald-400'
                          }`}>
                            {option.routeNumber}
                          </div>
                          <div>
                            <div className="flex items-center space-x-2">
                              <h3 className="text-base font-bold text-white">{option.routeName}</h3>
                              <button
                                onClick={() => handleToggleFavoriteRoute(option.routeId, option.routeName)}
                                title={isFavorited ? 'Remove Favorite' : 'Save Route to Favorites'}
                                className="text-slate-500 hover:text-amber-400 transition-colors cursor-pointer"
                              >
                                <Star
                                  className={`w-4 h-4 ${
                                    isFavorited ? 'text-amber-400 fill-amber-400' : ''
                                  }`}
                                />
                              </button>
                            </div>
                            <span className="text-xs text-slate-400 flex items-center gap-1.5 mt-0.5">
                              {option.isTransferTrip ? (
                                <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-indigo-500/20 text-indigo-300 border border-indigo-500/30">
                                  1 Transfer at {option.transferStationName} (~{option.transferWaitMinutes}m wait)
                                </span>
                              ) : (
                                <span>Direct Transit Corridor • Route ID: {option.routeId}</span>
                              )}
                            </span>
                          </div>
                        </div>

                        {/* Metric Badges */}
                        <div className="flex flex-wrap items-center gap-2">
                          <div className="px-3 py-1.5 rounded-xl bg-slate-950/80 border border-slate-800 text-xs">
                            <span className="text-slate-500 block text-[10px] uppercase font-bold">Fare</span>
                            <span className="font-extrabold text-emerald-400 font-mono">
                              LKR {option.estimatedFareLkr.toFixed(2)}
                            </span>
                          </div>
                          <div className="px-3 py-1.5 rounded-xl bg-slate-950/80 border border-slate-800 text-xs">
                            <span className="text-slate-500 block text-[10px] uppercase font-bold">Distance</span>
                            <span className="font-bold text-white font-mono">{option.estimatedDistanceKm} km</span>
                          </div>
                          <div className="px-3 py-1.5 rounded-xl bg-slate-950/80 border border-slate-800 text-xs">
                            <span className="text-slate-500 block text-[10px] uppercase font-bold">Trip Time</span>
                            <span className="font-bold text-white font-mono">{option.estimatedDurationMin} min</span>
                          </div>
                        </div>
                      </div>

                      {/* Multi-Leg Transfer Route Plan Box */}
                      {option.isTransferTrip && option.legs && option.legs.length > 0 && (
                        <div className="p-3.5 rounded-xl bg-slate-950/70 border border-indigo-500/30 space-y-2 text-xs">
                          <div className="text-[11px] font-bold text-indigo-300 uppercase tracking-wider flex items-center gap-1.5">
                            <Compass className="w-3.5 h-3.5 text-indigo-400" />
                            <span>Multi-Leg Transfer Route Plan</span>
                          </div>
                          <div className="grid grid-cols-1 sm:grid-cols-2 gap-2 text-[11px]">
                            {option.legs.map((leg) => (
                              <div key={leg.legNumber} className="p-2.5 rounded-lg bg-slate-900 border border-slate-800 space-y-1">
                                <div className="flex justify-between font-bold text-white">
                                  <span>Leg {leg.legNumber}: Route {leg.routeNumber}</span>
                                  <span className="text-emerald-400 font-mono">LKR {Number(leg.fareLkr).toFixed(2)}</span>
                                </div>
                                <div className="text-slate-400 text-[10px]">
                                  {leg.boardingStop?.name} ➔ {leg.alightingStop?.name} ({leg.distanceKm} km • ~{leg.durationMin}m)
                                </div>
                              </div>
                            ))}
                          </div>
                        </div>
                      )}

                      {/* Intermediate Stops Accordion Toggle */}
                      <div>
                        <button
                          onClick={() => toggleStopsAccordion(option.routeId)}
                          className="flex items-center justify-between w-full py-2 px-3 rounded-xl bg-slate-950/60 hover:bg-slate-950 border border-slate-800/80 text-xs text-slate-300 font-semibold transition-colors cursor-pointer"
                        >
                          <div className="flex items-center space-x-2">
                            <MapPin className="w-3.5 h-3.5 text-emerald-400" />
                            <span>
                              {option.stopsCount} Stops: {option.originStop.name} → {option.destinationStop.name}
                            </span>
                          </div>
                          {isStopsExpanded ? (
                            <ChevronUp className="w-4 h-4 text-slate-400" />
                          ) : (
                            <ChevronDown className="w-4 h-4 text-slate-400" />
                          )}
                        </button>

                        {isStopsExpanded && (
                          <div className="mt-3 p-3.5 rounded-xl bg-slate-950/90 border border-slate-800/80 space-y-2">
                            <div className="text-[10px] font-bold uppercase tracking-wider text-slate-500 mb-1">
                              Intermediate Station Sequence:
                            </div>
                            <div className="flex flex-wrap items-center gap-1.5 text-xs">
                              {option.intermediateStops.map((st, idx) => (
                                <React.Fragment key={st.stopId}>
                                  <span
                                    className={`px-2 py-0.5 rounded-md font-medium ${
                                      idx === 0
                                        ? 'bg-emerald-500/20 text-emerald-300 border border-emerald-500/30'
                                        : idx === option.intermediateStops.length - 1
                                        ? 'bg-rose-500/20 text-rose-300 border border-rose-500/30'
                                        : 'bg-slate-900 text-slate-300 border border-slate-800'
                                    }`}
                                  >
                                    #{st.sequenceOrder} {st.name}
                                  </span>
                                  {idx < option.intermediateStops.length - 1 && (
                                    <ArrowRight className="w-3 h-3 text-slate-600 shrink-0" />
                                  )}
                                </React.Fragment>
                              ))}
                            </div>
                          </div>
                        )}
                      </div>

                      {/* Approaching Active Buses */}
                      <div>
                        <div className="flex items-center justify-between mb-3">
                          <h4 className="text-xs font-bold uppercase tracking-wider text-slate-300 flex items-center space-x-1.5">
                            <Radio className="w-3.5 h-3.5 text-emerald-400 animate-pulse" />
                            <span>Live Buses Approaching {option.originStop.name}</span>
                          </h4>
                          <span className="text-[10px] text-slate-500">
                            {option.activeBuses.length > 0
                              ? `${option.activeBuses.length} Active On Corridor`
                              : 'No live bus en route'}
                          </span>
                        </div>

                        {option.activeBuses.length === 0 ? (
                          <div className="p-4 rounded-xl bg-slate-950/50 border border-slate-800/80 text-center">
                            <span className="text-xs text-slate-400">
                              No bus currently in transit before this station. Check upcoming scheduled timetable below.
                            </span>
                          </div>
                        ) : (
                          <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                            {option.activeBuses.map((bus) => {
                              const crowd = getCrowdBreadcrumb(bus.crowdLevel);

                              return (
                                <div
                                  key={bus.busId}
                                  className="p-4 rounded-xl bg-slate-950/80 border border-slate-800/90 flex flex-col justify-between space-y-3"
                                >
                                  <div className="flex items-start justify-between">
                                    <div>
                                      <div className="flex items-center space-x-2">
                                        <span className="font-extrabold text-white font-mono text-sm">
                                          {bus.registrationNumber}
                                        </span>
                                        <span className="text-[10px] px-1.5 py-0.5 rounded bg-slate-800 text-slate-300 border border-slate-700">
                                          {bus.model || 'Standard'}
                                        </span>
                                      </div>
                                      <span className="text-[11px] text-slate-400 mt-0.5 block">
                                        Current: <strong className="text-slate-300">{bus.currentStopName}</strong>
                                      </span>
                                    </div>

                                    {/* Dynamic ETA Countdown */}
                                    <div className="text-right">
                                      {bus.etaStatus === 'AtStation' ? (
                                        <span className="inline-flex items-center px-2 py-1 rounded-lg bg-emerald-500/20 text-emerald-300 border border-emerald-500/40 text-xs font-black animate-pulse">
                                          At Station!
                                        </span>
                                      ) : bus.etaStatus === 'ArrivingSoon' ? (
                                        <span className="inline-flex items-center px-2 py-1 rounded-lg bg-amber-500/20 text-amber-300 border border-amber-500/40 text-xs font-black animate-pulse">
                                          {bus.etaToOriginMin} min away
                                        </span>
                                      ) : bus.etaStatus === 'Departed' ? (
                                        <span className="text-xs text-slate-500 font-medium">Departed Station</span>
                                      ) : (
                                        <div className="text-sm font-black text-emerald-400 font-mono">
                                          {bus.etaToOriginMin} min
                                          <span className="block text-[9px] text-slate-500 font-normal">
                                            {bus.remainingStopsToOrigin} stop(s) away
                                          </span>
                                          <EtaSourceTag source={bus.etaSource} />
                                        </div>
                                      )}
                                    </div>
                                  </div>

                                  {/* Crowd Level Bar */}
                                  <div className="space-y-1.5 pt-2 border-t border-slate-900">
                                    <div className="flex items-center justify-between text-[11px]">
                                      <span className="text-slate-400 flex items-center space-x-1">
                                        <Users className="w-3 h-3 text-slate-500" />
                                        <span>Crowd Density:</span>
                                      </span>
                                      <span
                                        className={`inline-flex items-center space-x-1 px-2 py-0.5 rounded-full text-[10px] font-bold border ${crowd.bg}`}
                                      >
                                        <span className={`w-1.5 h-1.5 rounded-full ${crowd.dot}`} />
                                        <span>{crowd.label}</span>
                                      </span>
                                    </div>

                                    {/* Capacity Progress Bar */}
                                    <div className="w-full bg-slate-800 rounded-full h-1.5 overflow-hidden">
                                      <div
                                        className={`h-1.5 rounded-full ${
                                          bus.crowdLevel === 'Low'
                                            ? 'bg-emerald-400'
                                            : bus.crowdLevel === 'Moderate'
                                            ? 'bg-amber-400'
                                            : 'bg-rose-500'
                                        }`}
                                        style={{
                                          width: `${Math.min(100, Math.round((bus.currentOccupancy / bus.capacity) * 100))}%`,
                                        }}
                                      />
                                    </div>
                                  </div>

                                  {/* Action: Track Bus on Live Map */}
                                  <button
                                    onClick={() => handleOpenBusDetail(bus.busId)}
                                    className="w-full py-2 px-3 rounded-lg bg-slate-900 hover:bg-slate-800 border border-slate-700/80 text-xs font-semibold text-slate-200 hover:text-white transition-colors flex items-center justify-center space-x-1.5 cursor-pointer"
                                  >
                                    <Eye className="w-3.5 h-3.5 text-emerald-400" />
                                    <span>Track Live Progression</span>
                                  </button>
                                </div>
                              );
                            })}
                          </div>
                        )}
                      </div>

                      {/* Next Scheduled Timetable Runs */}
                      {option.nextScheduledRuns.length > 0 && (
                        <div className="pt-2">
                          <span className="text-[11px] font-bold uppercase tracking-wider text-slate-400 block mb-2">
                            Upcoming Scheduled Departures:
                          </span>
                          <div className="flex flex-wrap gap-2 text-xs">
                            {option.nextScheduledRuns.map((run) => (
                              <div
                                key={run.scheduleId}
                                className="px-3 py-1.5 rounded-lg bg-slate-950/70 border border-slate-800 text-slate-300 font-mono flex items-center space-x-2"
                              >
                                <Clock className="w-3 h-3 text-slate-500" />
                                <span>{run.departureTime?.slice(0, 5) || '14:00'}</span>
                                <span className="text-[10px] text-emerald-400">({run.tripType})</span>
                              </div>
                            ))}
                          </div>
                        </div>
                      )}
                    </div>
                  );
                })
              )}
            </div>
          )}
        </div>
      )}

      {/* ===================================================================== */}
      {/* TAB 2: LIVE FLEET CORRIDOR MAP                                        */}
      {/* ===================================================================== */}
      {activeTab === 'map' && (
        <div className="space-y-4">
          {/* Corridor Selection & Map Controls */}
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 p-4 rounded-2xl bg-slate-900/90 border border-slate-800">
            <div className="flex items-center space-x-3">
              <Compass className="w-5 h-5 text-emerald-400 shrink-0" />
              <div>
                <h2 className="text-sm font-bold text-white">Live Route Corridor Map</h2>
                <span className="text-xs text-slate-400">
                  Select a transit corridor to stream live vehicle GPS positions and station waypoints.
                </span>
              </div>
            </div>

            <div className="flex flex-wrap items-center gap-3">
              <select
                value={selectedRouteId}
                onChange={(e) => setSelectedRouteId(e.target.value)}
                className="w-full sm:w-auto px-3 py-2 bg-slate-950 border border-slate-700 rounded-xl text-xs text-white focus:outline-none focus:border-emerald-500"
              >
                {distinctRoutes.map((r) => (
                  <option key={r.routeId} value={r.routeId}>
                    Route {r.routeNumber} ({r.routeName})
                  </option>
                ))}
              </select>

              <button
                onClick={() => setAutoRefreshMap(!autoRefreshMap)}
                className={`px-3 py-2 rounded-xl text-xs font-bold border transition-colors shrink-0 flex items-center space-x-1.5 cursor-pointer ${
                  autoRefreshMap
                    ? 'bg-emerald-500/20 text-emerald-300 border-emerald-500/40'
                    : 'bg-slate-800 text-slate-400 border-slate-700'
                }`}
              >
                <Radio className={`w-3.5 h-3.5 ${autoRefreshMap ? 'animate-pulse text-emerald-400' : ''}`} />
                <span>{autoRefreshMap ? 'Live Stream: ON' : 'Paused'}</span>
              </button>
            </div>
          </div>

          {/* Map Container */}
          <div className="relative rounded-2xl overflow-hidden border border-slate-800 shadow-2xl h-[580px] bg-slate-950">
            {mapLoading && (
              <div className="absolute inset-0 bg-slate-950/70 backdrop-blur-sm z-30 flex items-center justify-center space-x-2 text-emerald-400 text-xs font-semibold">
                <RefreshCw className="w-5 h-5 animate-spin" />
                <span>Loading corridor waypoints & live fleet...</span>
              </div>
            )}
            <div ref={mapContainerRef} className="w-full h-full" />
          </div>

          {/* Active Buses Info Bar */}
          {routeCorridorMap && (
            <div className="p-4 rounded-xl bg-slate-900/80 border border-slate-800 flex items-center justify-between text-xs text-slate-400">
              <span>
                Corridor: <strong className="text-white">{routeCorridorMap.routeName}</strong> (
                {routeCorridorMap.totalDistanceKm} km • ~{routeCorridorMap.estimatedDurationMin} min)
              </span>
              <span className="font-mono text-emerald-400 font-bold">
                {routeCorridorMap.activeBuses?.length || 0} Vehicle(s) Live Streaming
              </span>
            </div>
          )}
        </div>
      )}

      {/* ===================================================================== */}
      {/* TAB 3: STATION ARRIVALS BOARD                                         */}
      {/* ===================================================================== */}
      {activeTab === 'arrivals' && (
        <div className="space-y-6">
          {/* Station Selector Bar */}
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 p-5 rounded-2xl bg-slate-900/90 border border-slate-800">
            <div>
              <h2 className="text-base font-bold text-white flex items-center space-x-2">
                <Clock className="w-4 h-4 text-emerald-400" />
                <span>Live Station Arrival Board</span>
              </h2>
              <span className="text-xs text-slate-400">
                Real-time departure and arrival countdowns for commuters waiting at station platforms.
              </span>
            </div>

            <div className="flex items-center space-x-2">
              <MapPin className="w-4 h-4 text-slate-500" />
              <select
                value={selectedStationStopId}
                onChange={(e) => setSelectedStationStopId(e.target.value)}
                className="px-3 py-2 bg-slate-950 border border-slate-700 rounded-xl text-xs text-white focus:outline-none focus:border-emerald-500"
              >
                {allStopsList.map((st) => (
                  <option key={st.stopId} value={st.stopId}>
                    {st.name} ({st.routeName || `Route ${st.routeNumber}`})
                  </option>
                ))}
              </select>
            </div>
          </div>

          {/* Digital Arrival Display Screen */}
          <div className="rounded-2xl bg-slate-950 border border-slate-800 overflow-hidden shadow-2xl">
            <div className="px-6 py-4 bg-gradient-to-r from-slate-900 via-slate-900 to-slate-950 border-b border-slate-800 flex items-center justify-between">
              <div>
                <span className="text-[10px] font-bold text-emerald-400 uppercase tracking-widest font-mono">
                  STATION COMMUTER DISPLAY
                </span>
                <h3 className="text-lg font-black text-white">
                  {stationArrivals?.stationName || 'Selected Station'}
                </h3>
              </div>
              <div className="flex items-center space-x-3 text-xs">
                {arrivalsLoading && <RefreshCw className="w-3.5 h-3.5 animate-spin text-emerald-400" />}
                <span className="text-slate-400">
                  {stationArrivals?.arrivals?.length || 0} Upcoming Buses
                </span>
              </div>
            </div>

            {/* Arrivals Table */}
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="border-b border-slate-800/80 bg-slate-900/50 text-slate-400 uppercase text-[10px] tracking-wider font-bold">
                    <th className="py-3 px-6">Route</th>
                    <th className="py-3 px-6">Destination</th>
                    <th className="py-3 px-6">Bus / Model</th>
                    <th className="py-3 px-6">Crowd Status</th>
                    <th className="py-3 px-6 text-right">Arrival ETA</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-800/60 font-medium">
                  {!stationArrivals || stationArrivals.arrivals.length === 0 ? (
                    <tr>
                      <td colSpan={5} className="py-12 text-center text-slate-500">
                        No upcoming buses currently reported for this station.
                      </td>
                    </tr>
                  ) : (
                    stationArrivals.arrivals.map((arr) => {
                      const crowd = getCrowdBreadcrumb(arr.crowdLevel);
                      return (
                        <tr key={arr.scheduleId} className="hover:bg-slate-900/40 transition-colors">
                          <td className="py-4 px-6">
                            <span className="inline-flex items-center px-2.5 py-1 rounded-lg bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 font-black font-mono">
                              {arr.routeNumber}
                            </span>
                          </td>
                          <td className="py-4 px-6 text-white font-bold">{arr.destination}</td>
                          <td className="py-4 px-6 text-slate-300">
                            <div className="font-mono font-semibold">{arr.registrationNumber || 'Fleet Unit'}</div>
                            <div className="text-[10px] text-slate-500">{arr.busModel || 'Standard'}</div>
                          </td>
                          <td className="py-4 px-6">
                            <span
                              className={`inline-flex items-center space-x-1 px-2 py-0.5 rounded-full text-[10px] font-bold border ${crowd.bg}`}
                            >
                              <span className={`w-1.5 h-1.5 rounded-full ${crowd.dot}`} />
                              <span>{crowd.label}</span>
                            </span>
                          </td>
                          <td className="py-4 px-6 text-right">
                            {arr.isLiveTracked ? (
                              <div className="flex items-center justify-end space-x-1.5">
                                <span className="w-2 h-2 rounded-full bg-emerald-400 animate-ping" />
                                <span className="text-sm font-black text-emerald-400 font-mono">
                                  {arr.etaDisplay}
                                </span>
                                <EtaSourceTag source={arr.etaSource} className="hidden sm:inline-flex" />
                              </div>
                            ) : (
                              <span className="text-slate-400 font-mono">{arr.etaDisplay}</span>
                            )}
                          </td>
                        </tr>
                      );
                    })
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* MODAL: LIVE BUS TRACKING DRILL-DOWN                                   */}
      {/* ===================================================================== */}
      {trackingBusId && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl max-w-2xl w-full p-6 shadow-2xl space-y-6 max-h-[90vh] overflow-y-auto">
            <div className="flex items-center justify-between pb-4 border-b border-slate-800">
              <div className="flex items-center space-x-3">
                <div className="w-10 h-10 rounded-xl bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 flex items-center justify-center">
                  <Bus className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="text-base font-bold text-white">
                    {busLiveDetail?.registrationNumber || trackingBusId}
                  </h3>
                  <span className="text-xs text-slate-400">
                    {busLiveDetail?.routeName} • Driver: {busLiveDetail?.driverName || 'Assigned Driver'}
                  </span>
                </div>
              </div>
              <button
                onClick={() => setTrackingBusId(null)}
                className="p-1 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {busDetailLoading ? (
              <div className="py-12 text-center text-slate-400 space-y-2">
                <RefreshCw className="w-6 h-6 animate-spin text-emerald-400 mx-auto" />
                <span className="text-xs">Fetching real-time telemetry...</span>
              </div>
            ) : busLiveDetail ? (
              <div className="space-y-6">
                {/* Telemetry Row */}
                <div className="grid grid-cols-3 gap-3 text-center">
                  <div className="p-3 rounded-xl bg-slate-950/80 border border-slate-800">
                    <span className="text-[10px] text-slate-500 font-bold uppercase block">Speed</span>
                    <span className="text-lg font-black text-white font-mono">
                      {busLiveDetail.speedKmh} km/h
                    </span>
                  </div>
                  <div className="p-3 rounded-xl bg-slate-950/80 border border-slate-800">
                    <span className="text-[10px] text-slate-500 font-bold uppercase block">Crowd Level</span>
                    <span className="text-sm font-extrabold text-emerald-400 block mt-1">
                      {busLiveDetail.crowdLevel}
                    </span>
                  </div>
                  <div className="p-3 rounded-xl bg-slate-950/80 border border-slate-800">
                    <span className="text-[10px] text-slate-500 font-bold uppercase block">Occupancy</span>
                    <span className="text-lg font-black text-white font-mono">
                      {busLiveDetail.currentOccupancy} / {busLiveDetail.capacity}
                    </span>
                  </div>
                </div>

                {/* Stop Progression Timeline */}
                <div>
                  <h4 className="text-xs font-bold uppercase tracking-wider text-slate-400 mb-3">
                    Station Waypoint Progression & ETAs:
                  </h4>
                  <div className="space-y-2">
                    {busLiveDetail.stopProgression.map((st) => (
                      <div
                        key={st.stopId}
                        className={`p-3 rounded-xl flex items-center justify-between text-xs ${
                          st.status === 'Current'
                            ? 'bg-emerald-500/10 border border-emerald-500/40 text-emerald-300'
                            : st.status === 'Passed'
                            ? 'bg-slate-950/40 text-slate-500 line-through'
                            : 'bg-slate-950/80 border border-slate-800/80 text-slate-300'
                        }`}
                      >
                        <div className="flex items-center space-x-2.5">
                          <span className="w-5 h-5 rounded-full bg-slate-900 border border-slate-700 flex items-center justify-center font-mono text-[10px]">
                            {st.sequenceOrder}
                          </span>
                          <span className="font-semibold">{st.name}</span>
                        </div>
                        <div>
                          {st.status === 'Current' ? (
                            <span className="font-black text-emerald-400 animate-pulse">At Station</span>
                          ) : st.status === 'Passed' ? (
                            <span className="text-[10px]">Passed</span>
                          ) : (
                            <span className="font-mono font-bold text-white">
                              {st.estimatedEtaMinutes} min
                              <EtaSourceTag source={st.etaSource} className="block" />
                            </span>
                          )}
                        </div>
                      </div>
                    ))}
                  </div>
                </div>
              </div>
            ) : null}
          </div>
        </div>
      )}
    </div>
  );
}
