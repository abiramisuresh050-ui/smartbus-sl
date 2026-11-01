import React, { useState, useEffect, useMemo } from 'react';
import busService from '../../services/busService';
import {
  Bus,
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
  Route,
  Users,
  ShieldCheck,
  Gauge,
  MapPin,
  SlidersHorizontal,
  ChevronRight,
} from 'lucide-react';

export default function AdminBusesPage() {
  const [buses, setBuses] = useState([]);
  const [routes, setRoutes] = useState([]);
  const [loading, setLoading] = useState(true);
  const [actionLoading, setActionLoading] = useState(false);
  const [searchQuery, setSearchQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState('all'); // 'all', 'active', 'inactive'
  const [routeFilter, setRouteFilter] = useState('all');
  const [feedback, setFeedback] = useState({ type: null, message: null });

  // Modal states
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [modalMode, setModalMode] = useState('create'); // 'create' | 'edit'
  const [selectedBusId, setSelectedBusId] = useState(null);

  // Form state
  const initialFormData = {
    busId: '',
    registrationNumber: '',
    model: '',
    capacity: 54,
    currentRouteId: '',
    isActive: true,
  };
  const [formData, setFormData] = useState(initialFormData);
  const [formErrors, setFormErrors] = useState({});

  // Delete modal state
  const [isDeleteModalOpen, setIsDeleteModalOpen] = useState(false);
  const [busToDelete, setBusToDelete] = useState(null);

  // Auto-dismiss feedback after 4 seconds
  useEffect(() => {
    if (feedback.message) {
      const timer = setTimeout(() => {
        setFeedback({ type: null, message: null });
      }, 4000);
      return () => clearTimeout(timer);
    }
  }, [feedback]);

  // Fetch buses & routes
  const fetchData = async () => {
    setLoading(true);
    try {
      const [busesData, routesData] = await Promise.all([
        busService.getBuses(),
        busService.getAvailableRoutes(),
      ]);
      setBuses(busesData);
      setRoutes(routesData);
    } catch (err) {
      console.error('Failed to load fleet buses data:', err);
      setFeedback({
        type: 'error',
        message: 'Could not fetch fleet buses. Please verify your connection.',
      });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchData();
  }, []);

  // Filtered list
  const filteredBuses = useMemo(() => {
    return buses.filter((b) => {
      // 1. Status filter
      if (statusFilter === 'active' && !b.isActive) return false;
      if (statusFilter === 'inactive' && b.isActive) return false;

      // 2. Route filter
      if (routeFilter !== 'all' && b.currentRouteId !== routeFilter) return false;

      // 3. Search query
      if (searchQuery.trim()) {
        const query = searchQuery.toLowerCase().trim();
        const matchesId = b.busId?.toLowerCase().includes(query);
        const matchesReg = b.registrationNumber?.toLowerCase().includes(query);
        const matchesModel = b.model?.toLowerCase().includes(query);
        const matchesRoute = b.currentRouteNumber?.toLowerCase().includes(query) ||
                             b.currentRouteName?.toLowerCase().includes(query);
        const matchesDriver = b.assignedDriverNames?.some((d) => d.toLowerCase().includes(query));

        if (!matchesId && !matchesReg && !matchesModel && !matchesRoute && !matchesDriver) {
          return false;
        }
      }

      return true;
    });
  }, [buses, statusFilter, routeFilter, searchQuery]);

  // Stats calculation
  const totalFleetCount = buses.length;
  const activeFleetCount = buses.filter((b) => b.isActive).length;
  const totalSeatingCapacity = buses.reduce((acc, b) => acc + (b.capacity || 0), 0);
  const assignedRoutesCount = new Set(buses.filter((b) => b.currentRouteId).map((b) => b.currentRouteId)).size;

  // Form Validation
  const validateForm = () => {
    const errors = {};

    if (modalMode === 'create') {
      if (!formData.busId.trim()) {
        errors.busId = 'Bus Identifier is required (e.g. BUS-750-03).';
      } else if (formData.busId.trim().length < 3) {
        errors.busId = 'Identifier must be at least 3 characters.';
      }
    }

    if (!formData.registrationNumber.trim()) {
      errors.registrationNumber = 'Registration number is required (e.g. ND-5510).';
    }

    const cap = parseInt(formData.capacity, 10);
    if (isNaN(cap) || cap < 1 || cap > 120) {
      errors.capacity = 'Capacity must be between 1 and 120 seats.';
    }

    setFormErrors(errors);
    return Object.keys(errors).length === 0;
  };

  // Open Create Modal
  const handleOpenCreateModal = () => {
    setModalMode('create');
    setSelectedBusId(null);
    setFormData({
      busId: `BUS-750-0${buses.length + 1}`,
      registrationNumber: '',
      model: 'Ashok Leyland Viking',
      capacity: 54,
      currentRouteId: routes.length > 0 ? routes[0].routeId : '',
      isActive: true,
    });
    setFormErrors({});
    setIsModalOpen(true);
  };

  // Open Edit Modal
  const handleOpenEditModal = (bus) => {
    setModalMode('edit');
    setSelectedBusId(bus.busId);
    setFormData({
      busId: bus.busId,
      registrationNumber: bus.registrationNumber,
      model: bus.model || '',
      capacity: bus.capacity,
      currentRouteId: bus.currentRouteId || '',
      isActive: bus.isActive,
    });
    setFormErrors({});
    setIsModalOpen(true);
  };

  // Submit Create or Edit
  const handleSubmitForm = async (e) => {
    e.preventDefault();
    if (!validateForm()) return;

    setActionLoading(true);

    try {
      if (modalMode === 'create') {
        const payload = {
          busId: formData.busId.trim().toUpperCase(),
          registrationNumber: formData.registrationNumber.trim().toUpperCase(),
          model: formData.model.trim() || null,
          capacity: parseInt(formData.capacity, 10),
          currentRouteId: formData.currentRouteId || null,
          isActive: formData.isActive,
        };

        const created = await busService.createBus(payload);
        setBuses((prev) => [...prev, created]);
        setFeedback({
          type: 'success',
          message: `Bus '${created.busId}' (${created.registrationNumber}) registered successfully.`,
        });
      } else {
        const payload = {
          registrationNumber: formData.registrationNumber.trim().toUpperCase(),
          model: formData.model.trim() || null,
          capacity: parseInt(formData.capacity, 10),
          currentRouteId: formData.currentRouteId || null,
          isActive: formData.isActive,
        };

        const updated = await busService.updateBus(selectedBusId, payload);
        setBuses((prev) =>
          prev.map((b) => (b.busId === selectedBusId ? updated : b))
        );
        setFeedback({
          type: 'success',
          message: `Bus '${updated.busId}' details updated successfully.`,
        });
      }
      setIsModalOpen(false);
    } catch (err) {
      console.error('Form submission failed:', err);
      const serverMsg =
        err.response?.data?.message || 'Operation failed. Please verify vehicle fields.';
      setFeedback({ type: 'error', message: serverMsg });
    } finally {
      setActionLoading(false);
    }
  };

  // Toggle Active Status
  const handleToggleStatus = async (bus) => {
    try {
      const result = await busService.toggleStatus(bus.busId);
      setBuses((prev) =>
        prev.map((b) => (b.busId === bus.busId ? { ...b, isActive: result.isActive } : b))
      );
      setFeedback({
        type: 'success',
        message: result.message || `Status updated for ${bus.busId}.`,
      });
    } catch (err) {
      console.error('Status toggle failed:', err);
      setFeedback({
        type: 'error',
        message: 'Could not toggle bus status.',
      });
    }
  };

  // Delete Bus
  const handleConfirmDelete = async () => {
    if (!busToDelete) return;
    setActionLoading(true);
    try {
      await busService.deleteBus(busToDelete.busId);
      setBuses((prev) => prev.filter((b) => b.busId !== busToDelete.busId));
      setFeedback({
        type: 'success',
        message: `Bus '${busToDelete.busId}' was removed from the fleet.`,
      });
      setIsDeleteModalOpen(false);
      setBusToDelete(null);
    } catch (err) {
      console.error('Delete failed:', err);
      const serverMsg =
        err.response?.data?.message || 'Failed to remove bus from fleet.';
      setFeedback({ type: 'error', message: serverMsg });
    } finally {
      setActionLoading(false);
    }
  };

  return (
    <div className="space-y-6 max-w-7xl mx-auto font-sans">
      {/* Top Banner & Header */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 p-6 rounded-2xl bg-gradient-to-r from-slate-900 via-slate-900 to-emerald-950/40 border border-slate-800 shadow-xl">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-emerald-500/10 text-emerald-400 text-xs font-semibold border border-emerald-500/20 mb-3">
            <Bus className="w-3.5 h-3.5" />
            <span>SmartBus SL Fleet Registry</span>
          </div>
          <h1 className="text-2xl md:text-3xl font-extrabold text-white tracking-tight">
            Fleet Bus Management
          </h1>
          <p className="text-sm text-slate-400 mt-1">
            Register, configure, and assign transit buses across public corridors.
          </p>
        </div>

        <div className="flex items-center space-x-3">
          <button
            onClick={fetchData}
            disabled={loading}
            className="p-2.5 rounded-xl bg-slate-800 hover:bg-slate-700/80 text-slate-300 border border-slate-700 transition-all cursor-pointer disabled:opacity-50"
            title="Refresh Fleet"
          >
            <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
          </button>
          <button
            onClick={handleOpenCreateModal}
            className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-xl font-bold text-xs text-slate-950 bg-gradient-to-r from-emerald-400 to-teal-400 hover:from-emerald-300 hover:to-teal-300 shadow-lg shadow-emerald-500/20 transition-all cursor-pointer"
          >
            <Plus className="w-4 h-4" />
            <span>Register New Bus</span>
          </button>
        </div>
      </div>

      {/* Global Feedback Banner */}
      {feedback.message && (
        <div
          className={`p-4 rounded-2xl border flex items-center justify-between transition-all animate-fadeIn ${
            feedback.type === 'success'
              ? 'bg-emerald-500/10 border-emerald-500/30 text-emerald-300'
              : 'bg-rose-500/10 border-rose-500/30 text-rose-300'
          }`}
        >
          <div className="flex items-center space-x-3">
            {feedback.type === 'success' ? (
              <CheckCircle2 className="w-5 h-5 shrink-0 text-emerald-400" />
            ) : (
              <AlertCircle className="w-5 h-5 shrink-0 text-rose-400" />
            )}
            <span className="text-sm font-medium">{feedback.message}</span>
          </div>
          <button
            onClick={() => setFeedback({ type: null, message: null })}
            className="p-1 text-slate-400 hover:text-white cursor-pointer"
          >
            <X className="w-4 h-4" />
          </button>
        </div>
      )}

      {/* Metric Stat Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Total Fleet</span>
            <div className="p-2 rounded-xl bg-emerald-500/15 text-emerald-400">
              <Bus className="w-5 h-5" />
            </div>
          </div>
          <div className="text-3xl font-black text-white font-mono">{totalFleetCount}</div>
          <div className="mt-2 text-xs text-slate-400">Registered Transit Buses</div>
        </div>

        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Active in Service</span>
            <div className="p-2 rounded-xl bg-teal-500/15 text-teal-400">
              <CheckCircle2 className="w-5 h-5" />
            </div>
          </div>
          <div className="text-3xl font-black text-emerald-400 font-mono">{activeFleetCount}</div>
          <div className="mt-2 text-xs text-emerald-400 font-medium">
            {totalFleetCount > 0
              ? `${Math.round((activeFleetCount / totalFleetCount) * 100)}% Fleet Availability`
              : '0% Available'}
          </div>
        </div>

        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Total Capacity</span>
            <div className="p-2 rounded-xl bg-cyan-500/15 text-cyan-400">
              <Users className="w-5 h-5" />
            </div>
          </div>
          <div className="text-3xl font-black text-white font-mono">{totalSeatingCapacity}</div>
          <div className="mt-2 text-xs text-slate-400">Passenger Seating Capacity</div>
        </div>

        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Active Corridors</span>
            <div className="p-2 rounded-xl bg-amber-500/15 text-amber-400">
              <Route className="w-5 h-5" />
            </div>
          </div>
          <div className="text-3xl font-black text-white font-mono">{assignedRoutesCount}</div>
          <div className="mt-2 text-xs text-amber-400 font-medium">
            Corridors Operating
          </div>
        </div>
      </div>

      {/* Search & Filter Toolbar */}
      <div className="p-4 rounded-2xl bg-slate-900/90 border border-slate-800 flex flex-col md:flex-row md:items-center justify-between gap-4">
        {/* Search Input */}
        <div className="relative flex-1">
          <div className="absolute inset-y-0 left-0 pl-3.5 flex items-center pointer-events-none text-slate-500">
            <Search className="w-4 h-4" />
          </div>
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Search by Bus ID (BUS-750-01), plate (ND-4521), model, or driver..."
            className="w-full pl-10 pr-4 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-slate-100 placeholder-slate-500 focus:outline-none focus:ring-2 focus:ring-emerald-500"
          />
        </div>

        {/* Filters */}
        <div className="flex flex-wrap items-center gap-3">
          {/* Status Filter */}
          <div className="flex items-center bg-slate-950 p-1 rounded-xl border border-slate-800">
            <button
              onClick={() => setStatusFilter('all')}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                statusFilter === 'all'
                  ? 'bg-slate-800 text-white shadow-sm'
                  : 'text-slate-400 hover:text-white'
              }`}
            >
              All ({buses.length})
            </button>
            <button
              onClick={() => setStatusFilter('active')}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                statusFilter === 'active'
                  ? 'bg-emerald-500/20 text-emerald-300 shadow-sm'
                  : 'text-slate-400 hover:text-white'
              }`}
            >
              Active ({activeFleetCount})
            </button>
            <button
              onClick={() => setStatusFilter('inactive')}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                statusFilter === 'inactive'
                  ? 'bg-rose-500/20 text-rose-300 shadow-sm'
                  : 'text-slate-400 hover:text-white'
              }`}
            >
              Inactive ({totalFleetCount - activeFleetCount})
            </button>
          </div>

          {/* Route Corridor Filter */}
          <select
            value={routeFilter}
            onChange={(e) => setRouteFilter(e.target.value)}
            className="px-3 py-2 rounded-xl bg-slate-950 border border-slate-800 text-xs text-slate-300 font-medium focus:outline-none focus:ring-2 focus:ring-emerald-500"
          >
            <option value="all">All Transit Corridors</option>
            {routes.map((r) => (
              <option key={r.routeId} value={r.routeId}>
                Route {r.routeNumber} ({r.origin} ↔ {r.destination})
              </option>
            ))}
          </select>
        </div>
      </div>

      {/* Fleet Listing Table */}
      <div className="rounded-2xl bg-slate-900/80 border border-slate-800 shadow-xl overflow-hidden">
        {loading ? (
          <div className="py-20 text-center">
            <div className="w-10 h-10 border-4 border-emerald-500 border-t-transparent rounded-full animate-spin mx-auto"></div>
            <p className="mt-4 text-xs text-slate-400 font-medium">Loading fleet vehicles...</p>
          </div>
        ) : filteredBuses.length === 0 ? (
          <div className="py-16 text-center">
            <Bus className="w-12 h-12 text-slate-600 mx-auto mb-3" />
            <h3 className="text-base font-bold text-white">No Transit Buses Found</h3>
            <p className="text-xs text-slate-400 mt-1 max-w-sm mx-auto">
              {searchQuery || statusFilter !== 'all' || routeFilter !== 'all'
                ? 'Try adjusting your search criteria or active filters.'
                : 'Get started by registering the first transit bus in the fleet.'}
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-950/60 text-slate-400 uppercase tracking-wider font-semibold border-b border-slate-800">
                <tr>
                  <th className="py-4 px-6">Vehicle ID</th>
                  <th className="py-4 px-6">License Plate</th>
                  <th className="py-4 px-6">Model</th>
                  <th className="py-4 px-6">Capacity</th>
                  <th className="py-4 px-6">Corridor Route</th>
                  <th className="py-4 px-6">Assigned Crew</th>
                  <th className="py-4 px-6">Status</th>
                  <th className="py-4 px-6 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800/60 font-medium text-slate-300">
                {filteredBuses.map((bus) => (
                  <tr key={bus.busId} className="hover:bg-slate-800/30 transition-colors">
                    {/* Identifier */}
                    <td className="py-4 px-6">
                      <div className="flex items-center space-x-3">
                        <div
                          className={`w-8 h-8 rounded-lg flex items-center justify-center font-bold ${
                            bus.isActive
                              ? 'bg-emerald-500/15 text-emerald-400 border border-emerald-500/30'
                              : 'bg-slate-800 text-slate-500'
                          }`}
                        >
                          <Bus className="w-4 h-4" />
                        </div>
                        <div>
                          <span className="font-bold text-white font-mono block text-sm">
                            {bus.busId}
                          </span>
                          <span className="text-[10px] text-slate-500">
                            Registered {new Date(bus.createdAtUtc).toLocaleDateString()}
                          </span>
                        </div>
                      </div>
                    </td>

                    {/* Registration Plate Number (Sri Lanka License Badge) */}
                    <td className="py-4 px-6">
                      <span className="inline-flex items-center px-2.5 py-1 rounded-lg text-xs font-mono font-bold bg-slate-950 text-slate-200 border border-slate-700 tracking-wider">
                        {bus.registrationNumber}
                      </span>
                    </td>

                    {/* Model */}
                    <td className="py-4 px-6 text-slate-200">
                      {bus.model || <span className="text-slate-500 italic">Not specified</span>}
                    </td>

                    {/* Capacity */}
                    <td className="py-4 px-6 font-mono font-semibold text-white">
                      {bus.capacity} Seats
                    </td>

                    {/* Assigned Corridor Route */}
                    <td className="py-4 px-6">
                      {bus.currentRouteNumber ? (
                        <div className="space-y-0.5">
                          <span className="inline-flex items-center space-x-1 px-2 py-0.5 rounded-full text-[10px] font-bold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20">
                            <Route className="w-3 h-3" />
                            <span>Route {bus.currentRouteNumber}</span>
                          </span>
                          <span className="block text-[11px] text-slate-400 truncate max-w-[160px]">
                            {bus.currentRouteName}
                          </span>
                        </div>
                      ) : (
                        <span className="text-slate-500 text-xs italic">Unassigned (Depot)</span>
                      )}
                    </td>

                    {/* Assigned Drivers */}
                    <td className="py-4 px-6">
                      {bus.assignedDriversCount > 0 ? (
                        <div className="space-y-0.5">
                          <span className="text-xs font-bold text-white flex items-center space-x-1">
                            <Users className="w-3 h-3 text-emerald-400" />
                            <span>{bus.assignedDriverNames.join(', ')}</span>
                          </span>
                          <span className="text-[10px] text-slate-400">
                            {bus.assignedDriversCount} driver{bus.assignedDriversCount > 1 ? 's' : ''} assigned
                          </span>
                        </div>
                      ) : (
                        <span className="text-slate-500 text-xs italic">No driver assigned</span>
                      )}
                    </td>

                    {/* Status Toggle */}
                    <td className="py-4 px-6">
                      <button
                        onClick={() => handleToggleStatus(bus)}
                        className={`inline-flex items-center space-x-1.5 px-3 py-1 rounded-full text-xs font-bold transition-all cursor-pointer border ${
                          bus.isActive
                            ? 'bg-emerald-500/10 text-emerald-400 border-emerald-500/30 hover:bg-emerald-500/20'
                            : 'bg-rose-500/10 text-rose-400 border-rose-500/30 hover:bg-rose-500/20'
                        }`}
                      >
                        <span
                          className={`w-1.5 h-1.5 rounded-full ${
                            bus.isActive ? 'bg-emerald-400 animate-pulse' : 'bg-rose-400'
                          }`}
                        />
                        <span>{bus.isActive ? 'Active in Service' : 'Decommissioned'}</span>
                      </button>
                    </td>

                    {/* Actions */}
                    <td className="py-4 px-6 text-right">
                      <div className="inline-flex items-center space-x-2">
                        <button
                          onClick={() => handleOpenEditModal(bus)}
                          className="p-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-300 hover:text-white transition-colors cursor-pointer"
                          title="Edit Vehicle"
                        >
                          <Edit2 className="w-3.5 h-3.5" />
                        </button>
                        <button
                          onClick={() => {
                            setBusToDelete(bus);
                            setIsDeleteModalOpen(true);
                          }}
                          className="p-1.5 rounded-lg bg-slate-800 hover:bg-rose-500/20 text-slate-400 hover:text-rose-400 transition-colors cursor-pointer"
                          title="Remove from Fleet"
                        >
                          <Trash2 className="w-3.5 h-3.5" />
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* =================================================================== */}
      {/* Create / Edit Modal                                                 */}
      {/* =================================================================== */}
      {isModalOpen && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl max-w-lg w-full p-6 sm:p-8 shadow-2xl relative animate-fadeIn">
            {/* Modal Header */}
            <div className="flex items-center justify-between pb-4 border-b border-slate-800 mb-6">
              <div className="flex items-center space-x-3">
                <div className="w-10 h-10 rounded-xl bg-emerald-500/15 text-emerald-400 flex items-center justify-center">
                  <Bus className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="text-lg font-bold text-white">
                    {modalMode === 'create' ? 'Register New Transit Bus' : `Edit Bus ${formData.busId}`}
                  </h3>
                  <p className="text-xs text-slate-400">
                    {modalMode === 'create'
                      ? 'Add a verified transit unit to the SmartBus SL fleet'
                      : 'Update registration, seating capacity, or corridor route'}
                  </p>
                </div>
              </div>
              <button
                onClick={() => setIsModalOpen(false)}
                className="text-slate-500 hover:text-white transition-colors"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {/* Form */}
            <form onSubmit={handleSubmitForm} className="space-y-4">
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                {/* Bus ID */}
                <div>
                  <label className="block text-xs font-semibold text-slate-300 uppercase tracking-wider mb-1.5">
                    Bus Identifier <span className="text-emerald-400">*</span>
                  </label>
                  <input
                    type="text"
                    disabled={modalMode === 'edit'}
                    value={formData.busId}
                    onChange={(e) => setFormData({ ...formData, busId: e.target.value.toUpperCase() })}
                    placeholder="e.g. BUS-750-03"
                    className="w-full px-3 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white font-mono focus:outline-none focus:ring-2 focus:ring-emerald-500 disabled:opacity-50"
                  />
                  {formErrors.busId && (
                    <p className="text-xs text-rose-400 mt-1">{formErrors.busId}</p>
                  )}
                </div>

                {/* License Plate Number */}
                <div>
                  <label className="block text-xs font-semibold text-slate-300 uppercase tracking-wider mb-1.5">
                    Registration Plate <span className="text-emerald-400">*</span>
                  </label>
                  <input
                    type="text"
                    value={formData.registrationNumber}
                    onChange={(e) =>
                      setFormData({ ...formData, registrationNumber: e.target.value.toUpperCase() })
                    }
                    placeholder="e.g. ND-5510"
                    className="w-full px-3 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white font-mono focus:outline-none focus:ring-2 focus:ring-emerald-500"
                  />
                  {formErrors.registrationNumber && (
                    <p className="text-xs text-rose-400 mt-1">{formErrors.registrationNumber}</p>
                  )}
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                {/* Vehicle Model */}
                <div>
                  <label className="block text-xs font-semibold text-slate-300 uppercase tracking-wider mb-1.5">
                    Bus Model / Manufacturer
                  </label>
                  <input
                    type="text"
                    value={formData.model}
                    onChange={(e) => setFormData({ ...formData, model: e.target.value })}
                    placeholder="e.g. Ashok Leyland Viking"
                    className="w-full px-3 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white focus:outline-none focus:ring-2 focus:ring-emerald-500"
                  />
                </div>

                {/* Seating Capacity */}
                <div>
                  <label className="block text-xs font-semibold text-slate-300 uppercase tracking-wider mb-1.5">
                    Passenger Capacity <span className="text-emerald-400">*</span>
                  </label>
                  <input
                    type="number"
                    min="1"
                    max="120"
                    value={formData.capacity}
                    onChange={(e) => setFormData({ ...formData, capacity: e.target.value })}
                    className="w-full px-3 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white font-mono focus:outline-none focus:ring-2 focus:ring-emerald-500"
                  />
                  {formErrors.capacity && (
                    <p className="text-xs text-rose-400 mt-1">{formErrors.capacity}</p>
                  )}
                </div>
              </div>

              {/* Corridor Route Assignment */}
              <div>
                <label className="block text-xs font-semibold text-slate-300 uppercase tracking-wider mb-1.5">
                  Assigned Transit Corridor
                </label>
                <select
                  value={formData.currentRouteId}
                  onChange={(e) => setFormData({ ...formData, currentRouteId: e.target.value })}
                  className="w-full px-3 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white focus:outline-none focus:ring-2 focus:ring-emerald-500"
                >
                  <option value="">-- No Route Assigned (Depot Standby) --</option>
                  {routes.map((r) => (
                    <option key={r.routeId} value={r.routeId}>
                      Route {r.routeNumber}: {r.origin} ↔ {r.destination}
                    </option>
                  ))}
                </select>
                <p className="text-[11px] text-slate-500 mt-1">
                  Corridor where this bus broadcasts real-time GPS & crowd density telemetry.
                </p>
              </div>

              {/* Active Toggle Checkbox */}
              <div className="pt-2">
                <label className="flex items-center space-x-3 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={formData.isActive}
                    onChange={(e) => setFormData({ ...formData, isActive: e.target.checked })}
                    className="w-4 h-4 rounded text-emerald-500 focus:ring-emerald-500 border-slate-700 bg-slate-950"
                  />
                  <span className="text-xs text-slate-300 font-medium">
                    Vehicle is active and certified for revenue transit service
                  </span>
                </label>
              </div>

              {/* Action Buttons */}
              <div className="pt-4 border-t border-slate-800 flex items-center justify-end space-x-3">
                <button
                  type="button"
                  onClick={() => setIsModalOpen(false)}
                  className="px-4 py-2.5 rounded-xl text-xs font-semibold text-slate-400 hover:text-white bg-slate-800 border border-slate-700"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={actionLoading}
                  className="px-5 py-2.5 rounded-xl text-xs font-bold text-slate-950 bg-gradient-to-r from-emerald-400 to-teal-400 hover:from-emerald-300 hover:to-teal-300 shadow-md shadow-emerald-500/20 disabled:opacity-50 cursor-pointer"
                >
                  {actionLoading
                    ? 'Saving...'
                    : modalMode === 'create'
                    ? 'Register Bus'
                    : 'Save Changes'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* =================================================================== */}
      {/* Delete Confirmation Modal                                           */}
      {/* =================================================================== */}
      {isDeleteModalOpen && busToDelete && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl max-w-md w-full p-6 shadow-2xl animate-fadeIn">
            <div className="w-12 h-12 rounded-2xl bg-rose-500/10 text-rose-400 flex items-center justify-center mx-auto mb-4 border border-rose-500/20">
              <Trash2 className="w-6 h-6" />
            </div>

            <h3 className="text-base font-bold text-white text-center">
              Remove Bus {busToDelete.busId}?
            </h3>
            <p className="text-xs text-slate-400 text-center mt-2 leading-relaxed">
              Are you sure you want to remove <strong className="text-white">{busToDelete.registrationNumber}</strong> from the fleet? Any assigned drivers will be safely unassigned.
            </p>

            <div className="mt-6 flex items-center justify-center space-x-3">
              <button
                type="button"
                onClick={() => {
                  setIsDeleteModalOpen(false);
                  setBusToDelete(null);
                }}
                className="px-4 py-2.5 rounded-xl text-xs font-semibold text-slate-400 hover:text-white bg-slate-800 border border-slate-700 cursor-pointer"
              >
                Cancel
              </button>
              <button
                type="button"
                disabled={actionLoading}
                onClick={handleConfirmDelete}
                className="px-5 py-2.5 rounded-xl text-xs font-bold text-white bg-rose-600 hover:bg-rose-500 shadow-lg shadow-rose-600/20 disabled:opacity-50 cursor-pointer"
              >
                {actionLoading ? 'Removing...' : 'Confirm Remove'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

