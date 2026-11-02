import React, { useState, useEffect, useCallback } from 'react';
import { rosterService } from '../../services/rosterService';
import driverService from '../../services/driverService';
import busService from '../../services/busService';
import routeService from '../../services/routeService';
import {
  CalendarCheck,
  Clock,
  UserCheck,
  CheckCircle2,
  AlertCircle,
  Users,
  Bus,
  Route,
  Plus,
  RefreshCw,
  Search,
  Filter,
  Trash2,
  Calendar,
  Sparkles,
  ChevronLeft,
  ChevronRight,
  X,
  FileSpreadsheet,
  AlertTriangle,
  Flame,
  Check,
} from 'lucide-react';

export default function AdminRosterPage() {
  const [selectedDate, setSelectedDate] = useState(new Date().toISOString().split('T')[0]);
  const [roster, setRoster] = useState([]);
  const [stats, setStats] = useState(null);
  const [drivers, setDrivers] = useState([]);
  const [buses, setBuses] = useState([]);
  const [routes, setRoutes] = useState([]);

  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [statusFilter, setStatusFilter] = useState('all');
  const [shiftFilter, setShiftFilter] = useState('all');
  const [searchQuery, setSearchQuery] = useState('');

  // Assign Shift Modal
  const [isAssignModalOpen, setIsAssignModalOpen] = useState(false);
  const [assignForm, setAssignForm] = useState({
    driverId: '',
    date: new Date().toISOString().split('T')[0],
    shiftType: 'MorningShift',
    assignedBusId: '',
    assignedRouteId: '',
    notes: '',
  });
  const [assignSubmitting, setAssignSubmitting] = useState(false);
  const [assignError, setAssignError] = useState('');

  // Bulk Generate Modal
  const [isBulkModalOpen, setIsBulkModalOpen] = useState(false);
  const [bulkForm, setBulkForm] = useState({
    startDate: new Date().toISOString().split('T')[0],
    daysCount: 7,
    overwriteExisting: false,
  });
  const [bulkSubmitting, setBulkSubmitting] = useState(false);
  const [bulkResult, setBulkResult] = useState(null);

  // Toast feedback
  const [feedback, setFeedback] = useState({ type: null, message: null });

  const fetchRosterData = useCallback(async (showFullLoader = true) => {
    if (showFullLoader) setLoading(true);
    else setRefreshing(true);

    try {
      const [rosterData, statsData] = await Promise.all([
        rosterService.getRoster({ date: selectedDate }),
        rosterService.getRosterStats(selectedDate),
      ]);

      setRoster(rosterData);
      setStats(statsData);
    } catch (err) {
      console.error('Failed to load roster:', err);
      setFeedback({ type: 'error', message: 'Failed to load driver roster.' });
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, [selectedDate]);

  const fetchMetadata = async () => {
    try {
      const [driversData, busesData, routesData] = await Promise.all([
        driverService.getAllDrivers().catch(() => []),
        busService.getAllBuses().catch(() => []),
        routeService.getAllRoutes().catch(() => []),
      ]);
      setDrivers(driversData);
      setBuses(busesData);
      setRoutes(routesData);
    } catch (err) {
      console.warn('Metadata fetch error:', err);
    }
  };

  useEffect(() => {
    fetchMetadata();
  }, []);

  useEffect(() => {
    fetchRosterData(true);
  }, [fetchRosterData]);

  const handlePrevDay = () => {
    const cur = new Date(selectedDate);
    cur.setDate(cur.getDate() - 1);
    setSelectedDate(cur.toISOString().split('T')[0]);
  };

  const handleNextDay = () => {
    const cur = new Date(selectedDate);
    cur.setDate(cur.getDate() + 1);
    setSelectedDate(cur.toISOString().split('T')[0]);
  };

  const handleToday = () => {
    setSelectedDate(new Date().toISOString().split('T')[0]);
  };

  const handleAssignShift = async (e) => {
    e.preventDefault();
    if (!assignForm.driverId) {
      setAssignError('Please select a driver.');
      return;
    }

    setAssignSubmitting(true);
    setAssignError('');
    try {
      await rosterService.assignShift({
        driverId: parseInt(assignForm.driverId, 10),
        date: assignForm.date,
        shiftType: assignForm.shiftType,
        assignedBusId: assignForm.assignedBusId || null,
        assignedRouteId: assignForm.assignedRouteId || null,
        notes: assignForm.notes || null,
      });

      setFeedback({ type: 'success', message: 'Driver shift successfully scheduled!' });
      setIsAssignModalOpen(false);
      setAssignForm({
        driverId: '',
        date: selectedDate,
        shiftType: 'MorningShift',
        assignedBusId: '',
        assignedRouteId: '',
        notes: '',
      });
      fetchRosterData(false);
    } catch (err) {
      console.error('Assign shift error:', err);
      setAssignError(err.response?.data?.message || 'Failed to assign shift.');
    } finally {
      setAssignSubmitting(false);
    }
  };

  const handleBulkGenerate = async (e) => {
    e.preventDefault();
    setBulkSubmitting(true);
    try {
      const res = await rosterService.bulkGenerateRoster(bulkForm);
      setBulkResult(res);
      setFeedback({ type: 'success', message: res.message });
      fetchRosterData(false);
    } catch (err) {
      console.error('Bulk generate error:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Failed to generate weekly roster.',
      });
    } finally {
      setBulkSubmitting(false);
    }
  };

  const handleStatusUpdate = async (id, newStatus) => {
    try {
      await rosterService.updateShift(id, { status: newStatus });
      setFeedback({ type: 'success', message: `Shift marked as ${newStatus}.` });
      fetchRosterData(false);
    } catch (err) {
      console.error('Failed to update status:', err);
      setFeedback({ type: 'error', message: 'Failed to update shift status.' });
    }
  };

  const handleDeleteShift = async (id) => {
    if (!window.confirm('Are you sure you want to delete this shift assignment?')) return;
    try {
      await rosterService.deleteShift(id);
      setFeedback({ type: 'success', message: 'Shift assignment deleted.' });
      fetchRosterData(false);
    } catch (err) {
      console.error('Delete shift error:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Failed to delete shift.',
      });
    }
  };

  const filteredRoster = roster.filter((item) => {
    if (statusFilter !== 'all' && item.status.toLowerCase() !== statusFilter.toLowerCase()) {
      return false;
    }
    if (shiftFilter !== 'all' && item.shiftType.toLowerCase() !== shiftFilter.toLowerCase()) {
      return false;
    }
    if (searchQuery) {
      const q = searchQuery.toLowerCase();
      const driverMatch = item.driverName?.toLowerCase().includes(q);
      const licenseMatch = item.licenseNumber?.toLowerCase().includes(q);
      const busMatch = item.assignedBusRegistration?.toLowerCase().includes(q);
      const routeMatch = item.assignedRouteNumber?.toLowerCase().includes(q);
      if (!driverMatch && !licenseMatch && !busMatch && !routeMatch) {
        return false;
      }
    }
    return true;
  });

  const getStatusBadge = (status) => {
    switch (status) {
      case 'ClockedIn':
        return (
          <span className="inline-flex items-center px-2.5 py-1 rounded-full text-xs font-bold bg-emerald-500/20 text-emerald-400 border border-emerald-500/30">
            <span className="w-1.5 h-1.5 rounded-full bg-emerald-400 animate-pulse mr-1.5"></span>
            Clocked In
          </span>
        );
      case 'Completed':
        return (
          <span className="inline-flex items-center px-2.5 py-1 rounded-full text-xs font-bold bg-sky-500/20 text-sky-400 border border-sky-500/30">
            <CheckCircle2 className="w-3 h-3 mr-1 text-sky-400" />
            Completed
          </span>
        );
      case 'Absent':
        return (
          <span className="inline-flex items-center px-2.5 py-1 rounded-full text-xs font-bold bg-rose-500/20 text-rose-400 border border-rose-500/30">
            <AlertCircle className="w-3 h-3 mr-1 text-rose-400" />
            Absent
          </span>
        );
      case 'OnLeave':
        return (
          <span className="inline-flex items-center px-2.5 py-1 rounded-full text-xs font-bold bg-purple-500/20 text-purple-400 border border-purple-500/30">
            On Leave
          </span>
        );
      case 'Scheduled':
      default:
        return (
          <span className="inline-flex items-center px-2.5 py-1 rounded-full text-xs font-bold bg-amber-500/20 text-amber-400 border border-amber-500/30">
            <Clock className="w-3 h-3 mr-1 text-amber-400" />
            Scheduled
          </span>
        );
    }
  };

  const getShiftLabel = (type) => {
    switch (type) {
      case 'MorningShift':
        return { label: 'Morning Shift', time: '06:00 - 14:00', color: 'text-amber-400 bg-amber-500/10 border-amber-500/20' };
      case 'EveningShift':
        return { label: 'Evening Shift', time: '14:00 - 22:00', color: 'text-indigo-400 bg-indigo-500/10 border-indigo-500/20' };
      case 'FullDay':
        return { label: 'Full Day Shift', time: '06:00 - 18:00', color: 'text-emerald-400 bg-emerald-500/10 border-emerald-500/20' };
      case 'NightShift':
        return { label: 'Night Owl Shift', time: '22:00 - 06:00', color: 'text-purple-400 bg-purple-500/10 border-purple-500/20' };
      default:
        return { label: type, time: 'Flexible', color: 'text-slate-400 bg-slate-800 border-slate-700' };
    }
  };

  return (
    <div className="space-y-6 max-w-7xl mx-auto font-sans pb-16">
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

      {/* Header Banner */}
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-5 p-6 rounded-3xl bg-gradient-to-r from-slate-900 via-slate-900 to-indigo-950/40 border border-slate-800 shadow-xl">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-indigo-500/15 text-indigo-300 text-xs font-semibold border border-indigo-500/30 mb-3">
            <CalendarCheck className="w-3.5 h-3.5 mr-1 text-indigo-400" />
            <span>Driver Operations & Shift Logistics</span>
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-white tracking-tight">
            Driver Shift Attendance & Roster
          </h1>
          <p className="text-slate-400 text-sm mt-1">
            Schedule driver shifts, monitor real-time cockpit clock-ins, and track duty compliance & overtime.
          </p>
        </div>

        {/* Date Navigation & Primary Actions */}
        <div className="flex flex-wrap items-center gap-3">
          <div className="flex items-center bg-slate-800/90 border border-slate-700/80 rounded-2xl p-1 shadow-inner">
            <button
              onClick={handlePrevDay}
              className="p-2 text-slate-400 hover:text-white hover:bg-slate-700/50 rounded-xl transition"
              title="Previous Day"
            >
              <ChevronLeft className="w-4 h-4" />
            </button>
            <input
              type="date"
              value={selectedDate}
              onChange={(e) => setSelectedDate(e.target.value)}
              className="bg-transparent text-white text-xs font-bold px-2 py-1 focus:outline-none cursor-pointer"
            />
            <button
              onClick={handleNextDay}
              className="p-2 text-slate-400 hover:text-white hover:bg-slate-700/50 rounded-xl transition"
              title="Next Day"
            >
              <ChevronRight className="w-4 h-4" />
            </button>
            <button
              onClick={handleToday}
              className="px-2.5 py-1 text-xs font-semibold text-indigo-300 hover:text-white hover:bg-indigo-600/30 rounded-xl transition ml-1"
            >
              Today
            </button>
          </div>

          <button
            onClick={() => fetchRosterData(false)}
            disabled={refreshing || loading}
            className="p-2.5 rounded-2xl bg-slate-800 hover:bg-slate-700 text-slate-300 border border-slate-700 transition disabled:opacity-50"
            title="Refresh Roster"
          >
            <RefreshCw className={`w-4 h-4 ${refreshing ? 'animate-spin text-indigo-400' : ''}`} />
          </button>

          <button
            onClick={() => setIsBulkModalOpen(true)}
            className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-2xl bg-slate-800 hover:bg-slate-700 text-slate-200 border border-slate-700 text-xs font-bold transition shadow-sm"
          >
            <Sparkles className="w-4 h-4 text-amber-400" />
            <span>Auto-Generate Roster</span>
          </button>

          <button
            onClick={() => setIsAssignModalOpen(true)}
            className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-2xl bg-indigo-600 hover:bg-indigo-500 text-white text-xs font-bold transition shadow-lg shadow-indigo-600/25"
          >
            <Plus className="w-4 h-4" />
            <span>Assign Shift</span>
          </button>
        </div>
      </div>

      {/* KPI Cards Row */}
      {stats && (
        <div className="grid grid-cols-2 md:grid-cols-5 gap-4">
          <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800/80 shadow-md">
            <div className="flex items-center justify-between text-slate-400 mb-2">
              <span className="text-xs font-bold uppercase tracking-wider">Scheduled Today</span>
              <Calendar className="w-4 h-4 text-indigo-400" />
            </div>
            <div className="text-2xl font-black text-white">{stats.totalScheduledToday}</div>
            <div className="text-xs text-slate-500 mt-1">Total driver slots</div>
          </div>

          <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800/80 shadow-md">
            <div className="flex items-center justify-between text-slate-400 mb-2">
              <span className="text-xs font-bold uppercase tracking-wider">Currently Clocked In</span>
              <span className="flex h-2.5 w-2.5 relative">
                <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-emerald-400 opacity-75"></span>
                <span className="relative inline-flex rounded-full h-2.5 w-2.5 bg-emerald-500"></span>
              </span>
            </div>
            <div className="text-2xl font-black text-emerald-400">{stats.currentlyClockedIn}</div>
            <div className="text-xs text-slate-500 mt-1">Active on the road</div>
          </div>

          <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800/80 shadow-md">
            <div className="flex items-center justify-between text-slate-400 mb-2">
              <span className="text-xs font-bold uppercase tracking-wider">Completed Shifts</span>
              <CheckCircle2 className="w-4 h-4 text-sky-400" />
            </div>
            <div className="text-2xl font-black text-sky-400">{stats.completedToday}</div>
            <div className="text-xs text-slate-500 mt-1">Concluded duties</div>
          </div>

          <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800/80 shadow-md">
            <div className="flex items-center justify-between text-slate-400 mb-2">
              <span className="text-xs font-bold uppercase tracking-wider">Hours & Overtime</span>
              <Clock className="w-4 h-4 text-amber-400" />
            </div>
            <div className="text-2xl font-black text-white">
              {stats.totalHoursWorkedToday} <span className="text-xs text-slate-400 font-normal">hrs</span>
            </div>
            <div className="text-xs text-amber-400/80 mt-1">
              +{stats.totalOvertimeHoursToday}h overtime logged
            </div>
          </div>

          <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800/80 shadow-md col-span-2 md:col-span-1">
            <div className="flex items-center justify-between text-slate-400 mb-2">
              <span className="text-xs font-bold uppercase tracking-wider">Compliance Rate</span>
              <UserCheck className="w-4 h-4 text-emerald-400" />
            </div>
            <div className="text-2xl font-black text-emerald-400">{stats.complianceRatePercent}%</div>
            <div className="text-xs text-slate-500 mt-1">Roster adherence</div>
          </div>
        </div>
      )}

      {/* Filter and Search Controls */}
      <div className="flex flex-col md:flex-row items-center justify-between gap-4 p-4 rounded-2xl bg-slate-900/70 border border-slate-800">
        <div className="relative w-full md:w-80">
          <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-3" />
          <input
            type="text"
            placeholder="Search driver, license, bus or route..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-4 py-2 text-xs text-white placeholder-slate-500 focus:outline-none focus:border-indigo-500"
          />
        </div>

        <div className="flex flex-wrap items-center gap-3 w-full md:w-auto">
          {/* Shift Type Filter */}
          <div className="flex items-center space-x-2 text-xs text-slate-400">
            <Filter className="w-3.5 h-3.5 text-slate-500" />
            <span>Shift:</span>
            <select
              value={shiftFilter}
              onChange={(e) => setShiftFilter(e.target.value)}
              className="bg-slate-950 border border-slate-800 rounded-xl px-3 py-1.5 text-xs text-white focus:outline-none focus:border-indigo-500"
            >
              <option value="all">All Shifts</option>
              <option value="MorningShift">Morning (06:00-14:00)</option>
              <option value="EveningShift">Evening (14:00-22:00)</option>
              <option value="FullDay">Full Day (06:00-18:00)</option>
              <option value="NightShift">Night (22:00-06:00)</option>
            </select>
          </div>

          {/* Status Filter */}
          <div className="flex items-center space-x-2 text-xs text-slate-400">
            <span>Status:</span>
            <select
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              className="bg-slate-950 border border-slate-800 rounded-xl px-3 py-1.5 text-xs text-white focus:outline-none focus:border-indigo-500"
            >
              <option value="all">All Statuses</option>
              <option value="Scheduled">Scheduled</option>
              <option value="ClockedIn">Clocked In</option>
              <option value="Completed">Completed</option>
              <option value="Absent">Absent</option>
              <option value="OnLeave">On Leave</option>
            </select>
          </div>
        </div>
      </div>

      {/* Roster Table */}
      <div className="rounded-3xl bg-slate-900 border border-slate-800 overflow-hidden shadow-xl">
        <div className="px-6 py-4 border-b border-slate-800/80 flex items-center justify-between">
          <div className="flex items-center space-x-3">
            <FileSpreadsheet className="w-5 h-5 text-indigo-400" />
            <h2 className="text-base font-extrabold text-white">
              Daily Duty Roster — {new Date(selectedDate).toLocaleDateString('en-US', { weekday: 'long', year: 'numeric', month: 'short', day: 'numeric' })}
            </h2>
          </div>
          <span className="text-xs text-slate-400 font-mono">
            {filteredRoster.length} assignment{filteredRoster.length === 1 ? '' : 's'}
          </span>
        </div>

        {loading ? (
          <div className="p-16 text-center text-slate-400 space-y-3">
            <RefreshCw className="w-8 h-8 mx-auto animate-spin text-indigo-400" />
            <p className="text-sm">Loading shift roster for {selectedDate}...</p>
          </div>
        ) : filteredRoster.length === 0 ? (
          <div className="p-16 text-center text-slate-500 space-y-4">
            <div className="w-16 h-16 rounded-3xl bg-slate-800/60 flex items-center justify-center mx-auto text-slate-600">
              <CalendarCheck className="w-8 h-8" />
            </div>
            <div>
              <p className="text-base font-bold text-slate-300">No shifts scheduled for this date</p>
              <p className="text-xs text-slate-500 mt-1">
                Click "Assign Shift" to schedule individual drivers or use "Auto-Generate Roster" to plan weekly rotations.
              </p>
            </div>
            <div className="flex items-center justify-center gap-3 pt-2">
              <button
                onClick={() => setIsBulkModalOpen(true)}
                className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-xs font-bold text-slate-200 border border-slate-700"
              >
                Auto-Generate Week
              </button>
              <button
                onClick={() => setIsAssignModalOpen(true)}
                className="px-4 py-2 rounded-xl bg-indigo-600 hover:bg-indigo-500 text-xs font-bold text-white shadow-md shadow-indigo-600/30"
              >
                Assign Individual Shift
              </button>
            </div>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="border-b border-slate-800 text-xs text-slate-400 uppercase tracking-wider bg-slate-950/40">
                  <th className="py-4 px-6 font-bold">Driver</th>
                  <th className="py-4 px-6 font-bold">Shift & Timetable</th>
                  <th className="py-4 px-6 font-bold">Assigned Bus & Corridor</th>
                  <th className="py-4 px-6 font-bold">Clock In / Out</th>
                  <th className="py-4 px-6 font-bold">Duty Hours</th>
                  <th className="py-4 px-6 font-bold">Status</th>
                  <th className="py-4 px-6 font-bold text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800/60 text-xs">
                {filteredRoster.map((item) => {
                  const shiftMeta = getShiftLabel(item.shiftType);
                  return (
                    <tr key={item.Id} className="hover:bg-slate-800/30 transition">
                      {/* Driver Info */}
                      <td className="py-4 px-6">
                        <div className="font-bold text-white text-sm">{item.driverName}</div>
                        <div className="text-slate-400 text-xs flex items-center gap-2 mt-0.5">
                          <span>Lic: <strong className="text-slate-300 font-mono">{item.licenseNumber || 'N/A'}</strong></span>
                          {item.driverContactNumber && <span>• {item.driverContactNumber}</span>}
                        </div>
                      </td>

                      {/* Shift & Time */}
                      <td className="py-4 px-6">
                        <div className={`inline-flex items-center px-2 py-0.5 rounded-lg text-xs font-semibold border ${shiftMeta.color}`}>
                          {shiftMeta.label}
                        </div>
                        <div className="text-slate-400 text-xs mt-1 font-mono">{shiftMeta.time}</div>
                      </td>

                      {/* Bus & Corridor */}
                      <td className="py-4 px-6">
                        <div className="flex items-center space-x-1.5 font-bold text-amber-400">
                          <Bus className="w-3.5 h-3.5 text-amber-400" />
                          <span>{item.assignedBusRegistration || 'No Bus Assigned'}</span>
                        </div>
                        <div className="text-slate-400 text-xs mt-1 flex items-center space-x-1">
                          <Route className="w-3 h-3 text-sky-400" />
                          <span>
                            {item.assignedRouteNumber ? `Route ${item.assignedRouteNumber} (${item.assignedRouteName || ''})` : 'Unassigned Route'}
                          </span>
                        </div>
                      </td>

                      {/* Clock In / Out */}
                      <td className="py-4 px-6 font-mono text-slate-300">
                        <div>
                          In:{' '}
                          {item.clockInAtUtc ? (
                            <span className="text-emerald-400">
                              {new Date(item.clockInAtUtc).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
                            </span>
                          ) : (
                            <span className="text-slate-500">—</span>
                          )}
                        </div>
                        <div className="mt-0.5">
                          Out:{' '}
                          {item.clockOutAtUtc ? (
                            <span className="text-sky-400">
                              {new Date(item.clockOutAtUtc).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
                            </span>
                          ) : (
                            <span className="text-slate-500">—</span>
                          )}
                        </div>
                      </td>

                      {/* Hours & Overtime */}
                      <td className="py-4 px-6">
                        <div className="font-bold text-white">
                          {item.totalHoursWorked ? `${item.totalHoursWorked} hrs` : '—'}
                        </div>
                        {item.overtimeHours > 0 && (
                          <div className="text-amber-400 font-semibold text-[11px] flex items-center gap-1 mt-0.5">
                            <Flame className="w-3 h-3 text-amber-400" />
                            +{item.overtimeHours}h OT
                          </div>
                        )}
                      </td>

                      {/* Status */}
                      <td className="py-4 px-6">{getStatusBadge(item.status)}</td>

                      {/* Actions */}
                      <td className="py-4 px-6 text-right space-x-2">
                        {item.status === 'Scheduled' && (
                          <>
                            <button
                              onClick={() => handleStatusUpdate(item.Id, 'Absent')}
                              className="px-2.5 py-1 rounded-lg bg-rose-500/10 hover:bg-rose-500/20 text-rose-400 text-xs font-semibold border border-rose-500/20 transition"
                              title="Mark Absent"
                            >
                              Absent
                            </button>
                            <button
                              onClick={() => handleDeleteShift(item.Id)}
                              className="p-1.5 rounded-lg bg-slate-800 hover:bg-rose-900/30 text-slate-400 hover:text-rose-400 border border-slate-700 transition"
                              title="Delete Shift Assignment"
                            >
                              <Trash2 className="w-3.5 h-3.5" />
                            </button>
                          </>
                        )}

                        {item.status === 'ClockedIn' && (
                          <button
                            onClick={() => handleStatusUpdate(item.Id, 'Completed')}
                            className="px-2.5 py-1 rounded-lg bg-emerald-500/20 hover:bg-emerald-500/30 text-emerald-400 text-xs font-bold border border-emerald-500/30 transition"
                            title="Force Complete Shift"
                          >
                            Mark Completed
                          </button>
                        )}

                        {item.status === 'Completed' && (
                          <span className="text-slate-500 text-xs font-medium italic">Verified</span>
                        )}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Assign Shift Modal */}
      {isAssignModalOpen && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl w-full max-w-lg p-6 shadow-2xl relative animate-scale-in">
            <div className="flex items-center justify-between pb-4 border-b border-slate-800 mb-5">
              <div className="flex items-center space-x-2.5">
                <div className="w-9 h-9 rounded-xl bg-indigo-500/20 flex items-center justify-center text-indigo-400">
                  <CalendarCheck className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="font-extrabold text-white text-base">Assign Driver Shift</h3>
                  <p className="text-xs text-slate-400">Schedule driver duty slot, vehicle, and corridor</p>
                </div>
              </div>
              <button
                onClick={() => setIsAssignModalOpen(false)}
                className="p-1 rounded-xl hover:bg-slate-800 text-slate-400 hover:text-white"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {assignError && (
              <div className="mb-4 p-3 rounded-xl bg-rose-500/10 border border-rose-500/30 text-rose-400 text-xs flex items-center gap-2">
                <AlertTriangle className="w-4 h-4 shrink-0" />
                <span>{assignError}</span>
              </div>
            )}

            <form onSubmit={handleAssignShift} className="space-y-4 text-xs">
              <div>
                <label className="block text-slate-300 font-bold mb-1.5">Select Driver *</label>
                <select
                  value={assignForm.driverId}
                  onChange={(e) => setAssignForm({ ...assignForm, driverId: e.target.value })}
                  required
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2.5 text-white focus:outline-none focus:border-indigo-500"
                >
                  <option value="">-- Choose active driver --</option>
                  {drivers.map((d) => (
                    <option key={d.id} value={d.id}>
                      {d.fullName} (Badge: {d.driverNumber})
                    </option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div>
                  <label className="block text-slate-300 font-bold mb-1.5">Shift Date *</label>
                  <input
                    type="date"
                    value={assignForm.date}
                    onChange={(e) => setAssignForm({ ...assignForm, date: e.target.value })}
                    required
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-white focus:outline-none focus:border-indigo-500"
                  />
                </div>

                <div>
                  <label className="block text-slate-300 font-bold mb-1.5">Shift Type *</label>
                  <select
                    value={assignForm.shiftType}
                    onChange={(e) => setAssignForm({ ...assignForm, shiftType: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-white focus:outline-none focus:border-indigo-500"
                  >
                    <option value="MorningShift">Morning (06:00 - 14:00)</option>
                    <option value="EveningShift">Evening (14:00 - 22:00)</option>
                    <option value="FullDay">Full Day (06:00 - 18:00)</option>
                    <option value="NightShift">Night Shift (22:00 - 06:00)</option>
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div>
                  <label className="block text-slate-300 font-bold mb-1.5">Assign Bus</label>
                  <select
                    value={assignForm.assignedBusId}
                    onChange={(e) => setAssignForm({ ...assignForm, assignedBusId: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-white focus:outline-none focus:border-indigo-500"
                  >
                    <option value="">-- Auto/Default Bus --</option>
                    {buses.map((b) => (
                      <option key={b.busId} value={b.busId}>
                        {b.registrationNumber} ({b.model || 'Bus'})
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block text-slate-300 font-bold mb-1.5">Assign Route</label>
                  <select
                    value={assignForm.assignedRouteId}
                    onChange={(e) => setAssignForm({ ...assignForm, assignedRouteId: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-white focus:outline-none focus:border-indigo-500"
                  >
                    <option value="">-- Choose Route --</option>
                    {routes.map((r) => (
                      <option key={r.routeId} value={r.routeId}>
                        Route {r.routeNumber}: {r.origin} - {r.destination}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-slate-300 font-bold mb-1.5">Notes / Special Instructions</label>
                <textarea
                  rows="2"
                  placeholder="e.g., Morning peak relief, express commuter schedule..."
                  value={assignForm.notes}
                  onChange={(e) => setAssignForm({ ...assignForm, notes: e.target.value })}
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-white placeholder-slate-500 focus:outline-none focus:border-indigo-500"
                />
              </div>

              <div className="flex items-center justify-end gap-3 pt-3 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setIsAssignModalOpen(false)}
                  className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 font-bold transition"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={assignSubmitting}
                  className="px-5 py-2 rounded-xl bg-indigo-600 hover:bg-indigo-500 text-white font-bold transition shadow-lg shadow-indigo-600/30 disabled:opacity-50"
                >
                  {assignSubmitting ? 'Scheduling...' : 'Confirm Assignment'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Auto-Generate Roster Modal */}
      {isBulkModalOpen && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl w-full max-w-md p-6 shadow-2xl relative animate-scale-in">
            <div className="flex items-center justify-between pb-4 border-b border-slate-800 mb-5">
              <div className="flex items-center space-x-2.5">
                <div className="w-9 h-9 rounded-xl bg-amber-500/20 flex items-center justify-center text-amber-400">
                  <Sparkles className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="font-extrabold text-white text-base">Auto-Generate Fleet Roster</h3>
                  <p className="text-xs text-slate-400">Algorithmic shift balancing across drivers</p>
                </div>
              </div>
              <button
                onClick={() => setIsBulkModalOpen(false)}
                className="p-1 rounded-xl hover:bg-slate-800 text-slate-400 hover:text-white"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleBulkGenerate} className="space-y-4 text-xs">
              <div>
                <label className="block text-slate-300 font-bold mb-1.5">Starting Date</label>
                <input
                  type="date"
                  value={bulkForm.startDate}
                  onChange={(e) => setBulkForm({ ...bulkForm, startDate: e.target.value })}
                  required
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-white focus:outline-none focus:border-indigo-500"
                />
              </div>

              <div>
                <label className="block text-slate-300 font-bold mb-1.5">Schedule Duration</label>
                <select
                  value={bulkForm.daysCount}
                  onChange={(e) => setBulkForm({ ...bulkForm, daysCount: parseInt(e.target.value, 10) })}
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-white focus:outline-none focus:border-indigo-500"
                >
                  <option value={7}>7 Days (Weekly Roster)</option>
                  <option value={14}>14 Days (Bi-weekly Roster)</option>
                </select>
              </div>

              <div className="p-3.5 rounded-2xl bg-slate-950/60 border border-slate-800 space-y-2">
                <div className="flex items-center justify-between">
                  <span className="font-bold text-slate-200">Overwrite Existing Shifts</span>
                  <input
                    type="checkbox"
                    checked={bulkForm.overwriteExisting}
                    onChange={(e) => setBulkForm({ ...bulkForm, overwriteExisting: e.target.checked })}
                    className="w-4 h-4 rounded text-indigo-600 focus:ring-0 focus:outline-none cursor-pointer"
                  />
                </div>
                <p className="text-[11px] text-slate-400">
                  When enabled, existing shifts within the window will be updated. When unchecked, existing assignments are safely preserved.
                </p>
              </div>

              {bulkResult && (
                <div className="p-3.5 rounded-2xl bg-emerald-500/10 border border-emerald-500/30 text-emerald-300 space-y-1">
                  <div className="font-bold flex items-center gap-1.5">
                    <Check className="w-4 h-4 text-emerald-400" />
                    <span>Roster Generation Succeeded</span>
                  </div>
                  <div className="text-[11px] text-emerald-200/90">{bulkResult.message}</div>
                </div>
              )}

              <div className="flex items-center justify-end gap-3 pt-3 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setIsBulkModalOpen(false)}
                  className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 font-bold transition"
                >
                  Close
                </button>
                <button
                  type="submit"
                  disabled={bulkSubmitting}
                  className="px-5 py-2 rounded-xl bg-indigo-600 hover:bg-indigo-500 text-white font-bold transition shadow-lg shadow-indigo-600/30 disabled:opacity-50"
                >
                  {bulkSubmitting ? 'Generating...' : 'Generate Roster'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

