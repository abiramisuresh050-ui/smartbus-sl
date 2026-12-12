import React, { useState, useEffect, useMemo } from 'react';
import routeService from '../../services/routeService';
import StopPickerMap from '../../components/StopPickerMap';
import {
  Route as RouteIcon,
  MapPin,
  Plus,
  Search,
  RefreshCw,
  Edit2,
  Trash2,
  CheckCircle2,
  XCircle,
  AlertCircle,
  X,
  Check,
  Clock,
  Bus,
  ArrowRight,
  ArrowUpDown,
  ChevronUp,
  ChevronDown,
  Navigation,
  Layers,
  Compass,
} from 'lucide-react';

export default function AdminRoutesPage() {
  const [routes, setRoutes] = useState([]);
  const [loading, setLoading] = useState(true);
  const [actionLoading, setActionLoading] = useState(false);
  const [searchQuery, setSearchQuery] = useState('');
  const [sortBy, setSortBy] = useState('number');
  const [feedback, setFeedback] = useState({ type: null, message: null });

  // Route Add/Edit Modal
  const [isRouteModalOpen, setIsRouteModalOpen] = useState(false);
  const [modalMode, setModalMode] = useState('create'); // 'create' | 'edit'
  const [selectedRouteId, setSelectedRouteId] = useState(null);

  const initialRouteFormData = {
    routeId: '',
    routeNumber: '',
    origin: '',
    destination: '',
    totalDistanceKm: '',
    estimatedDurationMin: '',
  };
  const [routeFormData, setRouteFormData] = useState(initialRouteFormData);
  const [routeFormErrors, setRouteFormErrors] = useState({});

  // Route Delete Modal
  const [isDeleteModalOpen, setIsDeleteModalOpen] = useState(false);
  const [routeToDelete, setRouteToDelete] = useState(null);

  // Stop Management Drawer / Modal
  const [isStopsModalOpen, setIsStopsModalOpen] = useState(false);
  const [activeRoute, setActiveRoute] = useState(null);
  const [stopLoading, setStopLoading] = useState(false);
  const [editingStopId, setEditingStopId] = useState(null);

  const initialStopFormData = {
    name: '',
    latitude: '',
    longitude: '',
    sequenceOrder: '',
  };
  const [stopFormData, setStopFormData] = useState(initialStopFormData);
  const [stopFormErrors, setStopFormErrors] = useState({});

  // Auto-dismiss feedback
  useEffect(() => {
    if (feedback.message) {
      const timer = setTimeout(() => {
        setFeedback({ type: null, message: null });
      }, 4000);
      return () => clearTimeout(timer);
    }
  }, [feedback]);

  // Fetch routes
  const fetchRoutes = async () => {
    setLoading(true);
    try {
      const data = await routeService.getRoutes();
      setRoutes(data);
      // If stops modal is open for a route, refresh activeRoute
      if (activeRoute) {
        const refreshed = data.find((r) => r.routeId === activeRoute.routeId);
        if (refreshed) setActiveRoute(refreshed);
      }
    } catch (err) {
      console.error('Failed to load routes:', err);
      setFeedback({
        type: 'error',
        message: 'Could not load transit routes. Please check your connection.',
      });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchRoutes();
  }, []);

  // Filtered & sorted routes
  const filteredRoutes = useMemo(() => {
    let list = routes.filter((r) => {
      if (!searchQuery.trim()) return true;
      const q = searchQuery.toLowerCase().trim();
      const matchesNumber = r.routeNumber?.toLowerCase().includes(q);
      const matchesOrigin = r.origin?.toLowerCase().includes(q);
      const matchesDest = r.destination?.toLowerCase().includes(q);
      const matchesId = r.routeId?.toLowerCase().includes(q);
      const matchesStops = r.stops?.some((s) => s.name?.toLowerCase().includes(q));

      return matchesNumber || matchesOrigin || matchesDest || matchesId || matchesStops;
    });

    list = [...list].sort((a, b) => {
      switch (sortBy) {
        case 'distance-asc':
          return a.totalDistanceKm - b.totalDistanceKm;
        case 'distance-desc':
          return b.totalDistanceKm - a.totalDistanceKm;
        case 'duration-asc':
          return a.estimatedDurationMin - b.estimatedDurationMin;
        case 'duration-desc':
          return b.estimatedDurationMin - a.estimatedDurationMin;
        case 'stops':
          return b.stopsCount - a.stopsCount;
        case 'buses':
          return b.activeBusesCount - a.activeBusesCount;
        case 'number':
        default:
          return a.routeNumber.localeCompare(b.routeNumber, undefined, { numeric: true });
      }
    });

    return list;
  }, [routes, searchQuery, sortBy]);

  // KPI Calculations
  const totalRoutesCount = routes.length;
  const totalStopsCount = useMemo(() => routes.reduce((sum, r) => sum + (r.stopsCount || 0), 0), [routes]);
  const totalActiveBuses = useMemo(() => routes.reduce((sum, r) => sum + (r.activeBusesCount || 0), 0), [routes]);
  const totalCorridorKm = useMemo(
    () => routes.reduce((sum, r) => sum + (parseFloat(r.totalDistanceKm) || 0), 0).toFixed(1),
    [routes]
  );

  // =========================================================================
  // ROUTE MODAL HANDLERS
  // =========================================================================
  const openCreateRouteModal = () => {
    setModalMode('create');
    setSelectedRouteId(null);
    setRouteFormData(initialRouteFormData);
    setRouteFormErrors({});
    setIsRouteModalOpen(true);
  };

  const openEditRouteModal = (route) => {
    setModalMode('edit');
    setSelectedRouteId(route.RouteId || route.routeId);
    setRouteFormData({
      routeId: route.RouteId || route.routeId,
      routeNumber: route.RouteNumber || route.routeNumber,
      origin: route.Origin || route.origin,
      destination: route.Destination || route.destination,
      totalDistanceKm: route.TotalDistanceKm || route.totalDistanceKm,
      estimatedDurationMin: route.EstimatedDurationMin || route.estimatedDurationMin,
    });
    setRouteFormErrors({});
    setIsRouteModalOpen(true);
  };

  const validateRouteForm = () => {
    const errors = {};
    if (!routeFormData.routeNumber?.trim()) {
      errors.routeNumber = 'Route number is required (e.g. 100, 138).';
    }
    if (!routeFormData.origin?.trim()) {
      errors.origin = 'Origin terminus is required.';
    }
    if (!routeFormData.destination?.trim()) {
      errors.destination = 'Destination terminus is required.';
    }
    const dist = parseFloat(routeFormData.totalDistanceKm);
    if (isNaN(dist) || dist <= 0) {
      errors.totalDistanceKm = 'Distance must be a valid number greater than 0 km.';
    }
    const dur = parseInt(routeFormData.estimatedDurationMin, 10);
    if (isNaN(dur) || dur <= 0) {
      errors.estimatedDurationMin = 'Estimated duration must be greater than 0 minutes.';
    }
    setRouteFormErrors(errors);
    return Object.keys(errors).length === 0;
  };

  const handleRouteSubmit = async (e) => {
    e.preventDefault();
    if (!validateRouteForm()) return;

    setActionLoading(true);
    try {
      const payload = {
        routeId: routeFormData.routeId?.trim() || undefined,
        routeNumber: routeFormData.routeNumber.trim(),
        origin: routeFormData.origin.trim(),
        destination: routeFormData.destination.trim(),
        totalDistanceKm: parseFloat(routeFormData.totalDistanceKm),
        estimatedDurationMin: parseInt(routeFormData.estimatedDurationMin, 10),
      };

      if (modalMode === 'create') {
        const created = await routeService.createRoute(payload);
        setFeedback({
          type: 'success',
          message: `Route ${created.routeNumber} (${created.origin} ↔ ${created.destination}) created successfully!`,
        });
      } else {
        const updated = await routeService.updateRoute(selectedRouteId, payload);
        setFeedback({
          type: 'success',
          message: `Route ${updated.routeNumber} was updated successfully!`,
        });
      }

      setIsRouteModalOpen(false);
      await fetchRoutes();
    } catch (err) {
      console.error('Route save error:', err);
      const serverMsg = err.response?.data?.message || 'Failed to save route. Please verify values.';
      setFeedback({ type: 'error', message: serverMsg });
    } finally {
      setActionLoading(false);
    }
  };

  // =========================================================================
  // ROUTE DELETE HANDLERS
  // =========================================================================
  const openDeleteModal = (route) => {
    setRouteToDelete(route);
    setIsDeleteModalOpen(true);
  };

  const confirmDeleteRoute = async () => {
    if (!routeToDelete) return;
    setActionLoading(true);
    try {
      await routeService.deleteRoute(routeToDelete.routeId);
      setFeedback({
        type: 'success',
        message: `Route ${routeToDelete.routeNumber} and its waypoint stops were deleted successfully.`,
      });
      setIsDeleteModalOpen(false);
      setRouteToDelete(null);
      await fetchRoutes();
    } catch (err) {
      console.error('Failed to delete route:', err);
      const serverMsg = err.response?.data?.message || 'Could not delete route.';
      setFeedback({ type: 'error', message: serverMsg });
    } finally {
      setActionLoading(false);
    }
  };

  // =========================================================================
  // STOP MANAGEMENT HANDLERS
  // =========================================================================
  const openStopsModal = (route) => {
    setActiveRoute(route);
    setEditingStopId(null);
    setStopFormData({
      name: '',
      latitude: '',
      longitude: '',
      sequenceOrder: (route.stops?.length || 0) + 1,
    });
    setStopFormErrors({});
    setIsStopsModalOpen(true);
  };

  const handleEditStopClick = (stop) => {
    setEditingStopId(stop.stopId);
    setStopFormData({
      name: stop.name,
      latitude: stop.latitude,
      longitude: stop.longitude,
      sequenceOrder: stop.sequenceOrder,
    });
    setStopFormErrors({});
  };

  const handleCancelEditStop = () => {
    setEditingStopId(null);
    setStopFormData({
      name: '',
      latitude: '',
      longitude: '',
      sequenceOrder: (activeRoute?.stops?.length || 0) + 1,
    });
    setStopFormErrors({});
  };

  const validateStopForm = () => {
    const errors = {};
    if (!stopFormData.name?.trim()) {
      errors.name = 'Stop name is required.';
    }
    const lat = parseFloat(stopFormData.latitude);
    if (isNaN(lat) || lat < -90 || lat > 90) {
      errors.latitude = 'Latitude must be between -90 and 90.';
    }
    const lng = parseFloat(stopFormData.longitude);
    if (isNaN(lng) || lng < -180 || lng > 180) {
      errors.longitude = 'Longitude must be between -180 and 180.';
    }
    setStopFormErrors(errors);
    return Object.keys(errors).length === 0;
  };

  const handleStopSubmit = async (e) => {
    e.preventDefault();
    if (!validateStopForm() || !activeRoute) return;

    setStopLoading(true);
    try {
      const payload = {
        name: stopFormData.name.trim(),
        latitude: parseFloat(stopFormData.latitude),
        longitude: parseFloat(stopFormData.longitude),
        sequenceOrder: parseInt(stopFormData.sequenceOrder, 10) || 1,
      };

      if (editingStopId) {
        await routeService.updateStop(activeRoute.routeId, editingStopId, payload);
        setFeedback({ type: 'success', message: `Stop "${payload.name}" updated successfully.` });
        setEditingStopId(null);
      } else {
        await routeService.addStop(activeRoute.routeId, payload);
        setFeedback({ type: 'success', message: `Waypoint stop "${payload.name}" added successfully.` });
      }

      // Reset form
      setStopFormData({
        name: '',
        latitude: '',
        longitude: '',
        sequenceOrder: (activeRoute.stops?.length || 0) + 2,
      });

      // Refresh data
      await fetchRoutes();
    } catch (err) {
      console.error('Stop operation error:', err);
      const serverMsg = err.response?.data?.message || 'Failed to save waypoint stop.';
      setFeedback({ type: 'error', message: serverMsg });
    } finally {
      setStopLoading(false);
    }
  };

  const handleDeleteStop = async (stopId, stopName) => {
    if (!activeRoute) return;
    setStopLoading(true);
    try {
      await routeService.deleteStop(activeRoute.routeId, stopId);
      setFeedback({ type: 'success', message: `Stop "${stopName}" removed from route.` });
      await fetchRoutes();
    } catch (err) {
      console.error('Failed to remove stop:', err);
      const serverMsg = err.response?.data?.message || 'Could not delete stop.';
      setFeedback({ type: 'error', message: serverMsg });
    } finally {
      setStopLoading(false);
    }
  };

  const handleMoveStop = async (index, direction) => {
    if (!activeRoute || !activeRoute.stops) return;
    const currentStops = [...activeRoute.stops];
    const targetIndex = direction === 'up' ? index - 1 : index + 1;

    if (targetIndex < 0 || targetIndex >= currentStops.length) return;

    // Swap
    const temp = currentStops[index];
    currentStops[index] = currentStops[targetIndex];
    currentStops[targetIndex] = temp;

    const stopIds = currentStops.map((s) => s.stopId);
    setStopLoading(true);
    try {
      const updatedStops = await routeService.reorderStops(activeRoute.routeId, stopIds);
      setActiveRoute((prev) => ({ ...prev, stops: updatedStops }));
      setFeedback({ type: 'success', message: 'Waypoint sequence updated successfully.' });
      await fetchRoutes();
    } catch (err) {
      console.error('Failed to reorder stops:', err);
      setFeedback({ type: 'error', message: 'Failed to update stop sequence.' });
    } finally {
      setStopLoading(false);
    }
  };

  // =========================================================================
  // RENDER
  // =========================================================================
  return (
    <div className="space-y-6 pb-12 font-sans">
      {/* Toast Feedback Notification */}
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

      {/* Top Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <div className="flex items-center space-x-3">
            <div className="w-10 h-10 rounded-xl bg-gradient-to-tr from-sky-500 to-indigo-500 flex items-center justify-center shadow-lg shadow-sky-500/20">
              <RouteIcon className="w-5 h-5 text-slate-950 font-bold" />
            </div>
            <div>
              <h1 className="text-2xl font-bold text-white tracking-tight">Transit Corridors & Routes</h1>
              <p className="text-xs text-slate-400">
                Configure bus line corridors, station waypoints, GPS paths, and fleet allocations
              </p>
            </div>
          </div>
        </div>

        <div className="flex items-center space-x-2">
          <button
            onClick={fetchRoutes}
            disabled={loading}
            className="p-2.5 rounded-xl bg-slate-900 border border-slate-800 text-slate-300 hover:text-white hover:bg-slate-800 transition disabled:opacity-50"
            title="Refresh routes list"
          >
            <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin text-sky-400' : ''}`} />
          </button>
          <button
            onClick={openCreateRouteModal}
            className="flex items-center space-x-2 px-4 py-2.5 rounded-xl bg-gradient-to-r from-sky-500 to-indigo-600 hover:from-sky-400 hover:to-indigo-500 text-white font-semibold text-sm shadow-lg shadow-sky-500/20 hover:shadow-sky-500/30 transition active:scale-[0.98]"
          >
            <Plus className="w-4 h-4" />
            <span>Create Route</span>
          </button>
        </div>
      </div>

      {/* KPI Stats Cards */}
      <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
        <div className="bg-slate-900/60 border border-slate-800/80 rounded-2xl p-4 flex items-center space-x-3.5 backdrop-blur-sm">
          <div className="w-11 h-11 rounded-xl bg-sky-500/10 border border-sky-500/20 flex items-center justify-center text-sky-400 shrink-0">
            <RouteIcon className="w-5 h-5" />
          </div>
          <div>
            <div className="text-xs text-slate-400 font-medium">Total Corridors</div>
            <div className="text-xl font-extrabold text-white">{totalRoutesCount}</div>
          </div>
        </div>

        <div className="bg-slate-900/60 border border-slate-800/80 rounded-2xl p-4 flex items-center space-x-3.5 backdrop-blur-sm">
          <div className="w-11 h-11 rounded-xl bg-emerald-500/10 border border-emerald-500/20 flex items-center justify-center text-emerald-400 shrink-0">
            <MapPin className="w-5 h-5" />
          </div>
          <div>
            <div className="text-xs text-slate-400 font-medium">Total Waypoint Stops</div>
            <div className="text-xl font-extrabold text-white">{totalStopsCount}</div>
          </div>
        </div>

        <div className="bg-slate-900/60 border border-slate-800/80 rounded-2xl p-4 flex items-center space-x-3.5 backdrop-blur-sm">
          <div className="w-11 h-11 rounded-xl bg-teal-500/10 border border-teal-500/20 flex items-center justify-center text-teal-400 shrink-0">
            <Bus className="w-5 h-5" />
          </div>
          <div>
            <div className="text-xs text-slate-400 font-medium">Active Fleet Buses</div>
            <div className="text-xl font-extrabold text-white">{totalActiveBuses}</div>
          </div>
        </div>

        <div className="bg-slate-900/60 border border-slate-800/80 rounded-2xl p-4 flex items-center space-x-3.5 backdrop-blur-sm">
          <div className="w-11 h-11 rounded-xl bg-amber-500/10 border border-amber-500/20 flex items-center justify-center text-amber-400 shrink-0">
            <Compass className="w-5 h-5" />
          </div>
          <div>
            <div className="text-xs text-slate-400 font-medium">Network Coverage</div>
            <div className="text-xl font-extrabold text-white">{totalCorridorKm} <span className="text-xs font-normal text-slate-400">km</span></div>
          </div>
        </div>
      </div>

      {/* Search, Filter & Sort Controls */}
      <div className="flex flex-col sm:flex-row items-stretch sm:items-center justify-between gap-3 bg-slate-900/40 p-2.5 rounded-2xl border border-slate-800/70">
        <div className="relative flex-1">
          <Search className="w-4 h-4 absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-500" />
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Search by route number, origin, destination, or waypoint stop..."
            className="w-full bg-slate-900/80 border border-slate-800 rounded-xl pl-10 pr-4 py-2 text-sm text-slate-200 placeholder-slate-500 focus:outline-none focus:border-sky-500 transition"
          />
          {searchQuery && (
            <button
              onClick={() => setSearchQuery('')}
              className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-500 hover:text-slate-300"
            >
              <X className="w-4 h-4" />
            </button>
          )}
        </div>

        <div className="flex items-center space-x-2 shrink-0">
          <div className="flex items-center space-x-1.5 bg-slate-900/80 border border-slate-800 rounded-xl px-3 py-2 text-xs text-slate-300">
            <ArrowUpDown className="w-3.5 h-3.5 text-slate-500" />
            <span className="text-slate-500">Sort:</span>
            <select
              value={sortBy}
              onChange={(e) => setSortBy(e.target.value)}
              className="bg-transparent text-slate-200 font-medium focus:outline-none cursor-pointer"
            >
              <option value="number" className="bg-slate-900">Route Number</option>
              <option value="distance-asc" className="bg-slate-900">Distance (Shortest first)</option>
              <option value="distance-desc" className="bg-slate-900">Distance (Longest first)</option>
              <option value="duration-asc" className="bg-slate-900">Duration (Fastest)</option>
              <option value="duration-desc" className="bg-slate-900">Duration (Longest)</option>
              <option value="stops" className="bg-slate-900">Most Waypoints</option>
              <option value="buses" className="bg-slate-900">Most Active Buses</option>
            </select>
          </div>
        </div>
      </div>

      {/* Routes Grid / Cards */}
      {loading ? (
        <div className="py-20 flex flex-col items-center justify-center space-y-3">
          <RefreshCw className="w-8 h-8 text-sky-500 animate-spin" />
          <p className="text-sm text-slate-400">Loading transit corridors...</p>
        </div>
      ) : filteredRoutes.length === 0 ? (
        <div className="py-16 px-4 text-center rounded-2xl bg-slate-900/30 border border-slate-800/60">
          <div className="w-14 h-14 rounded-2xl bg-slate-800/80 flex items-center justify-center mx-auto text-slate-500 mb-3">
            <RouteIcon className="w-7 h-7" />
          </div>
          <h3 className="text-base font-semibold text-white">No transit routes found</h3>
          <p className="text-xs text-slate-400 max-w-sm mx-auto mt-1 mb-4">
            {searchQuery
              ? `No routes matched your search "${searchQuery}". Try clearing filters.`
              : 'Get started by creating your first transit corridor route.'}
          </p>
          {searchQuery ? (
            <button
              onClick={() => setSearchQuery('')}
              className="px-3.5 py-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-xs text-slate-200 font-medium transition"
            >
              Clear Search
            </button>
          ) : (
            <button
              onClick={openCreateRouteModal}
              className="px-4 py-2 rounded-xl bg-sky-500 hover:bg-sky-400 text-xs text-slate-950 font-bold transition"
            >
              Create First Route
            </button>
          )}
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4">
          {filteredRoutes.map((route) => {
            const stops = route.stops || [];
            return (
              <div
                key={route.routeId}
                className="bg-slate-900/70 border border-slate-800/80 hover:border-slate-700 rounded-2xl p-5 flex flex-col justify-between transition group shadow-sm hover:shadow-xl hover:shadow-black/20"
              >
                {/* Route Header Badge & Code */}
                <div>
                  <div className="flex items-start justify-between mb-3">
                    <div className="flex items-center space-x-2.5">
                      <div className="px-3 py-1 rounded-xl bg-sky-500/10 border border-sky-500/30 text-sky-400 font-extrabold text-base tracking-wide">
                        Route {route.routeNumber}
                      </div>
                      <span className="text-[11px] font-mono text-slate-500 uppercase">{route.routeId}</span>
                    </div>

                    <div className="flex items-center space-x-1">
                      <button
                        onClick={() => openEditRouteModal(route)}
                        className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 transition"
                        title="Edit route details"
                      >
                        <Edit2 className="w-4 h-4" />
                      </button>
                      <button
                        onClick={() => openDeleteModal(route)}
                        className="p-1.5 rounded-lg text-slate-400 hover:text-rose-400 hover:bg-rose-950/40 transition"
                        title="Delete route"
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    </div>
                  </div>

                  {/* Origin to Destination */}
                  <div className="flex items-center space-x-2 text-white font-semibold text-base mb-3">
                    <span className="truncate">{route.origin}</span>
                    <ArrowRight className="w-4 h-4 text-sky-400 shrink-0" />
                    <span className="truncate">{route.destination}</span>
                  </div>

                  {/* Route Specs (Distance & Time) */}
                  <div className="flex items-center space-x-4 text-xs text-slate-400 mb-4 pb-3 border-b border-slate-800/80">
                    <div className="flex items-center space-x-1.5">
                      <Navigation className="w-3.5 h-3.5 text-sky-400" />
                      <span>{route.totalDistanceKm} km</span>
                    </div>
                    <div className="flex items-center space-x-1.5">
                      <Clock className="w-3.5 h-3.5 text-amber-400" />
                      <span>~{route.estimatedDurationMin} mins</span>
                    </div>
                    <div className="flex items-center space-x-1.5">
                      <Bus className="w-3.5 h-3.5 text-emerald-400" />
                      <span>{route.activeBusesCount} buses active</span>
                    </div>
                  </div>

                  {/* Waypoint Stops Preview */}
                  <div className="mb-4">
                    <div className="flex items-center justify-between text-xs mb-2">
                      <span className="text-slate-400 font-medium flex items-center space-x-1.5">
                        <MapPin className="w-3.5 h-3.5 text-emerald-400" />
                        <span>Waypoints ({stops.length})</span>
                      </span>
                      <button
                        onClick={() => openStopsModal(route)}
                        className="text-sky-400 hover:text-sky-300 font-medium text-[11px] underline-offset-2 hover:underline"
                      >
                        Manage Stops →
                      </button>
                    </div>

                    {stops.length === 0 ? (
                      <div className="text-[11px] text-slate-500 italic py-1.5 bg-slate-950/40 rounded-lg px-2.5">
                        No intermediate waypoint stops mapped yet.
                      </div>
                    ) : (
                      <div className="flex flex-wrap gap-1.5">
                        {stops.slice(0, 3).map((st) => (
                          <span
                            key={st.stopId}
                            className="inline-flex items-center text-[11px] bg-slate-800/70 border border-slate-700/60 rounded-md px-2 py-0.5 text-slate-300"
                          >
                            <span className="text-slate-500 font-mono mr-1">#{st.sequenceOrder}</span>
                            {st.name}
                          </span>
                        ))}
                        {stops.length > 3 && (
                          <span className="text-[11px] bg-slate-800/40 text-slate-400 px-2 py-0.5 rounded-md font-mono">
                            +{stops.length - 3} more
                          </span>
                        )}
                      </div>
                    )}
                  </div>
                </div>

                {/* Footer Action Button */}
                <button
                  onClick={() => openStopsModal(route)}
                  className="w-full mt-2 py-2 rounded-xl bg-slate-800/70 hover:bg-slate-800 text-xs font-semibold text-slate-200 hover:text-white border border-slate-700/70 hover:border-slate-600 transition flex items-center justify-center space-x-2"
                >
                  <MapPin className="w-3.5 h-3.5 text-emerald-400" />
                  <span>Configure {stops.length} Waypoints</span>
                </button>
              </div>
            );
          })}
        </div>
      )}

      {/* ===================================================================== */}
      {/* ADD / EDIT ROUTE MODAL                                                */}
      {/* ===================================================================== */}
      {isRouteModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/80 backdrop-blur-sm animate-fade-in">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl w-full max-w-lg overflow-hidden shadow-2xl animate-scale-in">
            {/* Modal Header */}
            <div className="flex items-center justify-between px-6 py-4 border-b border-slate-800">
              <div className="flex items-center space-x-2.5">
                <div className="w-8 h-8 rounded-lg bg-sky-500/20 text-sky-400 flex items-center justify-center">
                  <RouteIcon className="w-4 h-4" />
                </div>
                <h2 className="font-bold text-white text-base">
                  {modalMode === 'create' ? 'Create New Transit Corridor' : `Edit Route ${routeFormData.routeNumber}`}
                </h2>
              </div>
              <button
                onClick={() => setIsRouteModalOpen(false)}
                className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 transition"
              >
                <X className="w-4 h-4" />
              </button>
            </div>

            {/* Modal Body Form */}
            <form onSubmit={handleRouteSubmit} className="p-6 space-y-4">
              <div className="grid grid-cols-2 gap-3">
                {/* Route Number */}
                <div>
                  <label className="block text-xs font-medium text-slate-300 mb-1">
                    Route Number <span className="text-rose-400">*</span>
                  </label>
                  <input
                    type="text"
                    value={routeFormData.routeNumber}
                    onChange={(e) => setRouteFormData({ ...routeFormData, routeNumber: e.target.value })}
                    placeholder="e.g. 100, 138, 255"
                    className={`w-full bg-slate-950 border rounded-xl px-3 py-2 text-sm text-white placeholder-slate-600 focus:outline-none transition ${
                      routeFormErrors.routeNumber ? 'border-rose-500' : 'border-slate-800 focus:border-sky-500'
                    }`}
                  />
                  {routeFormErrors.routeNumber && (
                    <p className="text-[11px] text-rose-400 mt-1">{routeFormErrors.routeNumber}</p>
                  )}
                </div>

                {/* Route ID (Optional) */}
                <div>
                  <label className="block text-xs font-medium text-slate-300 mb-1">
                    Route Identifier <span className="text-slate-500 text-[10px]">(Optional)</span>
                  </label>
                  <input
                    type="text"
                    value={routeFormData.routeId}
                    disabled={modalMode === 'edit'}
                    onChange={(e) => setRouteFormData({ ...routeFormData, routeId: e.target.value })}
                    placeholder={modalMode === 'create' ? 'Auto-generated' : ''}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-sm text-slate-300 placeholder-slate-600 focus:outline-none focus:border-sky-500 disabled:opacity-50 transition"
                  />
                </div>
              </div>

              {/* Origin Terminus */}
              <div>
                <label className="block text-xs font-medium text-slate-300 mb-1">
                  Origin Terminus <span className="text-rose-400">*</span>
                </label>
                <input
                  type="text"
                  value={routeFormData.origin}
                  onChange={(e) => setRouteFormData({ ...routeFormData, origin: e.target.value })}
                  placeholder="e.g. Panadura, Kaduwela, Colombo Fort"
                  className={`w-full bg-slate-950 border rounded-xl px-3 py-2 text-sm text-white placeholder-slate-600 focus:outline-none transition ${
                    routeFormErrors.origin ? 'border-rose-500' : 'border-slate-800 focus:border-sky-500'
                  }`}
                />
                {routeFormErrors.origin && (
                  <p className="text-[11px] text-rose-400 mt-1">{routeFormErrors.origin}</p>
                )}
              </div>

              {/* Destination Terminus */}
              <div>
                <label className="block text-xs font-medium text-slate-300 mb-1">
                  Destination Terminus <span className="text-rose-400">*</span>
                </label>
                <input
                  type="text"
                  value={routeFormData.destination}
                  onChange={(e) => setRouteFormData({ ...routeFormData, destination: e.target.value })}
                  placeholder="e.g. Colombo Fort, Kollupitiya, Pettah"
                  className={`w-full bg-slate-950 border rounded-xl px-3 py-2 text-sm text-white placeholder-slate-600 focus:outline-none transition ${
                    routeFormErrors.destination ? 'border-rose-500' : 'border-slate-800 focus:border-sky-500'
                  }`}
                />
                {routeFormErrors.destination && (
                  <p className="text-[11px] text-rose-400 mt-1">{routeFormErrors.destination}</p>
                )}
              </div>

              <div className="grid grid-cols-2 gap-3">
                {/* Distance km */}
                <div>
                  <label className="block text-xs font-medium text-slate-300 mb-1">
                    Total Distance (km) <span className="text-rose-400">*</span>
                  </label>
                  <input
                    type="number"
                    step="0.1"
                    min="0.1"
                    value={routeFormData.totalDistanceKm}
                    onChange={(e) => setRouteFormData({ ...routeFormData, totalDistanceKm: e.target.value })}
                    placeholder="e.g. 28.5"
                    className={`w-full bg-slate-950 border rounded-xl px-3 py-2 text-sm text-white placeholder-slate-600 focus:outline-none transition ${
                      routeFormErrors.totalDistanceKm ? 'border-rose-500' : 'border-slate-800 focus:border-sky-500'
                    }`}
                  />
                  {routeFormErrors.totalDistanceKm && (
                    <p className="text-[11px] text-rose-400 mt-1">{routeFormErrors.totalDistanceKm}</p>
                  )}
                </div>

                {/* Duration min */}
                <div>
                  <label className="block text-xs font-medium text-slate-300 mb-1">
                    Est. Duration (mins) <span className="text-rose-400">*</span>
                  </label>
                  <input
                    type="number"
                    min="1"
                    value={routeFormData.estimatedDurationMin}
                    onChange={(e) => setRouteFormData({ ...routeFormData, estimatedDurationMin: e.target.value })}
                    placeholder="e.g. 75"
                    className={`w-full bg-slate-950 border rounded-xl px-3 py-2 text-sm text-white placeholder-slate-600 focus:outline-none transition ${
                      routeFormErrors.estimatedDurationMin ? 'border-rose-500' : 'border-slate-800 focus:border-sky-500'
                    }`}
                  />
                  {routeFormErrors.estimatedDurationMin && (
                    <p className="text-[11px] text-rose-400 mt-1">{routeFormErrors.estimatedDurationMin}</p>
                  )}
                </div>
              </div>

              {/* Modal Actions */}
              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setIsRouteModalOpen(false)}
                  className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 font-medium text-xs transition"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={actionLoading}
                  className="px-5 py-2 rounded-xl bg-sky-500 hover:bg-sky-400 text-slate-950 font-bold text-xs flex items-center space-x-1.5 shadow-lg shadow-sky-500/20 disabled:opacity-50 transition"
                >
                  {actionLoading ? (
                    <RefreshCw className="w-3.5 h-3.5 animate-spin" />
                  ) : (
                    <Check className="w-3.5 h-3.5" />
                  )}
                  <span>{modalMode === 'create' ? 'Create Route' : 'Save Changes'}</span>
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* WAYPOINT STOPS MANAGEMENT DRAWER / MODAL                             */}
      {/* ===================================================================== */}
      {isStopsModalOpen && activeRoute && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/85 backdrop-blur-md animate-fade-in">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl w-full max-w-2xl max-h-[90vh] flex flex-col shadow-2xl animate-scale-in">
            {/* Header */}
            <div className="flex items-center justify-between px-6 py-4 border-b border-slate-800 shrink-0">
              <div className="flex items-center space-x-3">
                <div className="w-9 h-9 rounded-xl bg-emerald-500/20 text-emerald-400 flex items-center justify-center">
                  <MapPin className="w-5 h-5" />
                </div>
                <div>
                  <div className="flex items-center space-x-2">
                    <span className="font-extrabold text-white text-base">
                      Route {activeRoute.routeNumber} Waypoints
                    </span>
                    <span className="px-2 py-0.5 rounded-full bg-slate-800 text-[10px] text-slate-400 font-mono">
                      {activeRoute.stops?.length || 0} stops
                    </span>
                  </div>
                  <p className="text-xs text-slate-400">
                    {activeRoute.origin} ↔ {activeRoute.destination}
                  </p>
                </div>
              </div>

              <button
                onClick={() => setIsStopsModalOpen(false)}
                className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 transition"
              >
                <X className="w-4 h-4" />
              </button>
            </div>

            {/* Content: List + Add Form (Scrollable) */}
            <div className="p-6 space-y-6 overflow-y-auto min-h-0 flex-1">
              {/* Add / Edit Stop Sub-form */}
              <div className="bg-slate-950/70 border border-slate-800/80 rounded-2xl p-4">
                <div className="flex items-center justify-between mb-3">
                  <h4 className="text-xs font-bold uppercase tracking-wider text-emerald-400 flex items-center space-x-1.5">
                    <Plus className="w-3.5 h-3.5" />
                    <span>{editingStopId ? 'Edit Waypoint Stop' : 'Add Intermediate Stop'}</span>
                  </h4>
                  {editingStopId && (
                    <button
                      onClick={handleCancelEditStop}
                      className="text-xs text-slate-400 hover:text-white underline"
                    >
                      Cancel Editing
                    </button>
                  )}
                </div>

                <form onSubmit={handleStopSubmit} className="space-y-3">
                  <div>
                    <label className="block text-[11px] font-medium text-slate-300 mb-1">
                      Stop / Station Name <span className="text-rose-400">*</span>
                    </label>
                    <input
                      type="text"
                      value={stopFormData.name}
                      onChange={(e) => setStopFormData({ ...stopFormData, name: e.target.value })}
                      placeholder="e.g. Moratuwa Junction, Katubedda Campus, Ratmalana Airport"
                      className={`w-full bg-slate-900 border rounded-xl px-3 py-1.5 text-xs text-white placeholder-slate-600 focus:outline-none transition ${
                        stopFormErrors.name ? 'border-rose-500' : 'border-slate-800 focus:border-emerald-500'
                      }`}
                    />
                    {stopFormErrors.name && (
                      <p className="text-[10px] text-rose-400 mt-1">{stopFormErrors.name}</p>
                    )}
                  </div>

                  <div>
                    <p className="text-[11px] text-slate-400 mb-1">Click the map to set the stop position.</p>
                    <StopPickerMap
                      stops={activeRoute.stops}
                      latitude={stopFormData.latitude}
                      longitude={stopFormData.longitude}
                      onPick={(latitude, longitude) => setStopFormData((prev) => ({ ...prev, latitude, longitude }))}
                    />
                  </div>

                  <div className="grid grid-cols-3 gap-2.5">
                    <div>
                      <label className="block text-[11px] font-medium text-slate-300 mb-1">
                        Latitude <span className="text-rose-400">*</span>
                      </label>
                      <input
                        type="number"
                        step="0.000001"
                        value={stopFormData.latitude}
                        onChange={(e) => setStopFormData({ ...stopFormData, latitude: e.target.value })}
                        placeholder="6.7735"
                        className={`w-full bg-slate-900 border rounded-xl px-3 py-1.5 text-xs text-white placeholder-slate-600 focus:outline-none transition ${
                          stopFormErrors.latitude ? 'border-rose-500' : 'border-slate-800 focus:border-emerald-500'
                        }`}
                      />
                    </div>

                    <div>
                      <label className="block text-[11px] font-medium text-slate-300 mb-1">
                        Longitude <span className="text-rose-400">*</span>
                      </label>
                      <input
                        type="number"
                        step="0.000001"
                        value={stopFormData.longitude}
                        onChange={(e) => setStopFormData({ ...stopFormData, longitude: e.target.value })}
                        placeholder="79.8826"
                        className={`w-full bg-slate-900 border rounded-xl px-3 py-1.5 text-xs text-white placeholder-slate-600 focus:outline-none transition ${
                          stopFormErrors.longitude ? 'border-rose-500' : 'border-slate-800 focus:border-emerald-500'
                        }`}
                      />
                    </div>

                    <div>
                      <label className="block text-[11px] font-medium text-slate-300 mb-1">Sequence</label>
                      <input
                        type="number"
                        min="1"
                        value={stopFormData.sequenceOrder}
                        onChange={(e) => setStopFormData({ ...stopFormData, sequenceOrder: e.target.value })}
                        className="w-full bg-slate-900 border border-slate-800 rounded-xl px-3 py-1.5 text-xs text-white focus:outline-none focus:border-emerald-500 transition"
                      />
                    </div>
                  </div>

                  <div className="flex justify-end pt-1">
                    <button
                      type="submit"
                      disabled={stopLoading}
                      className="px-4 py-1.5 rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold text-xs flex items-center space-x-1.5 shadow-md shadow-emerald-500/20 disabled:opacity-50 transition"
                    >
                      {stopLoading ? (
                        <RefreshCw className="w-3.5 h-3.5 animate-spin" />
                      ) : (
                        <Check className="w-3.5 h-3.5" />
                      )}
                      <span>{editingStopId ? 'Save Waypoint' : 'Add Stop'}</span>
                    </button>
                  </div>
                </form>
              </div>

              {/* Stops List */}
              <div className="space-y-2">
                <div className="flex items-center justify-between text-xs text-slate-400 px-1 font-semibold">
                  <span>WAYPOINT SEQUENCE</span>
                  <span>ACTIONS</span>
                </div>

                {(!activeRoute.stops || activeRoute.stops.length === 0) ? (
                  <div className="py-8 text-center text-xs text-slate-500 italic bg-slate-950/30 rounded-xl border border-slate-800/40">
                    No waypoints registered yet. Use the form above to add station stops along this route.
                  </div>
                ) : (
                  <div className="space-y-2">
                    {activeRoute.stops.map((stop, idx) => (
                      <div
                        key={stop.stopId}
                        className={`flex items-center justify-between p-3 rounded-xl border transition ${
                          editingStopId === stop.stopId
                            ? 'bg-emerald-950/20 border-emerald-500/50'
                            : 'bg-slate-950/50 border-slate-800 hover:border-slate-700'
                        }`}
                      >
                        {/* Stop details */}
                        <div className="flex items-center space-x-3">
                          {/* Order badge */}
                          <div className="w-7 h-7 rounded-lg bg-slate-800/80 border border-slate-700 flex items-center justify-center text-xs font-mono font-bold text-emerald-400 shrink-0">
                            #{stop.sequenceOrder}
                          </div>

                          <div>
                            <div className="text-sm font-semibold text-white">{stop.name}</div>
                            <div className="text-[11px] text-slate-500 font-mono">
                              Lat: {parseFloat(stop.latitude).toFixed(4)}, Lng: {parseFloat(stop.longitude).toFixed(4)}
                            </div>
                          </div>
                        </div>

                        {/* Actions (Move, Edit, Delete) */}
                        <div className="flex items-center space-x-1">
                          <button
                            onClick={() => handleMoveStop(idx, 'up')}
                            disabled={idx === 0 || stopLoading}
                            className="p-1 rounded text-slate-400 hover:text-white hover:bg-slate-800 disabled:opacity-20 transition"
                            title="Move stop earlier in sequence"
                          >
                            <ChevronUp className="w-4 h-4" />
                          </button>
                          <button
                            onClick={() => handleMoveStop(idx, 'down')}
                            disabled={idx === activeRoute.stops.length - 1 || stopLoading}
                            className="p-1 rounded text-slate-400 hover:text-white hover:bg-slate-800 disabled:opacity-20 transition"
                            title="Move stop later in sequence"
                          >
                            <ChevronDown className="w-4 h-4" />
                          </button>
                          <button
                            onClick={() => handleEditStopClick(stop)}
                            className="p-1 rounded text-slate-400 hover:text-emerald-400 hover:bg-slate-800 transition"
                            title="Edit stop"
                          >
                            <Edit2 className="w-3.5 h-3.5" />
                          </button>
                          <button
                            onClick={() => handleDeleteStop(stop.stopId, stop.name)}
                            disabled={stopLoading}
                            className="p-1 rounded text-slate-400 hover:text-rose-400 hover:bg-rose-950/40 transition"
                            title="Delete stop"
                          >
                            <Trash2 className="w-3.5 h-3.5" />
                          </button>
                        </div>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>

            {/* Footer */}
            <div className="px-6 py-3 border-t border-slate-800 flex justify-end shrink-0">
              <button
                onClick={() => setIsStopsModalOpen(false)}
                className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-200 text-xs font-semibold transition"
              >
                Done
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* DELETE CONFIRMATION MODAL                                             */}
      {/* ===================================================================== */}
      {isDeleteModalOpen && routeToDelete && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/80 backdrop-blur-sm animate-fade-in">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl w-full max-w-md p-6 shadow-2xl animate-scale-in">
            <div className="w-12 h-12 rounded-2xl bg-rose-500/10 border border-rose-500/20 text-rose-400 flex items-center justify-center mb-4">
              <Trash2 className="w-6 h-6" />
            </div>

            <h3 className="text-lg font-bold text-white mb-2">Delete Route {routeToDelete.routeNumber}?</h3>
            <p className="text-xs text-slate-400 leading-relaxed mb-4">
              Are you sure you want to delete the corridor{' '}
              <span className="text-white font-medium">
                "{routeToDelete.origin} ↔ {routeToDelete.destination}"
              </span>
              ? This action will permanently remove all associated waypoint stops and safely unassign any fleet
              buses currently assigned to this route.
            </p>

            <div className="flex items-center justify-end space-x-3 pt-2">
              <button
                type="button"
                onClick={() => setIsDeleteModalOpen(false)}
                className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 font-medium text-xs transition"
              >
                Cancel
              </button>
              <button
                type="button"
                onClick={confirmDeleteRoute}
                disabled={actionLoading}
                className="px-5 py-2 rounded-xl bg-rose-600 hover:bg-rose-500 text-white font-bold text-xs flex items-center space-x-1.5 shadow-lg shadow-rose-600/20 disabled:opacity-50 transition"
              >
                {actionLoading ? <RefreshCw className="w-3.5 h-3.5 animate-spin" /> : null}
                <span>Delete Route</span>
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

