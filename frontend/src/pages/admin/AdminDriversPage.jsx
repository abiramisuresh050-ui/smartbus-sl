import React, { useState, useEffect, useMemo } from 'react';
import driverService from '../../services/driverService';
import {
  Users,
  UserCheck,
  UserX,
  Plus,
  Search,
  RefreshCw,
  Edit2,
  Trash2,
  Bus,
  Phone,
  Mail,
  Shield,
  CheckCircle2,
  XCircle,
  AlertCircle,
  X,
  CreditCard,
  FileCheck,
  Check,
} from 'lucide-react';

export default function AdminDriversPage() {
  const [drivers, setDrivers] = useState([]);
  const [buses, setBuses] = useState([]);
  const [loading, setLoading] = useState(true);
  const [actionLoading, setActionLoading] = useState(false);
  const [searchQuery, setSearchQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState('all'); // 'all', 'active', 'inactive'
  const [feedback, setFeedback] = useState({ type: null, message: null });

  // Modal states
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [modalMode, setModalMode] = useState('create'); // 'create' | 'edit'
  const [selectedDriverId, setSelectedDriverId] = useState(null);

  // Form state
  const initialFormData = {
    driverNumber: '',
    fullName: '',
    nicNumber: '',
    licenseNumber: '',
    contactNumber: '',
    email: '',
    password: '',
    isActive: true,
    assignedBusId: '',
  };
  const [formData, setFormData] = useState(initialFormData);
  const [formErrors, setFormErrors] = useState({});

  // Delete confirmation modal state
  const [isDeleteModalOpen, setIsDeleteModalOpen] = useState(false);
  const [driverToDelete, setDriverToDelete] = useState(null);

  // Auto-dismiss feedback after 4 seconds
  useEffect(() => {
    if (feedback.message) {
      const timer = setTimeout(() => {
        setFeedback({ type: null, message: null });
      }, 4000);
      return () => clearTimeout(timer);
    }
  }, [feedback]);

  // Fetch initial drivers & buses
  const fetchData = async () => {
    setLoading(true);
    try {
      const [driversData, busesData] = await Promise.all([
        driverService.getDrivers(),
        driverService.getAvailableBuses(),
      ]);
      setDrivers(driversData);
      setBuses(busesData);
    } catch (err) {
      console.error('Failed to load drivers data:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Failed to load drivers data from server.',
      });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchData();
  }, []);

  // Filtered drivers based on search & status
  const filteredDrivers = useMemo(() => {
    return drivers.filter((driver) => {
      const query = searchQuery.trim().toLowerCase();
      const matchesSearch =
        !query ||
        driver.fullName.toLowerCase().includes(query) ||
        driver.driverNumber.toLowerCase().includes(query) ||
        driver.nicNumber.toLowerCase().includes(query) ||
        driver.licenseNumber.toLowerCase().includes(query) ||
        driver.contactNumber.toLowerCase().includes(query) ||
        (driver.assignedBusRegistration &&
          driver.assignedBusRegistration.toLowerCase().includes(query));

      const matchesStatus =
        statusFilter === 'all' ||
        (statusFilter === 'active' && driver.isActive) ||
        (statusFilter === 'inactive' && !driver.isActive);

      return matchesSearch && matchesStatus;
    });
  }, [drivers, searchQuery, statusFilter]);

  // Metrics summary
  const metrics = useMemo(() => {
    const total = drivers.length;
    const active = drivers.filter((d) => d.isActive).length;
    const inactive = total - active;
    const assigned = drivers.filter((d) => d.assignedBusId).length;
    return { total, active, inactive, assigned };
  }, [drivers]);

  // Open Create Modal
  const handleOpenCreate = () => {
    setModalMode('create');
    setSelectedDriverId(null);
    setFormData(initialFormData);
    setFormErrors({});
    setIsModalOpen(true);
  };

  // Open Edit Modal
  const handleOpenEdit = (driver) => {
    setModalMode('edit');
    setSelectedDriverId(driver.id);
    setFormData({
      driverNumber: driver.driverNumber || '',
      fullName: driver.fullName || '',
      nicNumber: driver.nicNumber || '',
      licenseNumber: driver.licenseNumber || '',
      contactNumber: driver.contactNumber || '',
      email: driver.email || '',
      isActive: driver.isActive,
      assignedBusId: driver.assignedBusId || '',
    });
    setFormErrors({});
    setIsModalOpen(true);
  };

  // Client-side form validation
  const validateForm = () => {
    const errors = {};
    if (!formData.fullName.trim()) errors.fullName = 'Driver full name is required.';
    if (!formData.driverNumber.trim()) errors.driverNumber = 'Driver ID / Number is required.';
    if (!formData.nicNumber.trim()) errors.nicNumber = 'Sri Lankan NIC number is required.';
    if (!formData.licenseNumber.trim()) errors.licenseNumber = 'Driving license number is required.';
    if (!formData.contactNumber.trim()) errors.contactNumber = 'Contact phone number is required.';

    if (formData.email && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(formData.email)) {
      errors.email = 'Please provide a valid email address.';
    }

    if (modalMode === 'create' && formData.password && formData.password.length < 6) {
      errors.password = 'Initial password must be at least 6 characters.';
    }

    setFormErrors(errors);
    return Object.keys(errors).length === 0;
  };

  // Submit Create or Edit Form
  const handleSubmitForm = async (e) => {
    e.preventDefault();
    if (!validateForm()) return;

    setActionLoading(true);
    try {
      const payload = {
        driverNumber: formData.driverNumber.trim(),
        fullName: formData.fullName.trim(),
        nicNumber: formData.nicNumber.trim(),
        licenseNumber: formData.licenseNumber.trim(),
        contactNumber: formData.contactNumber.trim(),
        email: formData.email.trim() || null,
        isActive: formData.isActive,
        assignedBusId: formData.assignedBusId.trim() || null,
      };

      if (modalMode === 'create') {
        if (formData.password && formData.password.trim()) {
          payload.password = formData.password.trim();
        }
        const created = await driverService.createDriver(payload);
        setDrivers((prev) => [...prev, created]);
        setFeedback({
          type: 'success',
          message: `Driver '${created.fullName}' (${created.driverNumber}) registered successfully with login credentials ready.`,
        });
      } else {
        const updated = await driverService.updateDriver(selectedDriverId, payload);
        setDrivers((prev) => prev.map((d) => (d.id === selectedDriverId ? updated : d)));
        setFeedback({
          type: 'success',
          message: `Driver '${updated.fullName}' details updated successfully.`,
        });
      }

      setIsModalOpen(false);
    } catch (err) {
      console.error('Error saving driver:', err);
      const serverMessage =
        err.response?.data?.message || 'An error occurred while saving the driver record.';
      setFeedback({ type: 'error', message: serverMessage });
    } finally {
      setActionLoading(false);
    }
  };

  // Toggle Driver Active Status
  const handleToggleStatus = async (driver) => {
    try {
      await driverService.toggleStatus(driver.id);
      setDrivers((prev) =>
        prev.map((d) => (d.id === driver.id ? { ...d, isActive: !d.isActive } : d))
      );
      setFeedback({
        type: 'success',
        message: `Driver '${driver.fullName}' status changed to ${
          !driver.isActive ? 'Active' : 'Inactive'
        }.`,
      });
    } catch (err) {
      console.error('Error toggling status:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Failed to update driver status.',
      });
    }
  };

  // Open Delete Confirmation Modal
  const handleOpenDelete = (driver) => {
    setDriverToDelete(driver);
    setIsDeleteModalOpen(true);
  };

  // Confirm Delete
  const handleConfirmDelete = async () => {
    if (!driverToDelete) return;
    setActionLoading(true);
    try {
      await driverService.deleteDriver(driverToDelete.id);
      setDrivers((prev) => prev.filter((d) => d.id !== driverToDelete.id));
      setFeedback({
        type: 'success',
        message: `Driver '${driverToDelete.fullName}' record removed successfully.`,
      });
      setIsDeleteModalOpen(false);
      setDriverToDelete(null);
    } catch (err) {
      console.error('Error deleting driver:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Failed to delete driver record.',
      });
    } finally {
      setActionLoading(false);
    }
  };

  return (
    <div className="space-y-8 max-w-7xl mx-auto">
      {/* Top Banner / Header */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 p-6 rounded-2xl bg-gradient-to-r from-slate-900 via-slate-900 to-emerald-950/40 border border-slate-800 shadow-xl">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-emerald-500/10 text-emerald-400 text-xs font-semibold border border-emerald-500/20 mb-2">
            <Users className="w-3.5 h-3.5 mr-1" />
            <span>Transit Crew Management</span>
          </div>
          <h1 className="text-2xl md:text-3xl font-extrabold text-white">
            Certified Drivers Directory
          </h1>
          <p className="text-sm text-slate-400 mt-1">
            Maintain authorized drivers, license validation, contact information, and bus fleet assignments.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <button
            onClick={fetchData}
            disabled={loading}
            className="p-2.5 rounded-xl bg-slate-800 hover:bg-slate-700/80 text-slate-300 border border-slate-700 transition-all cursor-pointer disabled:opacity-50"
            title="Refresh Directory"
          >
            <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
          </button>
          <button
            onClick={handleOpenCreate}
            className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold text-sm shadow-lg shadow-emerald-500/20 transition-all cursor-pointer"
          >
            <Plus className="w-4 h-4" />
            <span>Add New Driver</span>
          </button>
        </div>
      </div>

      {/* Global Toast / Feedback Banner */}
      {feedback.message && (
        <div
          className={`p-4 rounded-xl border flex items-center justify-between transition-all ${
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
            className="p-1 hover:opacity-75 cursor-pointer text-slate-400"
          >
            <X className="w-4 h-4" />
          </button>
        </div>
      )}

      {/* Metric Stat Cards */}
      <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
        {/* Total Drivers */}
        <div className="p-4 rounded-xl bg-slate-900/80 border border-slate-800 shadow-md">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Total Crew</span>
            <Users className="w-4 h-4 text-emerald-400" />
          </div>
          <div className="text-2xl font-black text-white">{metrics.total}</div>
          <span className="text-xs text-slate-400">Registered transit drivers</span>
        </div>

        {/* Active Drivers */}
        <div className="p-4 rounded-xl bg-slate-900/80 border border-slate-800 shadow-md">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Active</span>
            <UserCheck className="w-4 h-4 text-emerald-400" />
          </div>
          <div className="text-2xl font-black text-emerald-400">{metrics.active}</div>
          <span className="text-xs text-emerald-500/80">Authorized for operations</span>
        </div>

        {/* Inactive Drivers */}
        <div className="p-4 rounded-xl bg-slate-900/80 border border-slate-800 shadow-md">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Inactive</span>
            <UserX className="w-4 h-4 text-amber-400" />
          </div>
          <div className="text-2xl font-black text-amber-400">{metrics.inactive}</div>
          <span className="text-xs text-amber-500/80">On leave or paused</span>
        </div>

        {/* Assigned to Buses */}
        <div className="p-4 rounded-xl bg-slate-900/80 border border-slate-800 shadow-md">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Assigned</span>
            <Bus className="w-4 h-4 text-teal-400" />
          </div>
          <div className="text-2xl font-black text-teal-400">{metrics.assigned}</div>
          <span className="text-xs text-teal-500/80">Paired with transit bus</span>
        </div>
      </div>

      {/* Filter & Search Bar */}
      <div className="flex flex-col sm:flex-row items-stretch sm:items-center justify-between gap-4 p-4 rounded-xl bg-slate-900/60 border border-slate-800">
        <div className="relative flex-1">
          <Search className="w-4 h-4 absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400" />
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Search by name, driver number (e.g. DRV-750-01), NIC, license, or phone..."
            className="w-full pl-10 pr-10 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-slate-100 placeholder-slate-500 focus:outline-none focus:border-emerald-500/50 focus:ring-1 focus:ring-emerald-500/50"
          />
          {searchQuery && (
            <button
              onClick={() => setSearchQuery('')}
              className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-white"
            >
              <X className="w-4 h-4" />
            </button>
          )}
        </div>

        {/* Status Filter Tabs */}
        <div className="flex items-center bg-slate-950 p-1 rounded-xl border border-slate-800 shrink-0">
          {[
            { id: 'all', label: 'All Drivers' },
            { id: 'active', label: 'Active' },
            { id: 'inactive', label: 'Inactive' },
          ].map((tab) => (
            <button
              key={tab.id}
              onClick={() => setStatusFilter(tab.id)}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all cursor-pointer ${
                statusFilter === tab.id
                  ? 'bg-emerald-500/20 text-emerald-400 border border-emerald-500/30'
                  : 'text-slate-400 hover:text-slate-200'
              }`}
            >
              {tab.label}
            </button>
          ))}
        </div>
      </div>

      {/* Driver Directory Table */}
      <div className="rounded-2xl bg-slate-900/80 border border-slate-800 shadow-xl overflow-hidden">
        {loading ? (
          <div className="py-20 flex flex-col items-center justify-center space-y-3 text-slate-400">
            <RefreshCw className="w-8 h-8 animate-spin text-emerald-400" />
            <span className="text-sm font-medium">Loading certified driver directory...</span>
          </div>
        ) : filteredDrivers.length === 0 ? (
          <div className="py-20 flex flex-col items-center justify-center space-y-4 text-center px-4">
            <div className="w-14 h-14 rounded-2xl bg-slate-800 flex items-center justify-center text-slate-500">
              <Users className="w-7 h-7" />
            </div>
            <div>
              <h3 className="text-base font-bold text-white">No drivers found</h3>
              <p className="text-xs text-slate-400 mt-1 max-w-sm">
                {searchQuery || statusFilter !== 'all'
                  ? 'No drivers match your current search or filter criteria. Try adjusting the query.'
                  : 'No drivers have been registered yet in the system. Click "Add New Driver" to register the first certified operator.'}
              </p>
            </div>
            {searchQuery && (
              <button
                onClick={() => setSearchQuery('')}
                className="text-xs text-emerald-400 hover:underline font-semibold cursor-pointer"
              >
                Clear search query
              </button>
            )}
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm text-slate-300">
              <thead className="bg-slate-950/70 text-slate-400 text-xs font-semibold uppercase tracking-wider border-b border-slate-800">
                <tr>
                  <th className="px-6 py-4">Driver</th>
                  <th className="px-6 py-4">Driver ID</th>
                  <th className="px-6 py-4">Government Credentials</th>
                  <th className="px-6 py-4">Contact</th>
                  <th className="px-6 py-4">Assigned Vehicle</th>
                  <th className="px-6 py-4 text-center">Status</th>
                  <th className="px-6 py-4 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800/60 font-medium">
                {filteredDrivers.map((driver) => (
                  <tr
                    key={driver.id}
                    className="hover:bg-slate-800/40 transition-colors group"
                  >
                    {/* Full Name & Avatar */}
                    <td className="px-6 py-4">
                      <div className="flex items-center space-x-3">
                        <div className="w-10 h-10 rounded-xl bg-gradient-to-tr from-emerald-500/20 to-teal-500/20 border border-emerald-500/30 text-emerald-400 flex items-center justify-center font-bold text-sm shrink-0">
                          {driver.fullName.charAt(0)}
                        </div>
                        <div>
                          <div className="font-bold text-white">{driver.fullName}</div>
                          {driver.email ? (
                            <div className="text-xs text-slate-400 flex items-center mt-0.5">
                              <Mail className="w-3 h-3 mr-1 text-slate-500" />
                              <span>{driver.email}</span>
                            </div>
                          ) : (
                            <span className="text-[11px] text-slate-500 italic">No email on file</span>
                          )}
                        </div>
                      </div>
                    </td>

                    {/* Driver Number Badge */}
                    <td className="px-6 py-4">
                      <span className="font-mono text-xs font-bold px-2.5 py-1 rounded-md bg-slate-950 border border-slate-800 text-slate-200">
                        {driver.driverNumber}
                      </span>
                    </td>

                    {/* Credentials: NIC & License */}
                    <td className="px-6 py-4">
                      <div className="space-y-1">
                        <div className="flex items-center text-xs">
                          <CreditCard className="w-3.5 h-3.5 mr-1.5 text-slate-400 shrink-0" />
                          <span className="font-mono text-slate-300">{driver.nicNumber}</span>
                        </div>
                        <div className="flex items-center text-xs">
                          <FileCheck className="w-3.5 h-3.5 mr-1.5 text-slate-400 shrink-0" />
                          <span className="font-mono text-slate-400">Lic: {driver.licenseNumber}</span>
                        </div>
                      </div>
                    </td>

                    {/* Contact Number */}
                    <td className="px-6 py-4">
                      <div className="flex items-center text-xs text-slate-300">
                        <Phone className="w-3.5 h-3.5 mr-1.5 text-slate-400" />
                        <a
                          href={`tel:${driver.contactNumber}`}
                          className="hover:text-emerald-400 font-mono transition-colors"
                        >
                          {driver.contactNumber}
                        </a>
                      </div>
                    </td>

                    {/* Assigned Bus */}
                    <td className="px-6 py-4">
                      {driver.assignedBusId ? (
                        <div className="inline-flex items-center space-x-2 px-2.5 py-1 rounded-lg bg-teal-500/10 border border-teal-500/20 text-teal-300 text-xs">
                          <Bus className="w-3.5 h-3.5 text-teal-400" />
                          <span className="font-semibold">{driver.assignedBusId}</span>
                          {driver.assignedBusRegistration && (
                            <span className="font-mono text-teal-400/80 text-[11px]">
                              ({driver.assignedBusRegistration})
                            </span>
                          )}
                        </div>
                      ) : (
                        <span className="text-xs text-slate-500 italic">Unassigned</span>
                      )}
                    </td>

                    {/* Status Pill Toggle */}
                    <td className="px-6 py-4 text-center">
                      <button
                        onClick={() => handleToggleStatus(driver)}
                        title={`Click to mark as ${driver.isActive ? 'Inactive' : 'Active'}`}
                        className={`inline-flex items-center space-x-1.5 px-3 py-1 rounded-full text-xs font-semibold transition-all cursor-pointer border ${
                          driver.isActive
                            ? 'bg-emerald-500/15 text-emerald-400 border-emerald-500/30 hover:bg-emerald-500/25'
                            : 'bg-slate-800 text-slate-400 border-slate-700 hover:bg-slate-700/60'
                        }`}
                      >
                        <span
                          className={`w-1.5 h-1.5 rounded-full ${
                            driver.isActive ? 'bg-emerald-400 animate-pulse' : 'bg-slate-500'
                          }`}
                        ></span>
                        <span>{driver.isActive ? 'Active' : 'Inactive'}</span>
                      </button>
                    </td>

                    {/* Actions */}
                    <td className="px-6 py-4 text-right">
                      <div className="flex items-center justify-end space-x-2">
                        <button
                          onClick={() => handleOpenEdit(driver)}
                          className="p-2 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-300 hover:text-white transition-all cursor-pointer"
                          title="Edit Driver Details"
                        >
                          <Edit2 className="w-4 h-4" />
                        </button>
                        <button
                          onClick={() => handleOpenDelete(driver)}
                          className="p-2 rounded-lg bg-rose-500/10 hover:bg-rose-500/20 text-rose-400 hover:text-rose-300 border border-rose-500/20 transition-all cursor-pointer"
                          title="Delete Driver"
                        >
                          <Trash2 className="w-4 h-4" />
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

      {/* =====================================================================
          Create / Edit Driver Modal
      ====================================================================== */}
      {isModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/80 backdrop-blur-sm animate-fadeIn">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl w-full max-w-xl max-h-[90vh] overflow-y-auto shadow-2xl">
            {/* Modal Header */}
            <div className="flex items-center justify-between px-6 py-4 border-b border-slate-800">
              <div className="flex items-center space-x-2">
                <div className="w-8 h-8 rounded-lg bg-emerald-500/20 text-emerald-400 flex items-center justify-center">
                  <Users className="w-4 h-4" />
                </div>
                <h3 className="font-bold text-lg text-white">
                  {modalMode === 'create' ? 'Register Certified Driver' : 'Update Driver Details'}
                </h3>
              </div>
              <button
                onClick={() => setIsModalOpen(false)}
                className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {/* Modal Body / Form */}
            <form onSubmit={handleSubmitForm} className="p-6 space-y-4">
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                {/* Driver Number */}
                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Driver ID / Badge No. <span className="text-rose-400">*</span>
                  </label>
                  <input
                    type="text"
                    value={formData.driverNumber}
                    onChange={(e) =>
                      setFormData({ ...formData, driverNumber: e.target.value.toUpperCase() })
                    }
                    placeholder="e.g. DRV-750-03"
                    className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white placeholder-slate-500 focus:outline-none focus:border-emerald-500 font-mono"
                  />
                  {formErrors.driverNumber && (
                    <p className="text-xs text-rose-400 mt-1">{formErrors.driverNumber}</p>
                  )}
                </div>

                {/* Full Name */}
                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Full Legal Name <span className="text-rose-400">*</span>
                  </label>
                  <input
                    type="text"
                    value={formData.fullName}
                    onChange={(e) => setFormData({ ...formData, fullName: e.target.value })}
                    placeholder="e.g. Sunil Perera"
                    className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white placeholder-slate-500 focus:outline-none focus:border-emerald-500"
                  />
                  {formErrors.fullName && (
                    <p className="text-xs text-rose-400 mt-1">{formErrors.fullName}</p>
                  )}
                </div>

                {/* Sri Lankan NIC */}
                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    NIC Number (Sri Lanka) <span className="text-rose-400">*</span>
                  </label>
                  <input
                    type="text"
                    value={formData.nicNumber}
                    onChange={(e) =>
                      setFormData({ ...formData, nicNumber: e.target.value.toUpperCase() })
                    }
                    placeholder="e.g. 198512345678 or 851234567V"
                    className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white placeholder-slate-500 focus:outline-none focus:border-emerald-500 font-mono"
                  />
                  {formErrors.nicNumber && (
                    <p className="text-xs text-rose-400 mt-1">{formErrors.nicNumber}</p>
                  )}
                </div>

                {/* Driving License Number */}
                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Driving License No. <span className="text-rose-400">*</span>
                  </label>
                  <input
                    type="text"
                    value={formData.licenseNumber}
                    onChange={(e) =>
                      setFormData({ ...formData, licenseNumber: e.target.value.toUpperCase() })
                    }
                    placeholder="e.g. B-9876543"
                    className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white placeholder-slate-500 focus:outline-none focus:border-emerald-500 font-mono"
                  />
                  {formErrors.licenseNumber && (
                    <p className="text-xs text-rose-400 mt-1">{formErrors.licenseNumber}</p>
                  )}
                </div>

                {/* Contact Phone Number */}
                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Contact Phone Number <span className="text-rose-400">*</span>
                  </label>
                  <input
                    type="tel"
                    value={formData.contactNumber}
                    onChange={(e) => setFormData({ ...formData, contactNumber: e.target.value })}
                    placeholder="e.g. 0771234567"
                    className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white placeholder-slate-500 focus:outline-none focus:border-emerald-500 font-mono"
                  />
                  {formErrors.contactNumber && (
                    <p className="text-xs text-rose-400 mt-1">{formErrors.contactNumber}</p>
                  )}
                </div>

                {/* Email Address */}
                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Email Address (Optional)
                  </label>
                  <input
                    type="email"
                    value={formData.email}
                    onChange={(e) => setFormData({ ...formData, email: e.target.value })}
                    placeholder="driver@smartbus.lk"
                    className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white placeholder-slate-500 focus:outline-none focus:border-emerald-500"
                  />
                  {formErrors.email && (
                    <p className="text-xs text-rose-400 mt-1">{formErrors.email}</p>
                  )}
                </div>

                {/* Initial Password (Create mode only) */}
                {modalMode === 'create' && (
                  <div className="sm:col-span-2">
                    <label className="block text-xs font-semibold text-slate-300 mb-1">
                      Initial Shift Password (Optional)
                    </label>
                    <input
                      type="text"
                      value={formData.password}
                      onChange={(e) => setFormData({ ...formData, password: e.target.value })}
                      placeholder="Default: Driver@123"
                      className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white placeholder-slate-500 focus:outline-none focus:border-emerald-500 font-mono"
                    />
                    {formErrors.password && (
                      <p className="text-xs text-rose-400 mt-1">{formErrors.password}</p>
                    )}
                    <p className="text-[11px] text-slate-400 mt-1">
                      If left blank, the system automatically assigns <span className="text-emerald-400 font-mono font-bold">Driver@123</span>. The driver can log in with their Driver ID or NIC at <span className="text-slate-300 font-mono">/driver/login</span>.
                    </p>
                  </div>
                )}
              </div>

              {/* Bus Assignment Dropdown */}
              <div>
                <label className="block text-xs font-semibold text-slate-300 mb-1">
                  Assign to Fleet Bus (Optional)
                </label>
                <select
                  value={formData.assignedBusId}
                  onChange={(e) => setFormData({ ...formData, assignedBusId: e.target.value })}
                  className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white focus:outline-none focus:border-emerald-500"
                >
                  <option value="">-- None (Unassigned) --</option>
                  {buses.map((bus) => (
                    <option key={bus.busId} value={bus.busId}>
                      {bus.busId} - {bus.registrationNumber} ({bus.model || 'Standard Coach'})
                    </option>
                  ))}
                </select>
                <p className="text-[11px] text-slate-400 mt-1">
                  You can pair this driver with an active transit bus on Route 750.
                </p>
              </div>

              {/* Active Status Checkbox */}
              <div className="pt-2">
                <label className="flex items-center space-x-3 cursor-pointer p-3 rounded-xl bg-slate-950 border border-slate-800">
                  <input
                    type="checkbox"
                    checked={formData.isActive}
                    onChange={(e) => setFormData({ ...formData, isActive: e.target.checked })}
                    className="w-4 h-4 rounded text-emerald-500 focus:ring-emerald-500 border-slate-700 bg-slate-900"
                  />
                  <div className="text-xs">
                    <span className="font-bold text-white block">Active Duty Authorization</span>
                    <span className="text-slate-400">
                      When enabled, this driver is authorized to operate transit vehicles.
                    </span>
                  </div>
                </label>
              </div>

              {/* Modal Actions */}
              <div className="flex items-center justify-end space-x-3 pt-4 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setIsModalOpen(false)}
                  className="px-4 py-2.5 rounded-xl bg-slate-800 hover:bg-slate-700 text-sm font-semibold text-slate-300 transition-all cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={actionLoading}
                  className="inline-flex items-center space-x-2 px-5 py-2.5 rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold text-sm shadow-lg shadow-emerald-500/20 transition-all cursor-pointer disabled:opacity-50"
                >
                  {actionLoading ? (
                    <>
                      <RefreshCw className="w-4 h-4 animate-spin" />
                      <span>Saving...</span>
                    </>
                  ) : (
                    <>
                      <Check className="w-4 h-4" />
                      <span>{modalMode === 'create' ? 'Register Driver' : 'Save Changes'}</span>
                    </>
                  )}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* =====================================================================
          Delete Confirmation Modal
      ====================================================================== */}
      {isDeleteModalOpen && driverToDelete && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/80 backdrop-blur-sm animate-fadeIn">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl w-full max-w-md p-6 shadow-2xl space-y-4">
            <div className="flex items-center space-x-3 text-rose-400">
              <div className="w-10 h-10 rounded-xl bg-rose-500/20 flex items-center justify-center">
                <Trash2 className="w-5 h-5" />
              </div>
              <h3 className="font-bold text-lg text-white">Delete Driver Record?</h3>
            </div>

            <p className="text-sm text-slate-300">
              Are you sure you want to delete driver{' '}
              <span className="font-bold text-white font-mono">{driverToDelete.fullName}</span> (
              {driverToDelete.driverNumber})? This will detach them from any assigned fleet vehicle.
            </p>

            <div className="flex items-center justify-end space-x-3 pt-2">
              <button
                type="button"
                onClick={() => setIsDeleteModalOpen(false)}
                className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-sm font-semibold text-slate-300 transition-all cursor-pointer"
              >
                Cancel
              </button>
              <button
                type="button"
                onClick={handleConfirmDelete}
                disabled={actionLoading}
                className="inline-flex items-center space-x-2 px-4 py-2 rounded-xl bg-rose-500 hover:bg-rose-400 text-white font-bold text-sm shadow-lg shadow-rose-500/20 transition-all cursor-pointer disabled:opacity-50"
              >
                {actionLoading ? 'Deleting...' : 'Confirm Delete'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

