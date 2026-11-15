import React, { useState, useEffect, useCallback } from 'react';
import incidentService from '../../services/incidentService';
import routeService from '../../services/routeService';
import busService from '../../services/busService';
import {
  AlertTriangle,
  ShieldAlert,
  Flame,
  Radio,
  Plus,
  RefreshCw,
  Clock,
  CheckCircle2,
  X,
  Search,
  Filter,
  MapPin,
  Bus,
  User,
  ExternalLink,
  Trash2,
  Edit,
  Send,
  Sliders,
  ChevronRight,
  Megaphone,
} from 'lucide-react';

export default function AdminIncidentsPage() {
  const [incidents, setIncidents] = useState([]);
  const [routes, setRoutes] = useState([]);
  const [buses, setBuses] = useState([]);

  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [statusFilter, setStatusFilter] = useState('Active');
  const [severityFilter, setSeverityFilter] = useState('all');
  const [selectedRouteFilter, setSelectedRouteFilter] = useState('');
  const [searchQuery, setSearchQuery] = useState('');

  // Modals
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [showResolveModal, setShowResolveModal] = useState(false);
  const [selectedIncident, setSelectedIncident] = useState(null);
  const [resolutionNotes, setResolutionNotes] = useState('');
  const [actionLoading, setActionLoading] = useState(false);
  const [feedback, setFeedback] = useState(null);

  // Form State
  const [formData, setFormData] = useState({
    title: '',
    description: '',
    incidentType: 'Breakdown',
    severity: 'Medium',
    affectedRouteId: '',
    affectedBusId: '',
    expectedDelayMinutes: 15,
    isPublicBroadcast: false,
    broadcastHeadline: '',
  });

  const fetchIncidents = useCallback(async (isRefresh = false) => {
    if (isRefresh) setRefreshing(true);
    else setLoading(true);

    try {
      const params = {};
      if (statusFilter && statusFilter !== 'all') params.status = statusFilter;
      if (severityFilter && severityFilter !== 'all') params.severity = severityFilter;
      if (selectedRouteFilter) params.routeId = selectedRouteFilter;

      const data = await incidentService.getIncidents(params);
      setIncidents(data || []);
    } catch (err) {
      console.error('Failed to load incidents:', err);
      setFeedback({ type: 'error', message: 'Failed to fetch transit incidents.' });
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, [statusFilter, severityFilter, selectedRouteFilter]);

  useEffect(() => {
    fetchIncidents();
  }, [fetchIncidents]);

  useEffect(() => {
    // Load routes & buses for form dropdowns
    Promise.all([
      routeService.getRoutes().catch(() => []),
      busService.getBuses().catch(() => []),
    ]).then(([routesData, busesData]) => {
      setRoutes(routesData || []);
      setBuses(busesData || []);
    });
  }, []);

  const handleCreateSubmit = async (e) => {
    e.preventDefault();
    setActionLoading(true);
    try {
      await incidentService.createIncident({
        ...formData,
        expectedDelayMinutes: Number(formData.expectedDelayMinutes) || null,
        affectedRouteId: formData.affectedRouteId || null,
        affectedBusId: formData.affectedBusId || null,
        broadcastHeadline: formData.isPublicBroadcast
          ? formData.broadcastHeadline || formData.title
          : null,
      });

      setFeedback({ type: 'success', message: 'Incident logged & dispatched successfully!' });
      setShowCreateModal(false);
      setFormData({
        title: '',
        description: '',
        incidentType: 'Breakdown',
        severity: 'Medium',
        affectedRouteId: '',
        affectedBusId: '',
        expectedDelayMinutes: 15,
        isPublicBroadcast: false,
        broadcastHeadline: '',
      });
      fetchIncidents(true);
    } catch (err) {
      console.error('Failed to create incident:', err);
      setFeedback({ type: 'error', message: 'Could not log incident.' });
    } finally {
      setActionLoading(false);
    }
  };

  const handleResolveSubmit = async (e) => {
    e.preventDefault();
    if (!selectedIncident) return;
    setActionLoading(true);

    try {
      await incidentService.updateIncident(selectedIncident.incidentId, {
        status: 'Resolved',
        resolutionNotes,
      });

      setFeedback({ type: 'success', message: `Incident ${selectedIncident.incidentId} marked as Resolved.` });
      setShowResolveModal(false);
      setSelectedIncident(null);
      setResolutionNotes('');
      fetchIncidents(true);
    } catch (err) {
      console.error('Failed to resolve incident:', err);
      setFeedback({ type: 'error', message: 'Could not update incident status.' });
    } finally {
      setActionLoading(false);
    }
  };

  const handleDelete = async (incidentId) => {
    if (!window.confirm(`Delete incident record ${incidentId}?`)) return;

    try {
      await incidentService.deleteIncident(incidentId);
      setFeedback({ type: 'success', message: 'Incident record removed.' });
      fetchIncidents(true);
    } catch (err) {
      console.error('Failed to delete incident:', err);
      setFeedback({ type: 'error', message: 'Could not delete incident.' });
    }
  };

  // Find active SOS/Emergency incidents
  const emergencyIncidents = incidents.filter(
    (i) => (i.severity === 'Critical' || i.incidentType === 'Emergency') && i.status === 'Active'
  );

  // Filtered view
  const filteredList = incidents.filter((i) => {
    if (searchQuery.trim()) {
      const q = searchQuery.toLowerCase().trim();
      const matchTitle = i.title?.toLowerCase().includes(q);
      const matchDesc = i.description?.toLowerCase().includes(q);
      const matchId = i.incidentId?.toLowerCase().includes(q);
      const matchBus = i.affectedBusRegistration?.toLowerCase().includes(q);
      const matchRoute = i.affectedRouteNumber?.toLowerCase().includes(q);
      if (!matchTitle && !matchDesc && !matchId && !matchBus && !matchRoute) return false;
    }
    return true;
  });

  const getSeverityBadge = (severity) => {
    const s = (severity || 'Medium').toLowerCase();
    if (s === 'critical') {
      return (
        <span className="px-2.5 py-1 rounded-full text-xs font-black bg-rose-500/20 text-rose-400 border border-rose-500/40 flex items-center gap-1.5 animate-pulse">
          <span className="w-2 h-2 rounded-full bg-rose-500" />
          Critical
        </span>
      );
    }
    if (s === 'high') {
      return (
        <span className="px-2.5 py-1 rounded-full text-xs font-bold bg-amber-500/20 text-amber-400 border border-amber-500/40">
          High
        </span>
      );
    }
    if (s === 'low') {
      return (
        <span className="px-2.5 py-1 rounded-full text-xs font-medium bg-slate-800 text-slate-300 border border-slate-700">
          Low
        </span>
      );
    }
    return (
      <span className="px-2.5 py-1 rounded-full text-xs font-semibold bg-cyan-500/15 text-cyan-400 border border-cyan-500/30">
        Medium
      </span>
    );
  };

  const getStatusBadge = (status) => {
    const st = (status || 'Active').toLowerCase();
    if (st === 'resolved') {
      return (
        <span className="px-2.5 py-1 rounded-full text-xs font-semibold bg-emerald-500/15 text-emerald-400 border border-emerald-500/30">
          Resolved
        </span>
      );
    }
    if (st === 'investigating') {
      return (
        <span className="px-2.5 py-1 rounded-full text-xs font-semibold bg-amber-500/15 text-amber-400 border border-amber-500/30">
          Investigating
        </span>
      );
    }
    return (
      <span className="px-2.5 py-1 rounded-full text-xs font-bold bg-indigo-500/15 text-indigo-400 border border-indigo-500/30 flex items-center gap-1">
        <span className="w-1.5 h-1.5 rounded-full bg-indigo-400 animate-ping" />
        Active
      </span>
    );
  };

  return (
    <div className="space-y-6 max-w-7xl mx-auto pb-12 font-sans">
      {/* Top Header Banner */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 p-6 rounded-2xl bg-gradient-to-r from-slate-900 via-slate-900 to-rose-950/40 border border-slate-800 shadow-xl">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-rose-500/10 text-rose-400 text-xs font-semibold border border-rose-500/20 mb-3">
            <Radio className="w-3.5 h-3.5 text-rose-400 animate-pulse" />
            <span>Transit Emergency & Operations Hub</span>
          </div>
          <h1 className="text-2xl md:text-3xl font-extrabold text-white flex items-center gap-3">
            <AlertTriangle className="w-8 h-8 text-rose-400" />
            Service Alerts & Incident Dispatch
          </h1>
          <p className="text-sm text-slate-400 mt-1 max-w-2xl">
            Real-time monitoring of fleet breakdowns, roadwork delays, detours, and driver emergency SOS distress signals with instant public commuter advisory broadcasting.
          </p>
        </div>

        <div className="flex items-center gap-3 self-start md:self-center">
          <button
            onClick={() => setShowCreateModal(true)}
            className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-xl bg-gradient-to-r from-rose-600 to-rose-500 hover:from-rose-500 hover:to-rose-400 text-xs font-bold text-white shadow-lg shadow-rose-600/30 transition-all cursor-pointer"
          >
            <Plus className="w-4 h-4" />
            <span>Log Incident / Broadcast</span>
          </button>

          <button
            onClick={() => fetchIncidents(true)}
            disabled={refreshing || loading}
            className="inline-flex items-center space-x-2 px-3.5 py-2.5 rounded-xl bg-slate-800 hover:bg-slate-700/80 text-xs font-semibold text-slate-200 border border-slate-700 transition-all cursor-pointer disabled:opacity-50"
          >
            <RefreshCw className={`w-4 h-4 ${refreshing ? 'animate-spin text-rose-400' : ''}`} />
          </button>
        </div>
      </div>

      {/* Critical Emergency SOS Beacon Banner */}
      {emergencyIncidents.length > 0 && (
        <div className="p-4 sm:p-5 rounded-2xl bg-gradient-to-r from-rose-950 via-rose-900 to-slate-900 border-2 border-rose-500 shadow-2xl animate-pulse space-y-3">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-3">
              <div className="p-2.5 rounded-xl bg-rose-500 text-slate-950 font-black">
                <ShieldAlert className="w-6 h-6 animate-bounce" />
              </div>
              <div>
                <h3 className="text-base font-black text-white uppercase tracking-wider">
                  🚨 ACTIVE EMERGENCY SOS DISTRESS SIGNAL DETECTED
                </h3>
                <p className="text-xs text-rose-200">
                  {emergencyIncidents.length} driver panic signal(s) require immediate dispatch coordination
                </p>
              </div>
            </div>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-3 pt-2">
            {emergencyIncidents.map((sos) => (
              <div
                key={sos.incidentId}
                className="p-3.5 rounded-xl bg-slate-950/80 border border-rose-500/60 flex flex-col justify-between gap-2 text-xs"
              >
                <div>
                  <div className="font-bold text-white text-sm">{sos.title}</div>
                  <p className="text-slate-300 mt-1">{sos.description}</p>
                  <div className="text-[11px] text-rose-300 mt-2 flex flex-wrap gap-2">
                    {sos.affectedBusRegistration && <span>Bus: <strong>{sos.affectedBusRegistration}</strong></span>}
                    {sos.reportedByDriverName && <span>Driver: <strong>{sos.reportedByDriverName}</strong></span>}
                    {sos.latitude && <span>GPS: <strong>{sos.latitude}, {sos.longitude}</strong></span>}
                  </div>
                </div>

                <div className="pt-2 flex items-center justify-between border-t border-rose-900/50">
                  <span className="text-[10px] text-slate-400">
                    {new Date(sos.reportedAtUtc).toLocaleTimeString()}
                  </span>
                  <button
                    onClick={() => {
                      setSelectedIncident(sos);
                      setShowResolveModal(true);
                    }}
                    className="px-3 py-1 bg-emerald-600 hover:bg-emerald-500 text-white rounded-lg font-bold text-xs shadow-sm cursor-pointer"
                  >
                    Resolve Emergency
                  </button>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* KPI Stats Header */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div className="p-4 rounded-xl bg-slate-900 border border-slate-800 shadow-sm">
          <span className="text-xs text-slate-400 uppercase tracking-wider font-semibold">Active Incidents</span>
          <div className="mt-2 text-2xl font-bold text-white">
            {incidents.filter((i) => i.status === 'Active').length}
          </div>
          <p className="text-xs text-slate-500 mt-0.5">Currently being addressed</p>
        </div>

        <div className="p-4 rounded-xl bg-slate-900 border border-slate-800 shadow-sm">
          <span className="text-xs text-rose-400 uppercase tracking-wider font-semibold">Critical / Emergencies</span>
          <div className="mt-2 text-2xl font-bold text-rose-400">
            {incidents.filter((i) => i.severity === 'Critical').length}
          </div>
          <p className="text-xs text-slate-500 mt-0.5">Priority dispatch</p>
        </div>

        <div className="p-4 rounded-xl bg-slate-900 border border-slate-800 shadow-sm">
          <span className="text-xs text-amber-400 uppercase tracking-wider font-semibold">Public Advisories</span>
          <div className="mt-2 text-2xl font-bold text-amber-300">
            {incidents.filter((i) => i.isPublicBroadcast && i.status === 'Active').length}
          </div>
          <p className="text-xs text-slate-500 mt-0.5">Live on passenger app</p>
        </div>

        <div className="p-4 rounded-xl bg-slate-900 border border-slate-800 shadow-sm">
          <span className="text-xs text-emerald-400 uppercase tracking-wider font-semibold">Resolved Today</span>
          <div className="mt-2 text-2xl font-bold text-emerald-400">
            {incidents.filter((i) => i.status === 'Resolved').length}
          </div>
          <p className="text-xs text-slate-500 mt-0.5">Cleared & archived</p>
        </div>
      </div>

      {/* Filter and Search Bar */}
      <div className="flex flex-wrap items-center justify-between gap-3 p-4 rounded-2xl bg-slate-900 border border-slate-800">
        <div className="flex flex-wrap items-center gap-2">
          {['Active', 'all', 'Investigating', 'Resolved'].map((st) => (
            <button
              key={st}
              onClick={() => setStatusFilter(st)}
              className={`px-3 py-1.5 rounded-xl text-xs font-semibold transition cursor-pointer ${
                statusFilter === st
                  ? 'bg-rose-600 text-white shadow-md shadow-rose-600/30'
                  : 'bg-slate-950 text-slate-400 hover:text-white border border-slate-800'
              }`}
            >
              {st === 'all' ? 'All Incidents' : st}
            </button>
          ))}
        </div>

        <div className="flex flex-wrap items-center gap-3 text-xs">
          {/* Severity filter */}
          <select
            value={severityFilter}
            onChange={(e) => setSeverityFilter(e.target.value)}
            className="bg-slate-950 border border-slate-700 text-slate-200 rounded-lg px-2.5 py-1.5 focus:outline-none focus:ring-1 focus:ring-rose-500"
          >
            <option value="all">All Severities</option>
            <option value="Critical">Critical</option>
            <option value="High">High</option>
            <option value="Medium">Medium</option>
            <option value="Low">Low</option>
          </select>

          {/* Route filter */}
          <select
            value={selectedRouteFilter}
            onChange={(e) => setSelectedRouteFilter(e.target.value)}
            className="bg-slate-950 border border-slate-700 text-slate-200 rounded-lg px-2.5 py-1.5 focus:outline-none focus:ring-1 focus:ring-rose-500"
          >
            <option value="">All Corridors</option>
            {routes.map((r) => (
              <option key={r.routeId || r.id} value={r.routeId || r.id}>
                Route {r.routeNumber}
              </option>
            ))}
          </select>

          {/* Keyword Search */}
          <div className="relative">
            <Search className="w-3.5 h-3.5 text-slate-400 absolute left-2.5 top-2.5" />
            <input
              type="text"
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              placeholder="Search incidents..."
              className="pl-8 pr-3 py-1.5 bg-slate-950 border border-slate-700 rounded-lg text-slate-200 text-xs focus:outline-none focus:ring-1 focus:ring-rose-500 w-44"
            />
          </div>
        </div>
      </div>

      {feedback && (
        <div
          className={`p-3.5 rounded-xl border text-xs flex items-center justify-between ${
            feedback.type === 'success'
              ? 'bg-emerald-950/60 border-emerald-800 text-emerald-300'
              : 'bg-rose-950/60 border-rose-800 text-rose-300'
          }`}
        >
          <span>{feedback.message}</span>
          <button onClick={() => setFeedback(null)} className="text-slate-400 hover:text-white">
            ×
          </button>
        </div>
      )}

      {/* Incidents Roster Table */}
      <div className="p-5 rounded-2xl bg-slate-900 border border-slate-800 shadow-md space-y-4">
        <h3 className="text-sm font-bold text-white flex items-center gap-2">
          <AlertTriangle className="w-4 h-4 text-rose-400" />
          Transit Incidents & Disruption Logs ({filteredList.length})
        </h3>

        <div className="overflow-x-auto rounded-xl border border-slate-800">
          <table className="w-full text-left text-xs">
            <thead className="bg-slate-950/80 text-slate-400 uppercase tracking-wider border-b border-slate-800 font-semibold">
              <tr>
                <th className="py-3 px-4">Incident</th>
                <th className="py-3 px-4">Severity / Type</th>
                <th className="py-3 px-4">Corridor & Fleet</th>
                <th className="py-3 px-4">Public Broadcast</th>
                <th className="py-3 px-4">Reported At</th>
                <th className="py-3 px-4">Status</th>
                <th className="py-3 px-4 text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800/60">
              {filteredList.length === 0 ? (
                <tr>
                  <td colSpan="7" className="py-8 text-center text-slate-500">
                    No transit incidents matching your active filters.
                  </td>
                </tr>
              ) : (
                filteredList.map((inc) => (
                  <tr key={inc.incidentId} className="hover:bg-slate-800/40 transition-colors">
                    <td className="py-3.5 px-4 max-w-xs">
                      <div className="font-bold text-white">{inc.title}</div>
                      <p className="text-[11px] text-slate-400 line-clamp-1 mt-0.5">{inc.description}</p>
                      <span className="text-[10px] text-slate-500 font-mono">#{inc.incidentId}</span>
                    </td>

                    <td className="py-3.5 px-4 space-y-1">
                      <div>{getSeverityBadge(inc.severity)}</div>
                      <span className="inline-block text-[10px] text-slate-400 uppercase font-semibold">
                        {inc.incidentType}
                      </span>
                    </td>

                    <td className="py-3.5 px-4 space-y-0.5">
                      {inc.affectedRouteNumber ? (
                        <div className="font-semibold text-slate-200">
                          Route {inc.affectedRouteNumber}
                        </div>
                      ) : (
                        <span className="text-slate-500">All Routes</span>
                      )}
                      {inc.affectedBusRegistration && (
                        <div className="text-[11px] text-slate-400 font-mono">
                          Bus: {inc.affectedBusRegistration}
                        </div>
                      )}
                      {inc.expectedDelayMinutes && (
                        <span className="inline-flex items-center gap-1 text-[10px] text-amber-400 font-medium">
                          <Clock className="w-2.5 h-2.5" /> ~{inc.expectedDelayMinutes}m delay
                        </span>
                      )}
                    </td>

                    <td className="py-3.5 px-4">
                      {inc.isPublicBroadcast ? (
                        <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-[10px] font-bold bg-amber-500/15 text-amber-400 border border-amber-500/30">
                          <Megaphone className="w-3 h-3" /> Live Alert
                        </span>
                      ) : (
                        <span className="text-slate-500 text-[11px]">Internal Only</span>
                      )}
                    </td>

                    <td className="py-3.5 px-4 text-slate-400 text-[11px]">
                      {new Date(inc.reportedAtUtc).toLocaleString(undefined, {
                        month: 'short',
                        day: 'numeric',
                        hour: '2-digit',
                        minute: '2-digit',
                      })}
                    </td>

                    <td className="py-3.5 px-4">{getStatusBadge(inc.status)}</td>

                    <td className="py-3.5 px-4 text-right space-x-1.5 whitespace-nowrap">
                      {inc.status !== 'Resolved' && (
                        <button
                          onClick={() => {
                            setSelectedIncident(inc);
                            setShowResolveModal(true);
                          }}
                          className="px-2.5 py-1 bg-emerald-600/20 hover:bg-emerald-600 text-emerald-400 hover:text-white border border-emerald-500/30 rounded-lg text-xs font-semibold transition cursor-pointer"
                        >
                          Resolve
                        </button>
                      )}

                      <button
                        onClick={() => handleDelete(inc.incidentId)}
                        className="p-1 rounded-lg bg-slate-800 hover:bg-rose-950/40 text-slate-400 hover:text-rose-400 transition cursor-pointer"
                        title="Delete incident"
                      >
                        <Trash2 className="w-3.5 h-3.5" />
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* ============================================================== */}
      {/* MODAL: LOG NEW INCIDENT / PUBLIC BROADCAST                      */}
      {/* ============================================================== */}
      {showCreateModal && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl max-w-lg w-full p-6 space-y-4 shadow-2xl animate-fade-in max-h-[90vh] overflow-y-auto font-sans">
            <div className="flex items-center justify-between border-b border-slate-800 pb-3">
              <h3 className="text-base font-bold text-white flex items-center gap-2">
                <AlertTriangle className="w-5 h-5 text-rose-400" />
                Log Incident / Dispatch Broadcast
              </h3>
              <button
                onClick={() => setShowCreateModal(false)}
                className="text-slate-400 hover:text-white p-1"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleCreateSubmit} className="space-y-4 text-xs">
              <div>
                <label className="block text-slate-300 font-semibold mb-1">Incident Title *</label>
                <input
                  type="text"
                  required
                  value={formData.title}
                  onChange={(e) => setFormData({ ...formData, title: e.target.value })}
                  placeholder="e.g. Rajagiriya Bridge Maintenance Delay"
                  className="w-full bg-slate-950 border border-slate-700 rounded-xl px-3 py-2 text-white text-xs focus:outline-none focus:ring-1 focus:ring-rose-500"
                />
              </div>

              <div>
                <label className="block text-slate-300 font-semibold mb-1">Detailed Description *</label>
                <textarea
                  required
                  rows="3"
                  value={formData.description}
                  onChange={(e) => setFormData({ ...formData, description: e.target.value })}
                  placeholder="Describe operational breakdown, congestion cause, or emergency instructions..."
                  className="w-full bg-slate-950 border border-slate-700 rounded-xl p-3 text-white text-xs focus:outline-none focus:ring-1 focus:ring-rose-500"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-300 font-semibold mb-1">Incident Type</label>
                  <select
                    value={formData.incidentType}
                    onChange={(e) => setFormData({ ...formData, incidentType: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-700 rounded-xl px-3 py-2 text-white text-xs focus:outline-none focus:ring-1 focus:ring-rose-500"
                  >
                    <option value="Breakdown">Breakdown</option>
                    <option value="Accident">Accident</option>
                    <option value="Detour">Detour / Route Change</option>
                    <option value="SevereWeather">Severe Weather / Rain</option>
                    <option value="RoadWork">Road Construction</option>
                    <option value="CrowdSpike">Heavy Passenger Surge</option>
                    <option value="Emergency">Emergency SOS</option>
                  </select>
                </div>

                <div>
                  <label className="block text-slate-300 font-semibold mb-1">Severity Level</label>
                  <select
                    value={formData.severity}
                    onChange={(e) => setFormData({ ...formData, severity: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-700 rounded-xl px-3 py-2 text-white text-xs focus:outline-none focus:ring-1 focus:ring-rose-500"
                  >
                    <option value="Low">Low</option>
                    <option value="Medium">Medium</option>
                    <option value="High">High</option>
                    <option value="Critical">Critical (Emergency)</option>
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-300 font-semibold mb-1">Affected Route</label>
                  <select
                    value={formData.affectedRouteId}
                    onChange={(e) => setFormData({ ...formData, affectedRouteId: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-700 rounded-xl px-3 py-2 text-white text-xs focus:outline-none focus:ring-1 focus:ring-rose-500"
                  >
                    <option value="">General Network (All)</option>
                    {routes.map((r) => (
                      <option key={r.routeId || r.id} value={r.routeId || r.id}>
                        Route {r.routeNumber} ({r.origin} → {r.destination})
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block text-slate-300 font-semibold mb-1">Affected Bus</label>
                  <select
                    value={formData.affectedBusId}
                    onChange={(e) => setFormData({ ...formData, affectedBusId: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-700 rounded-xl px-3 py-2 text-white text-xs focus:outline-none focus:ring-1 focus:ring-rose-500"
                  >
                    <option value="">None / Multiple</option>
                    {buses.map((b) => (
                      <option key={b.busId || b.id} value={b.busId || b.id}>
                        {b.registrationNumber} ({b.model})
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-slate-300 font-semibold mb-1">Expected Delay (Minutes)</label>
                <input
                  type="number"
                  min="0"
                  max="180"
                  value={formData.expectedDelayMinutes}
                  onChange={(e) => setFormData({ ...formData, expectedDelayMinutes: e.target.value })}
                  className="w-full bg-slate-950 border border-slate-700 rounded-xl px-3 py-2 text-white text-xs focus:outline-none focus:ring-1 focus:ring-rose-500"
                />
              </div>

              {/* Public Commuter Broadcast Checkbox */}
              <div className="p-3 rounded-xl bg-slate-950/80 border border-slate-800 space-y-2">
                <label className="flex items-center gap-2 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={formData.isPublicBroadcast}
                    onChange={(e) => setFormData({ ...formData, isPublicBroadcast: e.target.checked })}
                    className="rounded bg-slate-900 border-slate-700 text-rose-500 focus:ring-0"
                  />
                  <span className="font-bold text-white text-xs flex items-center gap-1.5">
                    <Megaphone className="w-3.5 h-3.5 text-amber-400" />
                    Broadcast Public Notice to Passenger App
                  </span>
                </label>

                {formData.isPublicBroadcast && (
                  <div>
                    <label className="block text-[11px] text-slate-400 mb-1">Commuter Headline Notice</label>
                    <input
                      type="text"
                      value={formData.broadcastHeadline}
                      onChange={(e) => setFormData({ ...formData, broadcastHeadline: e.target.value })}
                      placeholder="e.g. Route 750: 15-min delay near Rajagiriya due to road maintenance."
                      className="w-full bg-slate-900 border border-slate-700 rounded-lg px-2.5 py-1.5 text-white text-xs focus:outline-none focus:ring-1 focus:ring-rose-500"
                    />
                  </div>
                )}
              </div>

              <div className="pt-3 flex items-center justify-end gap-2 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setShowCreateModal(false)}
                  className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 font-semibold cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={actionLoading}
                  className="px-4 py-2 rounded-xl bg-rose-600 hover:bg-rose-500 text-white font-bold shadow-lg shadow-rose-600/30 cursor-pointer disabled:opacity-50"
                >
                  {actionLoading ? 'Logging...' : 'Dispatch Incident'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* ============================================================== */}
      {/* MODAL: RESOLVE INCIDENT                                        */}
      {/* ============================================================== */}
      {showResolveModal && selectedIncident && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl max-w-md w-full p-6 space-y-4 shadow-2xl animate-fade-in font-sans">
            <div className="flex items-center justify-between border-b border-slate-800 pb-3">
              <h3 className="text-base font-bold text-white flex items-center gap-2">
                <CheckCircle2 className="w-5 h-5 text-emerald-400" />
                Resolve Incident #{selectedIncident.incidentId}
              </h3>
              <button
                onClick={() => setShowResolveModal(false)}
                className="text-slate-400 hover:text-white p-1"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleResolveSubmit} className="space-y-4 text-xs">
              <div className="p-3 rounded-xl bg-slate-950 border border-slate-800">
                <h4 className="font-bold text-white">{selectedIncident.title}</h4>
                <p className="text-slate-400 mt-0.5">{selectedIncident.description}</p>
              </div>

              <div>
                <label className="block text-slate-300 font-semibold mb-1">
                  Resolution Notes & Actions Taken *
                </label>
                <textarea
                  required
                  rows="3"
                  value={resolutionNotes}
                  onChange={(e) => setResolutionNotes(e.target.value)}
                  placeholder="e.g. Mechanic dispatched, tyre replaced, bus resumed regular schedule..."
                  className="w-full bg-slate-950 border border-slate-700 rounded-xl p-3 text-white text-xs focus:outline-none focus:ring-1 focus:ring-emerald-500"
                />
              </div>

              <div className="pt-3 flex items-center justify-end gap-2 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setShowResolveModal(false)}
                  className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 font-semibold cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={actionLoading}
                  className="px-4 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-500 text-white font-bold shadow-lg shadow-emerald-600/30 cursor-pointer disabled:opacity-50"
                >
                  {actionLoading ? 'Updating...' : 'Mark as Resolved'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

