import React, { useState, useEffect, useMemo } from 'react';
import scheduleService from '../../services/scheduleService';
import {
  Calendar,
  Clock,
  Bus,
  User,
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
  ArrowRight,
  ArrowLeftRight,
  Layers,
  Activity,
  Zap,
  ChevronDown,
} from 'lucide-react';

export default function AdminSchedulesPage() {
  const [schedules, setSchedules] = useState([]);
  const [options, setOptions] = useState({ routes: [], buses: [], drivers: [] });
  const [loading, setLoading] = useState(true);
  const [actionLoading, setActionLoading] = useState(false);
  const [searchQuery, setSearchQuery] = useState('');
  const [routeFilter, setRouteFilter] = useState('all');
  const [statusFilter, setStatusFilter] = useState('all');
  const [directionFilter, setDirectionFilter] = useState('all');
  const [feedback, setFeedback] = useState({ type: null, message: null });

  // Modal States
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [modalMode, setModalMode] = useState('create'); // 'create' | 'edit'
  const [selectedScheduleId, setSelectedScheduleId] = useState(null);

  // Form State
  const initialFormData = {
    routeId: '',
    busId: '',
    driverId: '',
    departureTime: '06:30',
    arrivalTime: '',
    direction: 'Outbound',
    daysOfWeek: 'Daily',
    tripType: 'Regular',
    status: 'Scheduled',
    isActive: true,
  };
  const [formData, setFormData] = useState(initialFormData);
  const [formErrors, setFormErrors] = useState({});

  // Delete Modal State
  const [isDeleteModalOpen, setIsDeleteModalOpen] = useState(false);
  const [scheduleToDelete, setScheduleToDelete] = useState(null);

  // Auto-dismiss feedback
  useEffect(() => {
    if (feedback.message) {
      const timer = setTimeout(() => {
        setFeedback({ type: null, message: null });
      }, 4000);
      return () => clearTimeout(timer);
    }
  }, [feedback]);

  // Fetch data
  const fetchData = async () => {
    setLoading(true);
    try {
      const [schedulesData, optionsData] = await Promise.all([
        scheduleService.getSchedules(),
        scheduleService.getOptions(),
      ]);
      setSchedules(schedulesData);
      setOptions(optionsData);
    } catch (err) {
      console.error('Failed to load schedule data:', err);
      setFeedback({
        type: 'error',
        message: 'Could not load timetable schedules. Please check your connection.',
      });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchData();
  }, []);

  // Compute arrival time automatically when route or departure time changes in form
  const handleDepartureTimeChange = (depTime, currentRouteId = formData.routeId) => {
    setFormData((prev) => {
      let computedArrival = prev.arrivalTime;
      if (depTime && currentRouteId) {
        const selectedRoute = options.routes.find((r) => r.routeId === currentRouteId);
        const durationMin = selectedRoute?.estimatedDurationMin || 60;
        const [h, m] = depTime.split(':').map(Number);
        if (!isNaN(h) && !isNaN(m)) {
          const totalMin = h * 60 + m + durationMin;
          const arrH = Math.floor((totalMin % 1440) / 60);
          const arrM = totalMin % 60;
          computedArrival = `${String(arrH).padStart(2, '0')}:${String(arrM).padStart(2, '0')}`;
        }
      }
      return {
        ...prev,
        departureTime: depTime,
        arrivalTime: computedArrival,
      };
    });
  };

  const handleRouteChange = (rId) => {
    setFormData((prev) => {
      let computedArrival = prev.arrivalTime;
      if (rId && prev.departureTime) {
        const selectedRoute = options.routes.find((r) => r.routeId === rId);
        const durationMin = selectedRoute?.estimatedDurationMin || 60;
        const [h, m] = prev.departureTime.split(':').map(Number);
        if (!isNaN(h) && !isNaN(m)) {
          const totalMin = h * 60 + m + durationMin;
          const arrH = Math.floor((totalMin % 1440) / 60);
          const arrM = totalMin % 60;
          computedArrival = `${String(arrH).padStart(2, '0')}:${String(arrM).padStart(2, '0')}`;
        }
      }
      return {
        ...prev,
        routeId: rId,
        arrivalTime: computedArrival,
      };
    });
  };

  // Filtered Schedules
  const filteredSchedules = useMemo(() => {
    return schedules.filter((s) => {
      if (routeFilter !== 'all' && s.routeId !== routeFilter) return false;
      if (statusFilter !== 'all' && s.status.toLowerCase() !== statusFilter.toLowerCase()) return false;
      if (directionFilter !== 'all' && s.direction.toLowerCase() !== directionFilter.toLowerCase()) return false;

      if (searchQuery.trim()) {
        const q = searchQuery.toLowerCase().trim();
        const matchesRoute = s.routeNumber?.toLowerCase().includes(q) ||
                             s.routeName?.toLowerCase().includes(q) ||
                             s.origin?.toLowerCase().includes(q) ||
                             s.destination?.toLowerCase().includes(q);
        const matchesBus = s.busId?.toLowerCase().includes(q) ||
                           s.busRegistrationNumber?.toLowerCase().includes(q);
        const matchesDriver = s.driverName?.toLowerCase().includes(q) ||
                              s.driverNumber?.toLowerCase().includes(q);
        const matchesType = s.tripType?.toLowerCase().includes(q);
        const matchesTime = s.departureTime?.includes(q) || s.arrivalTime?.includes(q);

        if (!matchesRoute && !matchesBus && !matchesDriver && !matchesType && !matchesTime) {
          return false;
        }
      }

      return true;
    });
  }, [schedules, routeFilter, statusFilter, directionFilter, searchQuery]);

  // KPI calculations
  const totalTrips = schedules.length;
  const activeTrips = useMemo(() => schedules.filter((s) => s.status === 'Active').length, [schedules]);
  const busesAssigned = useMemo(() => new Set(schedules.filter((s) => s.busId).map((s) => s.busId)).size, [schedules]);
  const driversAssigned = useMemo(() => new Set(schedules.filter((s) => s.driverId).map((s) => s.driverId)).size, [schedules]);

  // Modal open
  const openCreateModal = () => {
    setModalMode('create');
    setSelectedScheduleId(null);
    const defaultRoute = options.routes[0]?.routeId || '';
    const initial = {
      ...initialFormData,
      routeId: defaultRoute,
    };
    setFormData(initial);
    handleDepartureTimeChange('06:30', defaultRoute);
    setFormErrors({});
    setIsModalOpen(true);
  };

  const openEditModal = (sch) => {
    setModalMode('edit');
    setSelectedScheduleId(sch.id);
    setFormData({
      routeId: sch.routeId,
      busId: sch.busId || '',
      driverId: sch.driverId ? String(sch.driverId) : '',
      departureTime: sch.departureTime,
      arrivalTime: sch.arrivalTime,
      direction: sch.direction || 'Outbound',
      daysOfWeek: sch.daysOfWeek || 'Daily',
      tripType: sch.tripType || 'Regular',
      status: sch.status || 'Scheduled',
      isActive: sch.isActive,
    });
    setFormErrors({});
    setIsModalOpen(true);
  };

  const validateForm = () => {
    const errors = {};
    if (!formData.routeId) {
      errors.routeId = 'Please select a transit route.';
    }
    if (!formData.departureTime) {
      errors.departureTime = 'Departure time is required.';
    }
    if (!formData.arrivalTime) {
      errors.arrivalTime = 'Arrival time is required.';
    }
    setFormErrors(errors);
    return Object.keys(errors).length === 0;
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!validateForm()) return;

    setActionLoading(true);
    try {
      const payload = {
        routeId: formData.routeId,
        busId: formData.busId?.trim() || null,
        driverId: formData.driverId ? parseInt(formData.driverId, 10) : null,
        departureTime: formData.departureTime,
        arrivalTime: formData.arrivalTime,
        direction: formData.direction,
        daysOfWeek: formData.daysOfWeek,
        tripType: formData.tripType,
        status: formData.status,
        isActive: formData.isActive,
      };

      if (modalMode === 'create') {
        const created = await scheduleService.createSchedule(payload);
        setFeedback({
          type: 'success',
          message: `Scheduled trip at ${created.departureTime} on Route ${created.routeNumber} was created!`,
        });
      } else {
        const updated = await scheduleService.updateSchedule(selectedScheduleId, payload);
        setFeedback({
          type: 'success',
          message: `Schedule #${updated.id} was successfully updated!`,
        });
      }

      setIsModalOpen(false);
      await fetchData();
    } catch (err) {
      console.error('Schedule submit error:', err);
      const msg = err.response?.data?.message || 'Failed to save schedule trip.';
      setFeedback({ type: 'error', message: msg });
    } finally {
      setActionLoading(false);
    }
  };

  const handleStatusChange = async (scheduleId, newStatus) => {
    try {
      await scheduleService.updateStatus(scheduleId, newStatus);
      setFeedback({ type: 'success', message: `Trip status updated to "${newStatus}".` });
      setSchedules((prev) =>
        prev.map((s) => (s.id === scheduleId ? { ...s, status: newStatus } : s))
      );
    } catch (err) {
      console.error('Failed to update status:', err);
      setFeedback({ type: 'error', message: 'Could not update trip status.' });
    }
  };

  const openDeleteModal = (sch) => {
    setScheduleToDelete(sch);
    setIsDeleteModalOpen(true);
  };

  const confirmDelete = async () => {
    if (!scheduleToDelete) return;
    setActionLoading(true);
    try {
      await scheduleService.deleteSchedule(scheduleToDelete.id);
      setFeedback({
        type: 'success',
        message: `Schedule #${scheduleToDelete.id} (${scheduleToDelete.departureTime} - Route ${scheduleToDelete.routeNumber}) deleted.`,
      });
      setIsDeleteModalOpen(false);
      setScheduleToDelete(null);
      await fetchData();
    } catch (err) {
      console.error('Failed to delete schedule:', err);
      const msg = err.response?.data?.message || 'Could not delete schedule.';
      setFeedback({ type: 'error', message: msg });
    } finally {
      setActionLoading(false);
    }
  };

  const getStatusBadge = (status) => {
    switch (status) {
      case 'Active':
        return 'bg-emerald-500/10 text-emerald-400 border-emerald-500/30';
      case 'Completed':
        return 'bg-slate-500/10 text-slate-400 border-slate-500/30';
      case 'Cancelled':
        return 'bg-rose-500/10 text-rose-400 border-rose-500/30';
      case 'Delayed':
        return 'bg-amber-500/10 text-amber-400 border-amber-500/30';
      case 'Scheduled':
      default:
        return 'bg-sky-500/10 text-sky-400 border-sky-500/30';
    }
  };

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
            <div className="w-10 h-10 rounded-xl bg-gradient-to-tr from-amber-500 to-orange-500 flex items-center justify-center shadow-lg shadow-amber-500/20">
              <Calendar className="w-5 h-5 text-slate-950 font-bold" />
            </div>
            <div>
              <h1 className="text-2xl font-bold text-white tracking-tight">Timetables & Shift Schedules</h1>
              <p className="text-xs text-slate-400">
                Manage daily departures, inbound/outbound headways, vehicle allocations, and driver shifts
              </p>
            </div>
          </div>
        </div>

        <div className="flex items-center space-x-2">
          <button
            onClick={fetchData}
            disabled={loading}
            className="p-2.5 rounded-xl bg-slate-900 border border-slate-800 text-slate-300 hover:text-white hover:bg-slate-800 transition disabled:opacity-50"
            title="Refresh schedules"
          >
            <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin text-amber-400' : ''}`} />
          </button>
          <button
            onClick={openCreateModal}
            className="flex items-center space-x-2 px-4 py-2.5 rounded-xl bg-gradient-to-r from-amber-500 to-orange-600 hover:from-amber-400 hover:to-orange-500 text-slate-950 font-bold text-sm shadow-lg shadow-amber-500/20 hover:shadow-amber-500/30 transition active:scale-[0.98]"
          >
            <Plus className="w-4 h-4 text-slate-950 font-extrabold" />
            <span>Add Scheduled Trip</span>
          </button>
        </div>
      </div>

      {/* KPI Cards */}
      <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
        <div className="bg-slate-900/60 border border-slate-800/80 rounded-2xl p-4 flex items-center space-x-3.5 backdrop-blur-sm">
          <div className="w-11 h-11 rounded-xl bg-amber-500/10 border border-amber-500/20 flex items-center justify-center text-amber-400 shrink-0">
            <Calendar className="w-5 h-5" />
          </div>
          <div>
            <div className="text-xs text-slate-400 font-medium">Daily Scheduled Trips</div>
            <div className="text-xl font-extrabold text-white">{totalTrips}</div>
          </div>
        </div>

        <div className="bg-slate-900/60 border border-slate-800/80 rounded-2xl p-4 flex items-center space-x-3.5 backdrop-blur-sm">
          <div className="w-11 h-11 rounded-xl bg-emerald-500/10 border border-emerald-500/20 flex items-center justify-center text-emerald-400 shrink-0">
            <Activity className="w-5 h-5" />
          </div>
          <div>
            <div className="text-xs text-slate-400 font-medium">Active Trips Right Now</div>
            <div className="text-xl font-extrabold text-white">{activeTrips}</div>
          </div>
        </div>

        <div className="bg-slate-900/60 border border-slate-800/80 rounded-2xl p-4 flex items-center space-x-3.5 backdrop-blur-sm">
          <div className="w-11 h-11 rounded-xl bg-sky-500/10 border border-sky-500/20 flex items-center justify-center text-sky-400 shrink-0">
            <Bus className="w-5 h-5" />
          </div>
          <div>
            <div className="text-xs text-slate-400 font-medium">Allocated Fleet Buses</div>
            <div className="text-xl font-extrabold text-white">{busesAssigned}</div>
          </div>
        </div>

        <div className="bg-slate-900/60 border border-slate-800/80 rounded-2xl p-4 flex items-center space-x-3.5 backdrop-blur-sm">
          <div className="w-11 h-11 rounded-xl bg-purple-500/10 border border-purple-500/20 flex items-center justify-center text-purple-400 shrink-0">
            <User className="w-5 h-5" />
          </div>
          <div>
            <div className="text-xs text-slate-400 font-medium">Assigned Shift Drivers</div>
            <div className="text-xl font-extrabold text-white">{driversAssigned}</div>
          </div>
        </div>
      </div>

      {/* Filter and Search Bar */}
      <div className="flex flex-col lg:flex-row items-stretch lg:items-center justify-between gap-3 bg-slate-900/40 p-2.5 rounded-2xl border border-slate-800/70">
        <div className="relative flex-1">
          <Search className="w-4 h-4 absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-500" />
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Search by route, driver, bus registration, departure time..."
            className="w-full bg-slate-900/80 border border-slate-800 rounded-xl pl-10 pr-4 py-2 text-sm text-slate-200 placeholder-slate-500 focus:outline-none focus:border-amber-500 transition"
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

        <div className="flex flex-wrap items-center gap-2">
          {/* Route filter */}
          <select
            value={routeFilter}
            onChange={(e) => setRouteFilter(e.target.value)}
            className="bg-slate-900/80 border border-slate-800 rounded-xl px-3 py-2 text-xs text-slate-200 focus:outline-none focus:border-amber-500 cursor-pointer"
          >
            <option value="all" className="bg-slate-900">All Routes</option>
            {options.routes.map((r) => (
              <option key={r.routeId} value={r.routeId} className="bg-slate-900">
                Route {r.routeNumber} ({r.origin} ↔ {r.destination})
              </option>
            ))}
          </select>

          {/* Status filter */}
          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="bg-slate-900/80 border border-slate-800 rounded-xl px-3 py-2 text-xs text-slate-200 focus:outline-none focus:border-amber-500 cursor-pointer"
          >
            <option value="all" className="bg-slate-900">All Statuses</option>
            <option value="Scheduled" className="bg-slate-900">Scheduled</option>
            <option value="Active" className="bg-slate-900">Active</option>
            <option value="Completed" className="bg-slate-900">Completed</option>
            <option value="Delayed" className="bg-slate-900">Delayed</option>
            <option value="Cancelled" className="bg-slate-900">Cancelled</option>
          </select>

          {/* Direction filter */}
          <select
            value={directionFilter}
            onChange={(e) => setDirectionFilter(e.target.value)}
            className="bg-slate-900/80 border border-slate-800 rounded-xl px-3 py-2 text-xs text-slate-200 focus:outline-none focus:border-amber-500 cursor-pointer"
          >
            <option value="all" className="bg-slate-900">All Directions</option>
            <option value="Outbound" className="bg-slate-900">Outbound</option>
            <option value="Inbound" className="bg-slate-900">Inbound</option>
          </select>
        </div>
      </div>

      {/* Timetable List */}
      {loading ? (
        <div className="py-20 flex flex-col items-center justify-center space-y-3">
          <RefreshCw className="w-8 h-8 text-amber-500 animate-spin" />
          <p className="text-sm text-slate-400">Loading transit timetables...</p>
        </div>
      ) : filteredSchedules.length === 0 ? (
        <div className="py-16 px-4 text-center rounded-2xl bg-slate-900/30 border border-slate-800/60">
          <div className="w-14 h-14 rounded-2xl bg-slate-800/80 flex items-center justify-center mx-auto text-slate-500 mb-3">
            <Calendar className="w-7 h-7" />
          </div>
          <h3 className="text-base font-semibold text-white">No schedules found</h3>
          <p className="text-xs text-slate-400 max-w-sm mx-auto mt-1 mb-4">
            {searchQuery || routeFilter !== 'all' || statusFilter !== 'all'
              ? 'No trips matched your active filters. Try clearing them.'
              : 'Add your first scheduled trip departure to set up daily timetables.'}
          </p>
          <button
            onClick={openCreateModal}
            className="px-4 py-2 rounded-xl bg-amber-500 hover:bg-amber-400 text-xs text-slate-950 font-bold transition"
          >
            Create First Scheduled Trip
          </button>
        </div>
      ) : (
        <div className="space-y-3">
          {filteredSchedules.map((sch) => {
            const isOutbound = sch.direction.toLowerCase() === 'outbound';
            const fromTerminus = isOutbound ? sch.origin : sch.destination;
            const toTerminus = isOutbound ? sch.destination : sch.origin;

            return (
              <div
                key={sch.id}
                className="bg-slate-900/70 border border-slate-800/80 hover:border-slate-700 rounded-2xl p-4 transition group shadow-sm flex flex-col md:flex-row md:items-center justify-between gap-4"
              >
                {/* Time & Route Info */}
                <div className="flex items-center space-x-4">
                  {/* Time Badge */}
                  <div className="bg-slate-950/70 border border-slate-800 rounded-xl px-3 py-2 flex flex-col items-center justify-center min-w-[95px] shrink-0">
                    <div className="flex items-center space-x-1 text-white font-extrabold text-base">
                      <Clock className="w-3.5 h-3.5 text-amber-400" />
                      <span>{sch.departureTime}</span>
                    </div>
                    <span className="text-[10px] text-slate-500 font-medium">arr ~{sch.arrivalTime}</span>
                  </div>

                  {/* Route & Corridor Details */}
                  <div>
                    <div className="flex items-center space-x-2 mb-1">
                      <span className="px-2.5 py-0.5 rounded-lg bg-sky-500/10 border border-sky-500/20 text-sky-400 font-extrabold text-xs">
                        Route {sch.routeNumber}
                      </span>
                      <span
                        className={`px-2 py-0.5 rounded-md text-[10px] font-semibold border ${
                          isOutbound
                            ? 'bg-emerald-950/40 border-emerald-500/30 text-emerald-400'
                            : 'bg-purple-950/40 border-purple-500/30 text-purple-400'
                        }`}
                      >
                        {sch.direction}
                      </span>
                      <span className="text-[11px] text-slate-500 font-mono">#{sch.tripType}</span>
                    </div>

                    <div className="flex items-center space-x-2 text-white font-semibold text-sm">
                      <span>{fromTerminus}</span>
                      <ArrowRight className="w-3.5 h-3.5 text-amber-400 shrink-0" />
                      <span>{toTerminus}</span>
                    </div>

                    <div className="text-[11px] text-slate-400 flex items-center space-x-3 mt-1">
                      <span>Runs: <strong className="text-slate-300 font-medium">{sch.daysOfWeek}</strong></span>
                      <span>•</span>
                      <span>~{sch.estimatedDurationMin} mins ({sch.totalDistanceKm} km)</span>
                    </div>
                  </div>
                </div>

                {/* Vehicle & Driver Assignment */}
                <div className="flex flex-wrap md:flex-col lg:flex-row items-center gap-3">
                  {/* Bus */}
                  <div className="flex items-center space-x-2 bg-slate-950/50 border border-slate-800 rounded-xl px-3 py-1.5 text-xs">
                    <Bus className="w-3.5 h-3.5 text-sky-400 shrink-0" />
                    {sch.busRegistrationNumber ? (
                      <div>
                        <div className="font-semibold text-white">{sch.busRegistrationNumber}</div>
                        <div className="text-[10px] text-slate-500">{sch.busModel || sch.busId}</div>
                      </div>
                    ) : (
                      <span className="text-slate-500 italic">No bus assigned</span>
                    )}
                  </div>

                  {/* Driver */}
                  <div className="flex items-center space-x-2 bg-slate-950/50 border border-slate-800 rounded-xl px-3 py-1.5 text-xs">
                    <User className="w-3.5 h-3.5 text-purple-400 shrink-0" />
                    {sch.driverName ? (
                      <div>
                        <div className="font-semibold text-white">{sch.driverName}</div>
                        <div className="text-[10px] text-slate-500">{sch.driverNumber}</div>
                      </div>
                    ) : (
                      <span className="text-slate-500 italic">No driver assigned</span>
                    )}
                  </div>
                </div>

                {/* Status & Actions */}
                <div className="flex items-center justify-between md:justify-end space-x-2 border-t md:border-t-0 pt-2 md:pt-0 border-slate-800">
                  {/* Status Dropdown */}
                  <select
                    value={sch.status}
                    onChange={(e) => handleStatusChange(sch.id, e.target.value)}
                    className={`text-xs font-bold rounded-xl px-2.5 py-1.5 border focus:outline-none cursor-pointer transition ${getStatusBadge(
                      sch.status
                    )}`}
                  >
                    <option value="Scheduled" className="bg-slate-900 text-sky-300">Scheduled</option>
                    <option value="Active" className="bg-slate-900 text-emerald-300">Active</option>
                    <option value="Completed" className="bg-slate-900 text-slate-300">Completed</option>
                    <option value="Delayed" className="bg-slate-900 text-amber-300">Delayed</option>
                    <option value="Cancelled" className="bg-slate-900 text-rose-300">Cancelled</option>
                  </select>

                  {/* Edit */}
                  <button
                    onClick={() => openEditModal(sch)}
                    className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 transition"
                    title="Edit schedule"
                  >
                    <Edit2 className="w-4 h-4" />
                  </button>

                  {/* Delete */}
                  <button
                    onClick={() => openDeleteModal(sch)}
                    className="p-1.5 rounded-lg text-slate-400 hover:text-rose-400 hover:bg-rose-950/40 transition"
                    title="Delete schedule"
                  >
                    <Trash2 className="w-4 h-4" />
                  </button>
                </div>
              </div>
            );
          })}
        </div>
      )}

      {/* ===================================================================== */}
      {/* CREATE / EDIT SCHEDULE MODAL                                          */}
      {/* ===================================================================== */}
      {isModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/80 backdrop-blur-sm animate-fade-in">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl w-full max-w-xl overflow-hidden shadow-2xl animate-scale-in">
            {/* Header */}
            <div className="flex items-center justify-between px-6 py-4 border-b border-slate-800">
              <div className="flex items-center space-x-2.5">
                <div className="w-8 h-8 rounded-lg bg-amber-500/20 text-amber-400 flex items-center justify-center">
                  <Calendar className="w-4 h-4" />
                </div>
                <h2 className="font-bold text-white text-base">
                  {modalMode === 'create' ? 'Create Scheduled Trip' : `Edit Trip Schedule #${selectedScheduleId}`}
                </h2>
              </div>
              <button
                onClick={() => setIsModalOpen(false)}
                className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 transition"
              >
                <X className="w-4 h-4" />
              </button>
            </div>

            {/* Form */}
            <form onSubmit={handleSubmit} className="p-6 space-y-4">
              {/* Route Selection */}
              <div>
                <label className="block text-xs font-medium text-slate-300 mb-1">
                  Transit Route Corridor <span className="text-rose-400">*</span>
                </label>
                <select
                  value={formData.routeId}
                  onChange={(e) => handleRouteChange(e.target.value)}
                  className={`w-full bg-slate-950 border rounded-xl px-3 py-2 text-sm text-white focus:outline-none transition ${
                    formErrors.routeId ? 'border-rose-500' : 'border-slate-800 focus:border-amber-500'
                  }`}
                >
                  <option value="">Select a corridor route...</option>
                  {options.routes.map((r) => (
                    <option key={r.routeId} value={r.routeId}>
                      Route {r.routeNumber}: {r.origin} ↔ {r.destination} (~{r.estimatedDurationMin} mins)
                    </option>
                  ))}
                </select>
                {formErrors.routeId && (
                  <p className="text-[11px] text-rose-400 mt-1">{formErrors.routeId}</p>
                )}
              </div>

              {/* Direction & Trip Type */}
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium text-slate-300 mb-1">Direction</label>
                  <select
                    value={formData.direction}
                    onChange={(e) => setFormData({ ...formData, direction: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-sm text-white focus:outline-none focus:border-amber-500"
                  >
                    <option value="Outbound">Outbound (Origin → Destination)</option>
                    <option value="Inbound">Inbound (Destination → Origin)</option>
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-medium text-slate-300 mb-1">Trip Service Type</label>
                  <select
                    value={formData.tripType}
                    onChange={(e) => setFormData({ ...formData, tripType: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-sm text-white focus:outline-none focus:border-amber-500"
                  >
                    <option value="Regular">Regular Service</option>
                    <option value="Morning Peak">Morning Peak</option>
                    <option value="Evening Peak">Evening Peak</option>
                    <option value="Express">Highway / Express</option>
                    <option value="LateNight">Late Night Service</option>
                  </select>
                </div>
              </div>

              {/* Timing */}
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium text-slate-300 mb-1">
                    Departure Time <span className="text-rose-400">*</span>
                  </label>
                  <input
                    type="time"
                    value={formData.departureTime}
                    onChange={(e) => handleDepartureTimeChange(e.target.value)}
                    className={`w-full bg-slate-950 border rounded-xl px-3 py-2 text-sm text-white focus:outline-none transition ${
                      formErrors.departureTime ? 'border-rose-500' : 'border-slate-800 focus:border-amber-500'
                    }`}
                  />
                  {formErrors.departureTime && (
                    <p className="text-[11px] text-rose-400 mt-1">{formErrors.departureTime}</p>
                  )}
                </div>

                <div>
                  <label className="block text-xs font-medium text-slate-300 mb-1">
                    Expected Arrival Time <span className="text-slate-500 text-[10px]">(Auto-calculated)</span>
                  </label>
                  <input
                    type="time"
                    value={formData.arrivalTime}
                    onChange={(e) => setFormData({ ...formData, arrivalTime: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-sm text-white focus:outline-none focus:border-amber-500"
                  />
                </div>
              </div>

              {/* Bus & Driver Allocation */}
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium text-slate-300 mb-1">
                    Assign Fleet Bus <span className="text-slate-500 text-[10px]">(Optional)</span>
                  </label>
                  <select
                    value={formData.busId}
                    onChange={(e) => setFormData({ ...formData, busId: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-sm text-white focus:outline-none focus:border-amber-500"
                  >
                    <option value="">Unassigned (Open Dispatch)</option>
                    {options.buses.map((b) => (
                      <option key={b.busId} value={b.busId}>
                        {b.registrationNumber} {b.model ? `(${b.model})` : ''}
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-medium text-slate-300 mb-1">
                    Assign Driver <span className="text-slate-500 text-[10px]">(Optional)</span>
                  </label>
                  <select
                    value={formData.driverId}
                    onChange={(e) => setFormData({ ...formData, driverId: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-sm text-white focus:outline-none focus:border-amber-500"
                  >
                    <option value="">Unassigned (Roster)</option>
                    {options.drivers.map((d) => (
                      <option key={d.driverId} value={d.driverId}>
                        {d.fullName} ({d.driverNumber})
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              {/* Operating Days of Week */}
              <div>
                <label className="block text-xs font-medium text-slate-300 mb-1">Operating Days</label>
                <div className="flex items-center space-x-2">
                  <input
                    type="text"
                    value={formData.daysOfWeek}
                    onChange={(e) => setFormData({ ...formData, daysOfWeek: e.target.value })}
                    placeholder="e.g. Daily, Weekdays, or Mon,Tue,Wed,Thu,Fri"
                    className="flex-1 bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-sm text-white focus:outline-none focus:border-amber-500"
                  />
                  <button
                    type="button"
                    onClick={() => setFormData({ ...formData, daysOfWeek: 'Daily' })}
                    className="px-2.5 py-2 bg-slate-800 hover:bg-slate-700 text-[11px] font-semibold text-slate-300 rounded-xl transition"
                  >
                    Daily
                  </button>
                  <button
                    type="button"
                    onClick={() => setFormData({ ...formData, daysOfWeek: 'Monday,Tuesday,Wednesday,Thursday,Friday' })}
                    className="px-2.5 py-2 bg-slate-800 hover:bg-slate-700 text-[11px] font-semibold text-slate-300 rounded-xl transition"
                  >
                    Weekdays
                  </button>
                  <button
                    type="button"
                    onClick={() => setFormData({ ...formData, daysOfWeek: 'Saturday,Sunday' })}
                    className="px-2.5 py-2 bg-slate-800 hover:bg-slate-700 text-[11px] font-semibold text-slate-300 rounded-xl transition"
                  >
                    Weekends
                  </button>
                </div>
              </div>

              {/* Modal Actions */}
              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setIsModalOpen(false)}
                  className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 font-medium text-xs transition"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={actionLoading}
                  className="px-5 py-2 rounded-xl bg-amber-500 hover:bg-amber-400 text-slate-950 font-bold text-xs flex items-center space-x-1.5 shadow-lg shadow-amber-500/20 disabled:opacity-50 transition"
                >
                  {actionLoading ? (
                    <RefreshCw className="w-3.5 h-3.5 animate-spin" />
                  ) : (
                    <Check className="w-3.5 h-3.5 text-slate-950" />
                  )}
                  <span>{modalMode === 'create' ? 'Create Schedule' : 'Save Changes'}</span>
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* DELETE CONFIRMATION MODAL                                             */}
      {/* ===================================================================== */}
      {isDeleteModalOpen && scheduleToDelete && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/80 backdrop-blur-sm animate-fade-in">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl w-full max-w-md p-6 shadow-2xl animate-scale-in">
            <div className="w-12 h-12 rounded-2xl bg-rose-500/10 border border-rose-500/20 text-rose-400 flex items-center justify-center mb-4">
              <Trash2 className="w-6 h-6" />
            </div>

            <h3 className="text-lg font-bold text-white mb-2">Delete Scheduled Trip?</h3>
            <p className="text-xs text-slate-400 leading-relaxed mb-4">
              Are you sure you want to remove the{' '}
              <span className="text-white font-medium">
                {scheduleToDelete.departureTime} departure on Route {scheduleToDelete.routeNumber}
              </span>{' '}
              ({scheduleToDelete.origin} ↔ {scheduleToDelete.destination})? This action cannot be undone.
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
                onClick={confirmDelete}
                disabled={actionLoading}
                className="px-5 py-2 rounded-xl bg-rose-600 hover:bg-rose-500 text-white font-bold text-xs flex items-center space-x-1.5 shadow-lg shadow-rose-600/20 disabled:opacity-50 transition"
              >
                {actionLoading ? <RefreshCw className="w-3.5 h-3.5 animate-spin" /> : null}
                <span>Delete Trip</span>
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

