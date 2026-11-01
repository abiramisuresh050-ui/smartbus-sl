import React, { useState, useEffect } from 'react';
import { useDriverAuth } from '../../contexts/DriverAuthContext';
import {
  Bus,
  MapPin,
  Users,
  Navigation,
  Clock,
  CheckCircle2,
  AlertTriangle,
  RefreshCw,
  Phone,
  CreditCard,
  FileCheck,
  ShieldCheck,
  KeyRound,
  X,
  Check,
  Radio,
  Gauge,
  Activity,
  ChevronRight,
} from 'lucide-react';

export default function DriverDashboardPage() {
  const { driver, refreshProfile, changePassword } = useDriverAuth();
  const [isRefreshing, setIsRefreshing] = useState(false);
  const [isOnDuty, setIsOnDuty] = useState(true);
  const [currentStopIndex, setCurrentStopIndex] = useState(4); // e.g. Battaramulla
  const [feedback, setFeedback] = useState({ type: null, message: null });

  // Password Change Modal State
  const [isPasswordModalOpen, setIsPasswordModalOpen] = useState(false);
  const [passwordForm, setPasswordForm] = useState({
    currentPassword: '',
    newPassword: '',
    confirmPassword: '',
  });
  const [passwordError, setPasswordError] = useState('');
  const [passwordSubmitting, setPasswordSubmitting] = useState(false);

  // Auto-open modal on first shift if temporary password is active
  useEffect(() => {
    if (driver?.mustChangePassword) {
      setIsPasswordModalOpen(true);
      setPasswordForm((prev) => ({
        ...prev,
        currentPassword: prev.currentPassword || 'Driver@123',
      }));
    }
  }, [driver?.mustChangePassword]);

  // Auto-dismiss feedback after 4 seconds
  useEffect(() => {
    if (feedback.message) {
      const timer = setTimeout(() => {
        setFeedback({ type: null, message: null });
      }, 4000);
      return () => clearTimeout(timer);
    }
  }, [feedback]);

  const handleRefresh = async () => {
    setIsRefreshing(true);
    try {
      await refreshProfile();
      setFeedback({ type: 'success', message: 'Vehicle and shift telemetry updated.' });
    } catch {
      setFeedback({ type: 'error', message: 'Failed to refresh telemetry.' });
    } finally {
      setIsRefreshing(false);
    }
  };

  const handleChangePasswordSubmit = async (e) => {
    e.preventDefault();
    setPasswordError('');

    if (!passwordForm.currentPassword) {
      setPasswordError('Please enter your current temporary password.');
      return;
    }

    if (passwordForm.newPassword.length < 6) {
      setPasswordError('New password must be at least 6 characters.');
      return;
    }

    if (passwordForm.newPassword !== passwordForm.confirmPassword) {
      setPasswordError('New passwords do not match.');
      return;
    }

    setPasswordSubmitting(true);
    try {
      await changePassword(passwordForm.currentPassword, passwordForm.newPassword);
      await refreshProfile();
      setFeedback({
        type: 'success',
        message: 'Your private password is set! Your driver shift account is fully activated.',
      });
      setIsPasswordModalOpen(false);
      setPasswordForm({ currentPassword: '', newPassword: '', confirmPassword: '' });
    } catch (err) {
      setPasswordError(
        err.response?.data?.message || 'Failed to update password. Verify current password.'
      );
    } finally {
      setPasswordSubmitting(false);
    }
  };

  // Route 750 Stops Data
  const routeStops = [
    { id: 1, name: 'Colombo Fort Main Terminal', code: 'STOP-750-01', dist: '0.0 km', status: 'Passed' },
    { id: 2, name: 'Maradana Junction', code: 'STOP-750-02', dist: '2.8 km', status: 'Passed' },
    { id: 3, name: 'Borella Junction', code: 'STOP-750-03', dist: '6.2 km', status: 'Passed' },
    { id: 4, name: 'Rajagiriya Flyover', code: 'STOP-750-04', dist: '9.4 km', status: 'Passed' },
    { id: 5, name: 'Battaramulla Clock Tower', code: 'STOP-750-05', dist: '13.1 km', status: 'Next Stop' },
    { id: 6, name: 'Malabe Junction', code: 'STOP-750-06', dist: '17.5 km', status: 'Upcoming' },
    { id: 7, name: 'Athurugiriya Central Terminal', code: 'STOP-750-07', dist: '21.5 km', status: 'Terminal' },
  ];

  return (
    <div className="space-y-6 max-w-7xl mx-auto">
      {/* Top Welcome / Driver Duty Banner */}
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-5 p-6 rounded-3xl bg-gradient-to-r from-slate-900 via-slate-900 to-amber-950/40 border border-slate-800 shadow-xl">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-amber-500/15 text-amber-300 text-xs font-semibold border border-amber-500/30 mb-3">
            <Radio className="w-3.5 h-3.5 mr-1 text-amber-400 animate-pulse" />
            <span>Driver Shift Console</span>
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-white">
            Welcome, {driver?.fullName || 'Certified Transit Driver'}
          </h1>
          <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-slate-400 mt-2 font-mono">
            <span>Badge: <strong className="text-white">{driver?.driverNumber}</strong></span>
            <span>•</span>
            <span>NIC: <strong className="text-slate-300">{driver?.nicNumber}</strong></span>
            <span>•</span>
            <span>License: <strong className="text-slate-300">{driver?.licenseNumber}</strong></span>
          </div>
        </div>

        {/* Shift Controls & Refresh */}
        <div className="flex flex-wrap items-center gap-3">
          {/* Duty Status Switch */}
          <button
            onClick={() => setIsOnDuty(!isOnDuty)}
            className={`inline-flex items-center space-x-2 px-4 py-2.5 rounded-2xl text-xs font-bold transition-all cursor-pointer border ${
              isOnDuty
                ? 'bg-emerald-500/20 text-emerald-400 border-emerald-500/30 shadow-lg shadow-emerald-500/10'
                : 'bg-slate-800 text-slate-400 border-slate-700'
            }`}
          >
            <span
              className={`w-2 h-2 rounded-full ${
                isOnDuty ? 'bg-emerald-400 animate-pulse' : 'bg-slate-500'
              }`}
            ></span>
            <span>{isOnDuty ? 'Active On-Duty' : 'Standby / Off-Duty'}</span>
          </button>

          <button
            onClick={handleRefresh}
            disabled={isRefreshing}
            className="p-2.5 rounded-2xl bg-slate-800 hover:bg-slate-700 text-slate-300 border border-slate-700 transition-all cursor-pointer disabled:opacity-50"
            title="Refresh Shift Telemetry"
          >
            <RefreshCw className={`w-4 h-4 ${isRefreshing ? 'animate-spin' : ''}`} />
          </button>

          <button
            onClick={() => setIsPasswordModalOpen(true)}
            className="inline-flex items-center space-x-2 px-3.5 py-2.5 rounded-2xl bg-slate-800 hover:bg-slate-700 text-slate-200 border border-slate-700 text-xs font-semibold cursor-pointer transition-all"
          >
            <KeyRound className="w-3.5 h-3.5 text-amber-400" />
            <span>Security</span>
          </button>
        </div>
      </div>

      {/* Required Password Change Notice */}
      {driver?.mustChangePassword && (
        <div className="p-4 rounded-2xl bg-amber-500/15 border border-amber-500/30 flex flex-col sm:flex-row sm:items-center justify-between gap-3 text-xs text-amber-200 shadow-lg">
          <div className="flex items-center space-x-2.5">
            <AlertTriangle className="w-5 h-5 text-amber-400 shrink-0" />
            <div>
              <strong className="text-white block sm:inline mr-1">First-Time Setup Required:</strong>
              You are logged in with a temporary dispatch password. Please set your private shift password.
            </div>
          </div>
          <button
            onClick={() => setIsPasswordModalOpen(true)}
            className="px-3.5 py-2 rounded-xl bg-amber-500 hover:bg-amber-400 text-slate-950 font-bold transition-all cursor-pointer self-start sm:self-auto shrink-0"
          >
            Set Password Now
          </button>
        </div>
      )}

      {/* Global Feedback Banner */}
      {feedback.message && (
        <div
          className={`p-4 rounded-2xl border flex items-center justify-between transition-all ${
            feedback.type === 'success'
              ? 'bg-emerald-500/10 border-emerald-500/30 text-emerald-300'
              : 'bg-rose-500/10 border-rose-500/30 text-rose-300'
          }`}
        >
          <div className="flex items-center space-x-3">
            <CheckCircle2 className="w-5 h-5 shrink-0 text-emerald-400" />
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

      {/* Operational Cockpit Cards (4 Columns) */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {/* Card 1: Assigned Fleet Bus */}
        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Assigned Bus</span>
            <div className="p-2 rounded-xl bg-amber-500/15 text-amber-400">
              <Bus className="w-5 h-5" />
            </div>
          </div>
          <div className="text-2xl font-black text-white font-mono">
            {driver?.assignedBusRegistration || 'Unassigned'}
          </div>
          <div className="mt-2 text-xs text-slate-400">
            {driver?.assignedBusId ? (
              <span className="text-emerald-400 flex items-center">
                <CheckCircle2 className="w-3.5 h-3.5 mr-1" />
                {driver.assignedBusId} • {driver.assignedBusModel || 'Ashok Leyland Viking'}
              </span>
            ) : (
              <span className="text-amber-400">Standby: Awaiting dispatch assignment</span>
            )}
          </div>
        </div>

        {/* Card 2: Transit Route */}
        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Active Route</span>
            <div className="p-2 rounded-xl bg-emerald-500/15 text-emerald-400">
              <Navigation className="w-5 h-5" />
            </div>
          </div>
          <div className="text-2xl font-black text-emerald-400">
            {driver?.assignedRouteNumber ? `Route ${driver.assignedRouteNumber}` : 'Route 750'}
          </div>
          <div className="mt-2 text-xs text-slate-400 truncate">
            {driver?.assignedRouteName || 'Colombo Fort ↔ Athurugiriya (21.5 km)'}
          </div>
        </div>

        {/* Card 3: Live Passenger Crowd Density (Awaiting Live Camera Sensor Feed) */}
        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Passenger Density</span>
            <div className="p-2 rounded-xl bg-teal-500/15 text-teal-400">
              <Users className="w-5 h-5" />
            </div>
          </div>
          <div className="text-2xl font-black text-slate-200">
            0 / {driver?.assignedBusCapacity || 54}
          </div>
          <div className="mt-2 flex items-center text-xs text-slate-400 font-medium">
            <span className="px-2 py-0.5 rounded-md bg-slate-800 border border-slate-700 mr-1.5 font-bold text-slate-300">
              STANDBY
            </span>
            <span>Awaiting in-cabin camera feed</span>
          </div>
        </div>

        {/* Card 4: Vehicle Telemetry Sensors */}
        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-2">
            <span className="text-xs font-semibold uppercase tracking-wider">Vehicle Speed</span>
            <div className="p-2 rounded-xl bg-indigo-500/15 text-indigo-400">
              <Gauge className="w-5 h-5" />
            </div>
          </div>
          <div className="text-2xl font-black text-white">0 km/h</div>
          <div className="mt-2 flex items-center text-xs text-slate-400 font-medium">
            <span className="w-2 h-2 rounded-full bg-amber-400 mr-1.5"></span>
            <span>Ignition Standby • GPS Ready</span>
          </div>
        </div>
      </div>

      {/* Next Stop Alert Card */}
      <div className="p-5 rounded-2xl bg-slate-900/90 border border-amber-500/30 shadow-lg flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div className="flex items-center space-x-4">
          <div className="w-12 h-12 rounded-2xl bg-amber-500/20 text-amber-400 flex items-center justify-center shrink-0">
            <MapPin className="w-6 h-6 animate-pulse" />
          </div>
          <div>
            <span className="text-xs font-bold uppercase tracking-wider text-amber-400">
              Corridor Waypoint Schedule
            </span>
            <h3 className="text-lg font-bold text-white">
              Stop #{routeStops[currentStopIndex]?.id}: {routeStops[currentStopIndex]?.name}
            </h3>
            <p className="text-xs text-slate-400">
              Scheduled stop on Route 750 • Advance waypoint manually or sync via vehicle GPS module
            </p>
          </div>
        </div>

        <div className="flex items-center space-x-3">
          <button
            onClick={() => setCurrentStopIndex((prev) => (prev < 6 ? prev + 1 : 0))}
            className="px-4 py-2.5 rounded-xl bg-amber-500 hover:bg-amber-400 text-slate-950 font-bold text-xs shadow-lg shadow-amber-500/20 transition-all cursor-pointer"
          >
            Advance to Next Stop
          </button>
        </div>
      </div>

      {/* Route 750 Timeline / Station Progress */}
      <div className="rounded-2xl bg-slate-900/80 border border-slate-800 shadow-xl p-6">
        <div className="flex items-center justify-between mb-6">
          <div>
            <h2 className="text-lg font-bold text-white">Route 750 Station Sequence</h2>
            <p className="text-xs text-slate-400">
              Complete scheduled waypoint progression from Colombo Fort to Athurugiriya
            </p>
          </div>
          <span className="px-3 py-1 rounded-full text-xs font-semibold bg-slate-800 text-slate-300 border border-slate-700">
            7 Official Stops
          </span>
        </div>

        <div className="space-y-3">
          {routeStops.map((stop, idx) => {
            const isCurrent = idx === currentStopIndex;
            const isPast = idx < currentStopIndex;

            return (
              <div
                key={stop.id}
                className={`p-3.5 rounded-xl border transition-all flex items-center justify-between ${
                  isCurrent
                    ? 'bg-amber-500/10 border-amber-500/40 text-white shadow-md'
                    : isPast
                    ? 'bg-slate-950/40 border-slate-800/80 text-slate-400'
                    : 'bg-slate-950/20 border-slate-800/40 text-slate-500'
                }`}
              >
                <div className="flex items-center space-x-3">
                  <div
                    className={`w-7 h-7 rounded-lg flex items-center justify-center font-bold text-xs ${
                      isCurrent
                        ? 'bg-amber-500 text-slate-950 shadow-md shadow-amber-500/20'
                        : isPast
                        ? 'bg-emerald-500/20 text-emerald-400'
                        : 'bg-slate-800 text-slate-500'
                    }`}
                  >
                    {isPast ? <Check className="w-4 h-4" /> : stop.id}
                  </div>
                  <div>
                    <span
                      className={`text-sm font-semibold ${
                        isCurrent ? 'text-amber-300 font-bold' : isPast ? 'text-slate-300' : 'text-slate-400'
                      }`}
                    >
                      {stop.name}
                    </span>
                    <span className="text-[11px] font-mono text-slate-500 ml-2">({stop.code})</span>
                  </div>
                </div>

                <div className="flex items-center space-x-3 text-xs">
                  <span className="font-mono text-slate-400">{stop.dist}</span>
                  <span
                    className={`px-2.5 py-0.5 rounded-md font-semibold text-[11px] ${
                      isCurrent
                        ? 'bg-amber-500/20 text-amber-300 border border-amber-500/30 animate-pulse'
                        : isPast
                        ? 'bg-slate-800 text-slate-400'
                        : 'bg-slate-900 text-slate-600'
                    }`}
                  >
                    {isCurrent ? 'Current Station' : isPast ? 'Cleared' : 'Upcoming'}
                  </span>
                </div>
              </div>
            );
          })}
        </div>
      </div>

      {/* =====================================================================
          Change / First-Time Password Setup Modal
      ====================================================================== */}
      {isPasswordModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/85 backdrop-blur-sm animate-fadeIn">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl w-full max-w-md p-6 shadow-2xl space-y-4">
            <div className="flex items-center justify-between border-b border-slate-800 pb-3">
              <div className="flex items-center space-x-2">
                <div className="w-8 h-8 rounded-lg bg-amber-500/20 text-amber-400 flex items-center justify-center">
                  <KeyRound className="w-4 h-4" />
                </div>
                <h3 className="font-bold text-base text-white">
                  {driver?.mustChangePassword ? 'First-Time Shift Activation' : 'Change Shift Password'}
                </h3>
              </div>
              {!driver?.mustChangePassword && (
                <button
                  onClick={() => setIsPasswordModalOpen(false)}
                  className="p-1 rounded-lg text-slate-400 hover:text-white cursor-pointer"
                >
                  <X className="w-4 h-4" />
                </button>
              )}
            </div>

            {driver?.mustChangePassword && (
              <div className="p-3.5 rounded-2xl bg-amber-500/10 border border-amber-500/30 text-amber-300 text-xs flex items-start space-x-2.5">
                <ShieldCheck className="w-4 h-4 shrink-0 text-amber-400 mt-0.5" />
                <div>
                  <span className="font-bold block text-white">Required Onboarding Security Step</span>
                  You logged in using a temporary dispatch password. For transit safety and compliance, please set your private permanent password before operating.
                </div>
              </div>
            )}

            {passwordError && (
              <div className="p-3 rounded-xl bg-rose-500/10 border border-rose-500/30 text-rose-300 text-xs">
                {passwordError}
              </div>
            )}

            <form onSubmit={handleChangePasswordSubmit} className="space-y-3.5">
              <div>
                <label className="block text-xs font-semibold text-slate-300 mb-1">
                  Current (Temporary) Password
                </label>
                <input
                  type="password"
                  value={passwordForm.currentPassword}
                  onChange={(e) =>
                    setPasswordForm({ ...passwordForm, currentPassword: e.target.value })
                  }
                  placeholder="Enter current temporary password (e.g. Driver@123)"
                  className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white focus:outline-none focus:border-amber-500 font-mono"
                  required
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-300 mb-1">
                  New Private Password (min 6 characters)
                </label>
                <input
                  type="password"
                  value={passwordForm.newPassword}
                  onChange={(e) =>
                    setPasswordForm({ ...passwordForm, newPassword: e.target.value })
                  }
                  placeholder="Enter your new permanent password"
                  className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white focus:outline-none focus:border-amber-500 font-mono"
                  required
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-300 mb-1">
                  Confirm New Password
                </label>
                <input
                  type="password"
                  value={passwordForm.confirmPassword}
                  onChange={(e) =>
                    setPasswordForm({ ...passwordForm, confirmPassword: e.target.value })
                  }
                  placeholder="Repeat your new permanent password"
                  className="w-full px-3.5 py-2.5 rounded-xl bg-slate-950 border border-slate-800 text-sm text-white focus:outline-none focus:border-amber-500 font-mono"
                  required
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-800">
                {!driver?.mustChangePassword && (
                  <button
                    type="button"
                    onClick={() => setIsPasswordModalOpen(false)}
                    className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-xs font-semibold text-slate-300 cursor-pointer"
                  >
                    Cancel
                  </button>
                )}
                <button
                  type="submit"
                  disabled={passwordSubmitting}
                  className="px-4 py-2 rounded-xl bg-amber-500 hover:bg-amber-400 text-slate-950 font-bold text-xs shadow-lg shadow-amber-500/20 cursor-pointer disabled:opacity-50"
                >
                  {passwordSubmitting
                    ? 'Activating...'
                    : driver?.mustChangePassword
                    ? 'Set Password & Activate Shift'
                    : 'Update Password'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

