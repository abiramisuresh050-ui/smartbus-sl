import React, { useState, useEffect, useCallback } from 'react';
import { passengerManagementService } from '../../services/passengerManagementService';
import {
  Users,
  UserCheck,
  UserX,
  Search,
  RefreshCw,
  Phone,
  Mail,
  ShieldCheck,
  CreditCard,
  Ticket,
  Clock,
  CheckCircle2,
  AlertCircle,
  X,
  Plus,
  Minus,
  Sliders,
  DollarSign,
  ArrowUpRight,
  ArrowDownLeft,
  Calendar,
  IdCard,
  FileText,
} from 'lucide-react';

export default function AdminPassengersPage() {
  const [passengers, setPassengers] = useState([]);
  const [stats, setStats] = useState(null);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [searchQuery, setSearchQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');

  // Selected Passenger Details Modal
  const [selectedPassenger, setSelectedPassenger] = useState(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [isDetailModalOpen, setIsDetailModalOpen] = useState(false);

  // Wallet Adjustment Modal
  const [isAdjustModalOpen, setIsAdjustModalOpen] = useState(false);
  const [adjustPassenger, setAdjustPassenger] = useState(null);
  const [adjustForm, setAdjustForm] = useState({
    mode: 'credit', // 'credit' | 'debit'
    amount: '',
    transactionType: 'CourtesyCredit',
    reason: '',
  });
  const [adjustSubmitting, setAdjustSubmitting] = useState(false);
  const [adjustError, setAdjustError] = useState('');

  // Toast Feedback
  const [feedback, setFeedback] = useState({ type: null, message: null });

  const fetchPassengers = useCallback(async (showFullLoader = true) => {
    if (showFullLoader) setLoading(true);
    else setRefreshing(true);

    try {
      const [list, statsData] = await Promise.all([
        passengerManagementService.getAllPassengers({
          search: searchQuery || undefined,
          status: statusFilter !== 'all' ? statusFilter : undefined,
        }),
        passengerManagementService.getStats(),
      ]);

      setPassengers(list);
      setStats(statsData);
    } catch (err) {
      console.error('Failed to load passenger directory:', err);
      setFeedback({ type: 'error', message: 'Could not load passenger directory.' });
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, [searchQuery, statusFilter]);

  useEffect(() => {
    fetchPassengers(true);
  }, [fetchPassengers]);

  const handleToggleStatus = async (passenger) => {
    const action = passenger.isActive ? 'suspend' : 'activate';
    if (!window.confirm(`Are you sure you want to ${action} ${passenger.fullName}'s account?`)) return;

    try {
      const res = await passengerManagementService.toggleStatus(passenger.id);
      setFeedback({ type: 'success', message: res.message });
      fetchPassengers(false);
    } catch (err) {
      console.error('Status toggle failed:', err);
      setFeedback({ type: 'error', message: 'Failed to update passenger status.' });
    }
  };

  const handleOpenDetail = async (passengerId) => {
    setIsDetailModalOpen(true);
    setDetailLoading(true);
    try {
      const detail = await passengerManagementService.getPassengerById(passengerId);
      setSelectedPassenger(detail);
    } catch (err) {
      console.error('Failed to load passenger details:', err);
      setFeedback({ type: 'error', message: 'Could not load passenger history.' });
      setIsDetailModalOpen(false);
    } finally {
      setDetailLoading(false);
    }
  };

  const handleOpenAdjust = (passenger) => {
    setAdjustPassenger(passenger);
    setAdjustForm({
      mode: 'credit',
      amount: '',
      transactionType: 'CourtesyCredit',
      reason: '',
    });
    setAdjustError('');
    setIsAdjustModalOpen(true);
  };

  const handleSubmitAdjustment = async (e) => {
    e.preventDefault();
    const numAmount = parseFloat(adjustForm.amount);
    if (isNaN(numAmount) || numAmount <= 0) {
      setAdjustError('Please enter a valid amount greater than zero.');
      return;
    }
    if (!adjustForm.reason.trim()) {
      setAdjustError('Administrative reason is required.');
      return;
    }

    const finalAmount = adjustForm.mode === 'credit' ? numAmount : -numAmount;

    setAdjustSubmitting(true);
    setAdjustError('');
    try {
      const res = await passengerManagementService.adjustWallet(adjustPassenger.id, {
        amount: finalAmount,
        transactionType: adjustForm.transactionType,
        reason: adjustForm.reason.trim(),
      });

      setFeedback({ type: 'success', message: res.message });
      setIsAdjustModalOpen(false);
      fetchPassengers(false);
    } catch (err) {
      console.error('Wallet adjust failed:', err);
      setAdjustError(err.response?.data?.message || 'Failed to adjust wallet balance.');
    } finally {
      setAdjustSubmitting(false);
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
      <div className="p-6 rounded-3xl bg-gradient-to-r from-slate-900 via-slate-900 to-teal-950/40 border border-slate-800 shadow-xl flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-teal-500/15 text-teal-300 text-xs font-semibold border border-teal-500/30 mb-3">
            <Users className="w-3.5 h-3.5 mr-1 text-teal-400" />
            <span>Passenger Account & Fare Administration</span>
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-white tracking-tight">
            Manage Passengers & Commuters
          </h1>
          <p className="text-slate-400 text-sm mt-1">
            Directory of registered transit passengers, digital wallet float pools, account status, and courtesy fare adjustments.
          </p>
        </div>

        <button
          onClick={() => fetchPassengers(false)}
          disabled={refreshing || loading}
          className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-2xl bg-slate-800 hover:bg-slate-700 text-slate-200 text-xs font-bold border border-slate-700 transition self-start md:self-auto cursor-pointer"
        >
          <RefreshCw className={`w-4 h-4 ${refreshing ? 'animate-spin text-teal-400' : ''}`} />
          <span>Refresh Directory</span>
        </button>
      </div>

      {/* KPI Cards Row */}
      {stats && (
        <div className="grid grid-cols-2 md:grid-cols-5 gap-4">
          <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800/80 shadow-md">
            <div className="flex items-center justify-between text-slate-400 mb-2">
              <span className="text-xs font-bold uppercase tracking-wider">Registered</span>
              <Users className="w-4 h-4 text-teal-400" />
            </div>
            <div className="text-2xl font-black text-white">{stats.totalRegisteredPassengers}</div>
            <div className="text-xs text-slate-500 mt-1">Total commuter accounts</div>
          </div>

          <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800/80 shadow-md">
            <div className="flex items-center justify-between text-slate-400 mb-2">
              <span className="text-xs font-bold uppercase tracking-wider">Active</span>
              <UserCheck className="w-4 h-4 text-emerald-400" />
            </div>
            <div className="text-2xl font-black text-emerald-400">{stats.activePassengers}</div>
            <div className="text-xs text-slate-500 mt-1">In good standing</div>
          </div>

          <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800/80 shadow-md">
            <div className="flex items-center justify-between text-slate-400 mb-2">
              <span className="text-xs font-bold uppercase tracking-wider">Suspended</span>
              <UserX className="w-4 h-4 text-rose-400" />
            </div>
            <div className="text-2xl font-black text-rose-400">{stats.inactivePassengers}</div>
            <div className="text-xs text-slate-500 mt-1">Restricted accounts</div>
          </div>

          <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800/80 shadow-md">
            <div className="flex items-center justify-between text-slate-400 mb-2">
              <span className="text-xs font-bold uppercase tracking-wider">Wallet Float</span>
              <CreditCard className="w-4 h-4 text-amber-400" />
            </div>
            <div className="text-2xl font-black text-amber-400 font-mono">
              Rs. {Number(stats.totalWalletPoolLkr || 0).toLocaleString()}
            </div>
            <div className="text-xs text-slate-500 mt-1">Total digital float pool</div>
          </div>

          <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800/80 shadow-md col-span-2 md:col-span-1">
            <div className="flex items-center justify-between text-slate-400 mb-2">
              <span className="text-xs font-bold uppercase tracking-wider">Total Rides</span>
              <Ticket className="w-4 h-4 text-indigo-400" />
            </div>
            <div className="text-2xl font-black text-white">{stats.totalTicketsPurchased}</div>
            <div className="text-xs text-slate-500 mt-1">System tickets issued</div>
          </div>
        </div>
      )}

      {/* Filter and Search Bar */}
      <div className="flex flex-col md:flex-row items-center justify-between gap-4 p-4 rounded-2xl bg-slate-900/70 border border-slate-800">
        <div className="relative w-full md:w-96">
          <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-3" />
          <input
            type="text"
            placeholder="Search by name, email, phone, or NIC..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-4 py-2 text-xs text-white placeholder-slate-500 focus:outline-none focus:border-teal-500"
          />
        </div>

        <div className="flex items-center space-x-2 text-xs text-slate-400 w-full md:w-auto">
          <span>Account Status:</span>
          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="bg-slate-950 border border-slate-800 rounded-xl px-3 py-1.5 text-xs text-white focus:outline-none focus:border-teal-500"
          >
            <option value="all">All Passengers</option>
            <option value="active">Active Accounts</option>
            <option value="inactive">Suspended Accounts</option>
          </select>
        </div>
      </div>

      {/* Passenger Directory Table */}
      <div className="rounded-3xl bg-slate-900 border border-slate-800 overflow-hidden shadow-xl">
        <div className="px-6 py-4 border-b border-slate-800/80 flex items-center justify-between">
          <div className="flex items-center space-x-3">
            <FileText className="w-5 h-5 text-teal-400" />
            <h2 className="text-base font-extrabold text-white">Passenger Directory</h2>
          </div>
          <span className="text-xs text-slate-400 font-mono">
            {passengers.length} commuter{passengers.length === 1 ? '' : 's'} registered
          </span>
        </div>

        {loading ? (
          <div className="p-16 text-center text-slate-400 space-y-3">
            <RefreshCw className="w-8 h-8 mx-auto animate-spin text-teal-400" />
            <p className="text-sm">Loading registered passengers...</p>
          </div>
        ) : passengers.length === 0 ? (
          <div className="p-16 text-center text-slate-500 space-y-3">
            <Users className="w-10 h-10 mx-auto text-slate-600" />
            <p className="text-base font-bold text-slate-300">No passengers found</p>
            <p className="text-xs text-slate-500">Try adjusting your search criteria or status filter.</p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="border-b border-slate-800 text-xs text-slate-400 uppercase tracking-wider bg-slate-950/40">
                  <th className="py-4 px-6 font-bold">Commuter</th>
                  <th className="py-4 px-6 font-bold">Contact & NIC</th>
                  <th className="py-4 px-6 font-bold">Wallet Balance</th>
                  <th className="py-4 px-6 font-bold">Rides</th>
                  <th className="py-4 px-6 font-bold">Status</th>
                  <th className="py-4 px-6 font-bold text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800/60 text-xs">
                {passengers.map((p) => (
                  <tr key={p.id} className="hover:bg-slate-800/30 transition">
                    {/* Passenger Name & ID */}
                    <td className="py-4 px-6">
                      <div className="font-bold text-white text-sm">{p.fullName}</div>
                      <div className="text-slate-400 text-xs font-mono mt-0.5">
                        PASS-{String(p.id).padStart(5, '0')}
                      </div>
                    </td>

                    {/* Contact & NIC */}
                    <td className="py-4 px-6">
                      <div className="text-slate-200 font-mono">{p.phoneNumber}</div>
                      <div className="text-slate-400 text-xs mt-0.5">
                        {p.email || 'No email'} {p.nicNumber && `• NIC: ${p.nicNumber}`}
                      </div>
                    </td>

                    {/* Wallet Balance */}
                    <td className="py-4 px-6">
                      <span className="font-black text-emerald-400 font-mono text-sm">
                        Rs. {Number(p.walletBalance || 0).toFixed(2)}
                      </span>
                    </td>

                    {/* Rides */}
                    <td className="py-4 px-6">
                      <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-bold bg-indigo-500/15 text-indigo-400 border border-indigo-500/30 font-mono">
                        {p.totalTicketsPurchased} rides
                      </span>
                    </td>

                    {/* Status */}
                    <td className="py-4 px-6">
                      {p.isActive ? (
                        <span className="inline-flex items-center px-2.5 py-1 rounded-full text-xs font-bold bg-emerald-500/15 text-emerald-400 border border-emerald-500/30">
                          <span className="w-1.5 h-1.5 rounded-full bg-emerald-400 mr-1.5"></span>
                          Active
                        </span>
                      ) : (
                        <span className="inline-flex items-center px-2.5 py-1 rounded-full text-xs font-bold bg-rose-500/15 text-rose-400 border border-rose-500/30">
                          <AlertCircle className="w-3 h-3 mr-1 text-rose-400" />
                          Suspended
                        </span>
                      )}
                    </td>

                    {/* Actions */}
                    <td className="py-4 px-6 text-right space-x-2">
                      <button
                        onClick={() => handleOpenDetail(p.id)}
                        className="px-2.5 py-1.5 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-200 text-xs font-semibold border border-slate-700 transition"
                        title="View Travel & Ledger History"
                      >
                        History
                      </button>

                      <button
                        onClick={() => handleOpenAdjust(p)}
                        className="px-2.5 py-1.5 rounded-xl bg-amber-500/15 hover:bg-amber-500/25 text-amber-300 text-xs font-bold border border-amber-500/30 transition"
                        title="Adjust Wallet Balance"
                      >
                        Adjust Wallet
                      </button>

                      <button
                        onClick={() => handleToggleStatus(p)}
                        className={`px-2.5 py-1.5 rounded-xl text-xs font-bold border transition ${
                          p.isActive
                            ? 'bg-rose-500/10 hover:bg-rose-500/20 text-rose-400 border-rose-500/20'
                            : 'bg-emerald-500/15 hover:bg-emerald-500/25 text-emerald-400 border-emerald-500/30'
                        }`}
                        title={p.isActive ? 'Suspend Commuter Account' : 'Reactivate Commuter Account'}
                      >
                        {p.isActive ? 'Suspend' : 'Activate'}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Adjust Wallet Modal */}
      {isAdjustModalOpen && adjustPassenger && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl w-full max-w-md p-6 shadow-2xl relative animate-scale-in">
            <div className="flex items-center justify-between pb-4 border-b border-slate-800 mb-5">
              <div className="flex items-center space-x-2.5">
                <div className="w-9 h-9 rounded-xl bg-amber-500/20 flex items-center justify-center text-amber-400">
                  <CreditCard className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="font-extrabold text-white text-base">Adjust Transit Wallet</h3>
                  <p className="text-xs text-slate-400">{adjustPassenger.fullName} (PASS-{String(adjustPassenger.id).padStart(5, '0')})</p>
                </div>
              </div>
              <button
                onClick={() => setIsAdjustModalOpen(false)}
                className="p-1 rounded-xl hover:bg-slate-800 text-slate-400 hover:text-white"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {/* Current Balance Display */}
            <div className="p-3.5 rounded-2xl bg-slate-950/70 border border-slate-800 flex items-center justify-between mb-4 text-xs">
              <span className="text-slate-400">Current Balance:</span>
              <span className="text-base font-black text-emerald-400 font-mono">
                Rs. {Number(adjustPassenger.walletBalance || 0).toFixed(2)}
              </span>
            </div>

            {adjustError && (
              <div className="mb-4 p-3 rounded-xl bg-rose-500/10 border border-rose-500/30 text-rose-400 text-xs flex items-center gap-2">
                <AlertCircle className="w-4 h-4 shrink-0" />
                <span>{adjustError}</span>
              </div>
            )}

            <form onSubmit={handleSubmitAdjustment} className="space-y-4 text-xs">
              {/* Credit / Debit Toggle */}
              <div>
                <label className="block text-slate-300 font-bold mb-1.5">Adjustment Action</label>
                <div className="grid grid-cols-2 gap-2">
                  <button
                    type="button"
                    onClick={() => setAdjustForm({ ...adjustForm, mode: 'credit', transactionType: 'CourtesyCredit' })}
                    className={`py-2 rounded-xl font-bold flex items-center justify-center gap-1.5 transition ${
                      adjustForm.mode === 'credit'
                        ? 'bg-emerald-600 text-white shadow-md shadow-emerald-600/30'
                        : 'bg-slate-800 text-slate-400 hover:text-white'
                    }`}
                  >
                    <Plus className="w-4 h-4" />
                    <span>Credit Wallet (+)</span>
                  </button>

                  <button
                    type="button"
                    onClick={() => setAdjustForm({ ...adjustForm, mode: 'debit', transactionType: 'AdminAdjustment' })}
                    className={`py-2 rounded-xl font-bold flex items-center justify-center gap-1.5 transition ${
                      adjustForm.mode === 'debit'
                        ? 'bg-rose-600 text-white shadow-md shadow-rose-600/30'
                        : 'bg-slate-800 text-slate-400 hover:text-white'
                    }`}
                  >
                    <Minus className="w-4 h-4" />
                    <span>Debit Wallet (-)</span>
                  </button>
                </div>
              </div>

              <div>
                <label className="block text-slate-300 font-bold mb-1.5">Amount (LKR) *</label>
                <input
                  type="number"
                  step="0.01"
                  min="0.01"
                  required
                  placeholder="e.g. 250.00"
                  value={adjustForm.amount}
                  onChange={(e) => setAdjustForm({ ...adjustForm, amount: e.target.value })}
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2 text-white font-mono focus:outline-none focus:border-amber-500"
                />
              </div>

              <div>
                <label className="block text-slate-300 font-bold mb-1.5">Transaction Type</label>
                <select
                  value={adjustForm.transactionType}
                  onChange={(e) => setAdjustForm({ ...adjustForm, transactionType: e.target.value })}
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-white focus:outline-none focus:border-amber-500"
                >
                  <option value="CourtesyCredit">Courtesy Goodwill Credit</option>
                  <option value="Refund">Trip Cancellation Refund</option>
                  <option value="AdminAdjustment">Administrative Adjustment</option>
                  <option value="PromotionalTopUp">Promotional Incentive</option>
                </select>
              </div>

              <div>
                <label className="block text-slate-300 font-bold mb-1.5">Reason / Audit Note *</label>
                <textarea
                  rows="2"
                  required
                  placeholder="e.g. Compensation for 30-min weather delay on Route 750"
                  value={adjustForm.reason}
                  onChange={(e) => setAdjustForm({ ...adjustForm, reason: e.target.value })}
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-white placeholder-slate-500 focus:outline-none focus:border-amber-500"
                />
              </div>

              <div className="flex items-center justify-end gap-3 pt-3 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setIsAdjustModalOpen(false)}
                  className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 font-bold transition"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={adjustSubmitting}
                  className="px-5 py-2 rounded-xl bg-amber-600 hover:bg-amber-500 text-slate-950 font-bold transition shadow-lg shadow-amber-600/30 disabled:opacity-50"
                >
                  {adjustSubmitting ? 'Adjusting...' : 'Confirm Adjustment'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Inspect Commuter History Modal */}
      {isDetailModalOpen && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl w-full max-w-2xl max-h-[90vh] overflow-hidden flex flex-col shadow-2xl relative animate-scale-in">
            {/* Modal Header */}
            <div className="flex items-center justify-between p-6 border-b border-slate-800 shrink-0">
              <div className="flex items-center space-x-3">
                <div className="w-10 h-10 rounded-2xl bg-teal-500/20 text-teal-400 flex items-center justify-center font-bold">
                  {selectedPassenger?.passenger.fullName?.charAt(0) || 'C'}
                </div>
                <div>
                  <h3 className="font-extrabold text-white text-base">
                    {selectedPassenger?.passenger.fullName}
                  </h3>
                  <div className="text-xs text-slate-400 font-mono">
                    PASS-{String(selectedPassenger?.passenger.id).padStart(5, '0')} • {selectedPassenger?.passenger.phoneNumber}
                  </div>
                </div>
              </div>
              <button
                onClick={() => setIsDetailModalOpen(false)}
                className="p-1 rounded-xl hover:bg-slate-800 text-slate-400 hover:text-white"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {/* Modal Body */}
            <div className="p-6 overflow-y-auto space-y-6 text-xs flex-1">
              {detailLoading ? (
                <div className="p-12 text-center text-slate-400 space-y-2">
                  <RefreshCw className="w-6 h-6 mx-auto animate-spin text-teal-400" />
                  <p>Loading travel and transaction ledger...</p>
                </div>
              ) : selectedPassenger ? (
                <>
                  {/* Commuter Snapshot Row */}
                  <div className="grid grid-cols-3 gap-3 p-4 rounded-2xl bg-slate-950/60 border border-slate-800 font-mono">
                    <div>
                      <span className="text-[10px] text-slate-500 uppercase block font-bold">Wallet Balance</span>
                      <span className="text-base font-black text-emerald-400">
                        Rs. {Number(selectedPassenger.passenger.walletBalance || 0).toFixed(2)}
                      </span>
                    </div>

                    <div>
                      <span className="text-[10px] text-slate-500 uppercase block font-bold">Total Rides</span>
                      <span className="text-base font-black text-white">
                        {selectedPassenger.passenger.totalTicketsPurchased}
                      </span>
                    </div>

                    <div>
                      <span className="text-[10px] text-slate-500 uppercase block font-bold">Member Since</span>
                      <span className="text-xs text-slate-300">
                        {new Date(selectedPassenger.passenger.createdAtUtc).toLocaleDateString()}
                      </span>
                    </div>
                  </div>

                  {/* Recent Tickets Section */}
                  <div>
                    <h4 className="font-bold text-slate-200 uppercase tracking-wider mb-2 flex items-center gap-1.5">
                      <Ticket className="w-4 h-4 text-teal-400" />
                      <span>Recent Digital Passes & Tickets</span>
                    </h4>
                    {selectedPassenger.recentTickets.length === 0 ? (
                      <p className="text-slate-500 italic p-3 rounded-xl bg-slate-950/40 border border-slate-800/60">
                        No tickets purchased yet.
                      </p>
                    ) : (
                      <div className="space-y-2">
                        {selectedPassenger.recentTickets.map((t) => (
                          <div
                            key={t.id}
                            className="p-3 rounded-xl bg-slate-950/40 border border-slate-800/80 flex items-center justify-between"
                          >
                            <div>
                              <div className="font-bold text-white font-mono">{t.ticketNumber}</div>
                              <div className="text-slate-400 text-[11px] mt-0.5">
                                Route {t.routeNumber}: {t.origin} → {t.destination} ({t.ticketType})
                              </div>
                            </div>
                            <div className="text-right">
                              <div className="font-bold text-emerald-400 font-mono">Rs. {t.fareAmount.toFixed(2)}</div>
                              <span className="text-[10px] text-slate-500">
                                {new Date(t.purchasedAtUtc).toLocaleDateString()}
                              </span>
                            </div>
                          </div>
                        ))}
                      </div>
                    )}
                  </div>

                  {/* Wallet Ledger Section */}
                  <div>
                    <h4 className="font-bold text-slate-200 uppercase tracking-wider mb-2 flex items-center gap-1.5">
                      <CreditCard className="w-4 h-4 text-amber-400" />
                      <span>Wallet Audit Ledger (Top-ups, Debits, Adjustments)</span>
                    </h4>
                    {selectedPassenger.recentWalletTransactions.length === 0 ? (
                      <p className="text-slate-500 italic p-3 rounded-xl bg-slate-950/40 border border-slate-800/60">
                        No wallet transactions logged yet.
                      </p>
                    ) : (
                      <div className="space-y-2">
                        {selectedPassenger.recentWalletTransactions.map((tx) => (
                          <div
                            key={tx.id}
                            className="p-3 rounded-xl bg-slate-950/40 border border-slate-800/80 flex items-center justify-between"
                          >
                            <div className="flex items-center space-x-2.5">
                              <div
                                className={`w-7 h-7 rounded-lg flex items-center justify-center font-bold text-xs ${
                                  tx.amount >= 0
                                    ? 'bg-emerald-500/20 text-emerald-400'
                                    : 'bg-rose-500/20 text-rose-400'
                                }`}
                              >
                                {tx.amount >= 0 ? <ArrowUpRight className="w-4 h-4" /> : <ArrowDownLeft className="w-4 h-4" />}
                              </div>
                              <div>
                                <div className="font-bold text-white">{tx.description}</div>
                                <div className="text-slate-400 text-[11px] font-mono">
                                  {tx.type} • Ref: {tx.referenceNumber || 'N/A'}
                                </div>
                              </div>
                            </div>
                            <div className="text-right font-mono">
                              <div className={`font-bold ${tx.amount >= 0 ? 'text-emerald-400' : 'text-rose-400'}`}>
                                {tx.amount >= 0 ? `+${tx.amount.toFixed(2)}` : tx.amount.toFixed(2)} LKR
                              </div>
                              <div className="text-[10px] text-slate-500">
                                Bal: {tx.balanceAfter.toFixed(2)} LKR
                              </div>
                            </div>
                          </div>
                        ))}
                      </div>
                    )}
                  </div>
                </>
              ) : null}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

