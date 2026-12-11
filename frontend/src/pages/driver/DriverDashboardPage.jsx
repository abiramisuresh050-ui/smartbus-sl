import React, { useState, useEffect } from 'react';
import { useDriverAuth } from '../../contexts/DriverAuthContext';
import useDriverGpsBroadcast from '../../hooks/useDriverGpsBroadcast';
import driverTripService from '../../services/driverTripService';
import incidentService from '../../services/incidentService';
import { rosterService } from '../../services/rosterService';
import telemetryService from '../../services/telemetryService';
import {
  Bus,
  MapPin,
  Users,
  Navigation,
  Clock,
  CheckCircle2,
  AlertTriangle,
  RefreshCw,
  RotateCcw,
  KeyRound,
  X,
  Check,
  Radio,
  Activity,
  Play,
  Square,
  UserPlus,
  UserMinus,
  ArrowRight,
  Milestone,
  Flag,
  Zap,
  ShieldAlert,
  CalendarCheck,
} from 'lucide-react';

const GPS_CHIP_STYLES = {
  acquiring: 'bg-amber-500/20 text-amber-400 border-amber-500/40',
  live: 'bg-emerald-500/20 text-emerald-400 border-emerald-500/40',
  denied: 'bg-rose-500/20 text-rose-400 border-rose-500/40',
  error: 'bg-rose-500/20 text-rose-400 border-rose-500/40',
};

function GpsStatusChip({ gps }) {
  let label = 'GPS: Acquiring…';
  if (gps.status === 'live') {
    const accuracy = gps.accuracy ? ` (±${Math.round(gps.accuracy)} m)` : '';
    label = `GPS Live · ${gps.lastSentAt.toLocaleTimeString()}${accuracy}`;
  } else if (gps.status === 'denied') {
    label = 'GPS: Permission denied';
  } else if (gps.status === 'error') {
    label = `GPS error: ${gps.error}`;
  }

  return (
    <div
      role="status"
      title={gps.error || undefined}
      className={`inline-flex items-center space-x-2 px-4 py-2.5 rounded-2xl text-xs font-bold border ${
        GPS_CHIP_STYLES[gps.status] || GPS_CHIP_STYLES.acquiring
      }`}
    >
      <Navigation className="w-3.5 h-3.5 shrink-0" />
      <span>{label}</span>
    </div>
  );
}

export default function DriverDashboardPage() {
  const { driver, refreshProfile, changePassword } = useDriverAuth();
  const [loading, setLoading] = useState(true);
  const [actionLoading, setActionLoading] = useState(false);
  const [activeTrip, setActiveTrip] = useState(null);
  const [schedules, setSchedules] = useState([]);
  const [feedback, setFeedback] = useState({ type: null, message: null });
  const gps = useDriverGpsBroadcast(activeTrip?.scheduleId);

  // Shift Attendance State
  const [todayShift, setTodayShift] = useState(null);
  const [attendanceLoading, setAttendanceLoading] = useState(false);
  const [dutyTimer, setDutyTimer] = useState(null);

  // Password Modal State
  const [isPasswordModalOpen, setIsPasswordModalOpen] = useState(false);
  const [passwordForm, setPasswordForm] = useState({
    currentPassword: '',
    newPassword: '',
    confirmPassword: '',
  });
  const [passwordError, setPasswordError] = useState('');
  const [passwordSubmitting, setPasswordSubmitting] = useState(false);

  // Emergency SOS State
  const [isSosConfirmOpen, setIsSosConfirmOpen] = useState(false);
  const [sosSending, setSosSending] = useState(false);

  const handleTriggerSos = async () => {
    setSosSending(true);
    try {
      let coords = {};
      if (navigator.geolocation) {
        try {
          const pos = await new Promise((resolve, reject) => {
            navigator.geolocation.getCurrentPosition(resolve, reject, { timeout: 4000 });
          });
          coords = {
            latitude: pos.coords.latitude,
            longitude: pos.coords.longitude,
          };
        } catch (e) {
          console.warn('Geolocation unavailable for SOS:', e);
        }
      }

      await incidentService.triggerSos(coords);
      setFeedback({
        type: 'error',
        message: '🚨 EMERGENCY SOS SENT TO FLEET DISPATCH!',
      });
      setIsSosConfirmOpen(false);
    } catch (err) {
      console.error('Failed to trigger SOS:', err);
      setFeedback({ type: 'error', message: 'Failed to transmit SOS distress signal.' });
    } finally {
      setSosSending(false);
    }
  };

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

  // Auto-dismiss feedback
  useEffect(() => {
    if (feedback.message) {
      const timer = setTimeout(() => {
        setFeedback({ type: null, message: null });
      }, 4000);
      return () => clearTimeout(timer);
    }
  }, [feedback]);

  // Fetch active trip and schedules
  const fetchTripData = async (isBackground = false) => {
    if (!isBackground) setLoading(true);
    try {
      const [currentRes, schedulesRes, shiftRes] = await Promise.all([
        driverTripService.getCurrentTrip(),
        driverTripService.getSchedules(),
        rosterService.getDriverTodayShift().catch(() => null),
      ]);

      if (currentRes.hasActiveTrip && currentRes.trip) {
        setActiveTrip(currentRes.trip);
      } else {
        setActiveTrip(null);
      }
      setSchedules(schedulesRes || []);
      if (shiftRes) {
        setTodayShift(shiftRes);
      }
    } catch (err) {
      console.error('Failed to load driver trip data:', err);
      if (!isBackground) {
        setFeedback({
          type: 'error',
          message: 'Could not fetch shift trip data. Please verify your connection.',
        });
      }
    } finally {
      if (!isBackground) setLoading(false);
    }
  };

  useEffect(() => {
    fetchTripData();
  }, []);

  // Periodic polling for active trip sync every 8 seconds
  useEffect(() => {
    if (!activeTrip) return;
    const interval = setInterval(() => {
      fetchTripData(true);
    }, 8000);
    return () => clearInterval(interval);
  }, [activeTrip]);

  // Periodic duty duration timer
  useEffect(() => {
    if (!todayShift?.clockInAtUtc || todayShift.status !== 'ClockedIn') {
      setDutyTimer(null);
      return;
    }
    const updateDuty = () => {
      const clockIn = new Date(todayShift.clockInAtUtc).getTime();
      const now = Date.now();
      const diffMs = Math.max(0, now - clockIn);
      const diffMins = Math.floor(diffMs / 60000);
      const hours = Math.floor(diffMins / 60);
      const mins = diffMins % 60;
      setDutyTimer(`${String(hours).padStart(2, '0')}h ${String(mins).padStart(2, '0')}m`);
    };
    updateDuty();
    const interval = setInterval(updateDuty, 10000);
    return () => clearInterval(interval);
  }, [todayShift]);

  const handleClockIn = async () => {
    setAttendanceLoading(true);
    try {
      const res = await rosterService.driverClockIn({ attendanceMethod: 'MobileCockpit' });
      setFeedback({ type: 'success', message: res.message || 'Clocked in successfully!' });
      await fetchTripData(true);
    } catch (err) {
      console.error('Clock in error:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Failed to clock in.',
      });
    } finally {
      setAttendanceLoading(false);
    }
  };

  const handleClockOut = async () => {
    if (!window.confirm('Are you sure you want to clock out and conclude your duty shift?')) return;
    setAttendanceLoading(true);
    try {
      const res = await rosterService.driverClockOut();
      setFeedback({
        type: 'success',
        message: `Shift ended: ${res.totalHoursWorked || '0'} hrs logged (+${res.overtimeHours || '0'}h overtime).`,
      });
      await fetchTripData(true);
    } catch (err) {
      console.error('Clock out error:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Failed to clock out.',
      });
    } finally {
      setAttendanceLoading(false);
    }
  };

  // -------------------------------------------------------------------------
  // TRIP EXECUTION ACTIONS
  // -------------------------------------------------------------------------
  const handleStartTrip = async (scheduleId) => {
    setActionLoading(true);
    try {
      const res = await driverTripService.startTrip(scheduleId);
      setActiveTrip(res.trip);
      setFeedback({
        type: 'success',
        message: res.message || 'Shift trip started!',
      });
      await fetchTripData(true);
    } catch (err) {
      console.error('Failed to start trip:', err);
      const msg = err.response?.data?.message || 'Could not start trip.';
      setFeedback({ type: 'error', message: msg });
    } finally {
      setActionLoading(false);
    }
  };

  const handleAdvanceStop = async () => {
    if (!activeTrip) return;
    setActionLoading(true);
    try {
      const res = await driverTripService.advanceStop(activeTrip.scheduleId);
      setActiveTrip(res.trip);
      setFeedback({
        type: 'success',
        message: res.message || 'Arrived at next station waypoint!',
      });
    } catch (err) {
      console.error('Failed to advance waypoint stop:', err);
      const msg = err.response?.data?.message || 'Failed to advance stop.';
      setFeedback({ type: 'error', message: msg });
    } finally {
      setActionLoading(false);
    }
  };

  const handlePassengerCountChange = async (inCount, outCount) => {
    if (!activeTrip) return;
    try {
      const res = await driverTripService.recordPassengerCount(
        activeTrip.scheduleId,
        inCount,
        outCount
      );
      setActiveTrip((prev) => ({
        ...prev,
        currentOccupancy: res.currentOccupancy,
        occupancyRate: res.occupancyRate,
        crowdLevel: res.crowdLevel,
        totalBoarded: res.totalBoarded,
        totalAlighted: res.totalAlighted,
      }));
    } catch (err) {
      console.error('Failed to update passenger count:', err);
      setFeedback({ type: 'error', message: 'Could not record passenger count.' });
    }
  };

  const handleTerminalResetOccupancy = async () => {
    if (!activeTrip || !activeTrip.busId) return;
    if (!window.confirm(`Reset passenger count to 0 for bus ${activeTrip.busRegistrationNumber || activeTrip.busId} at terminal turnaround?`)) return;

    setActionLoading(true);
    try {
      await telemetryService.resetBusOccupancy(activeTrip.busId);
      setActiveTrip((prev) => ({
        ...prev,
        currentOccupancy: 0,
        occupancyRate: 0,
        crowdLevel: 'Low',
      }));
      setFeedback({
        type: 'success',
        message: 'Onboard occupancy reset to 0 for terminal turnaround calibration.',
      });
    } catch (err) {
      console.error('Failed to reset bus occupancy:', err);
      setFeedback({ type: 'error', message: 'Could not reset bus occupancy.' });
    } finally {
      setActionLoading(false);
    }
  };

  const handleCompleteTrip = async () => {
    if (!activeTrip) return;
    if (!window.confirm('Are you sure you want to complete and end this scheduled run?')) return;

    setActionLoading(true);
    try {
      const res = await driverTripService.completeTrip(activeTrip.scheduleId);
      setFeedback({
        type: 'success',
        message: res.message || 'Trip completed successfully! Shift logs recorded.',
      });
      setActiveTrip(null);
      await fetchTripData(true);
    } catch (err) {
      console.error('Failed to complete trip:', err);
      const msg = err.response?.data?.message || 'Could not complete trip.';
      setFeedback({ type: 'error', message: msg });
    } finally {
      setActionLoading(false);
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

  const getCrowdBadge = (crowd) => {
    switch (crowd) {
      case 'Full':
        return 'bg-rose-500/20 text-rose-400 border-rose-500/40';
      case 'High':
        return 'bg-orange-500/20 text-orange-400 border-orange-500/40';
      case 'Medium':
        return 'bg-amber-500/20 text-amber-400 border-amber-500/40';
      case 'Low':
      default:
        return 'bg-emerald-500/20 text-emerald-400 border-emerald-500/40';
    }
  };

  return (
    <div className="space-y-6 max-w-7xl mx-auto font-sans pb-12">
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

      {/* Top Welcome / Driver Duty Banner */}
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-5 p-6 rounded-3xl bg-gradient-to-r from-slate-900 via-slate-900 to-amber-950/30 border border-slate-800 shadow-xl">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-amber-500/15 text-amber-300 text-xs font-semibold border border-amber-500/30 mb-3">
            <Radio className="w-3.5 h-3.5 mr-1 text-amber-400 animate-pulse" />
            <span>Driver Cockpit & Trip Console</span>
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-white">
            Captain {driver?.fullName || 'Transit Driver'}
          </h1>
          <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-slate-400 mt-2 font-mono">
            <span>Badge: <strong className="text-white">{driver?.driverNumber}</strong></span>
            <span>•</span>
            <span>Assigned Bus: <strong className="text-amber-400">{driver?.assignedBusRegistration || 'ND-1001'}</strong></span>
            <span>•</span>
            <span>Corridor: <strong className="text-sky-400">{driver?.assignedRouteName || 'Transit Route'}</strong></span>
          </div>
        </div>

        {/* Action Buttons */}
        <div className="flex flex-wrap items-center gap-3">
          <div
            className={`inline-flex items-center space-x-2 px-4 py-2.5 rounded-2xl text-xs font-bold border ${
              activeTrip
                ? 'bg-emerald-500/20 text-emerald-400 border-emerald-500/40 shadow-lg shadow-emerald-500/10'
                : 'bg-slate-800 text-slate-400 border-slate-700'
            }`}
          >
            <span
              className={`w-2 h-2 rounded-full ${
                activeTrip ? 'bg-emerald-400 animate-ping' : 'bg-slate-500'
              }`}
            ></span>
            <span>{activeTrip ? 'Trip In Progress' : 'Standby / Station'}</span>
          </div>

          {activeTrip && <GpsStatusChip gps={gps} />}

          <button
            onClick={() => fetchTripData(false)}
            disabled={loading}
            className="p-2.5 rounded-2xl bg-slate-800 hover:bg-slate-700 text-slate-300 border border-slate-700 transition cursor-pointer disabled:opacity-50"
            title="Refresh Shift Telemetry"
          >
            <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin text-amber-400' : ''}`} />
          </button>

          <button
            onClick={() => setIsPasswordModalOpen(true)}
            className="inline-flex items-center space-x-2 px-3.5 py-2.5 rounded-2xl bg-slate-800 hover:bg-slate-700 text-slate-200 border border-slate-700 text-xs font-semibold cursor-pointer transition"
          >
            <KeyRound className="w-3.5 h-3.5 text-amber-400" />
            <span>Security</span>
          </button>

          {/* Emergency SOS Panic Distress Button */}
          <button
            onClick={() => setIsSosConfirmOpen(true)}
            className="inline-flex items-center space-x-1.5 px-3.5 py-2.5 rounded-2xl bg-rose-600/20 hover:bg-rose-600 text-rose-300 hover:text-white border border-rose-500/40 text-xs font-black cursor-pointer transition shadow-lg shadow-rose-600/20"
            title="Trigger Emergency SOS Panic Signal"
          >
            <ShieldAlert className="w-4 h-4 text-rose-400" />
            <span>SOS</span>
          </button>
        </div>
      </div>

      {/* Temporary Password Notice */}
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
            className="px-3.5 py-2 rounded-xl bg-amber-500 hover:bg-amber-400 text-slate-950 font-bold transition cursor-pointer self-start sm:self-auto shrink-0"
          >
            Set Password Now
          </button>
        </div>
      )}

      {/* Driver Daily Shift & Cockpit Attendance Banner */}
      <div className="p-5 rounded-3xl bg-slate-900 border border-slate-800 shadow-xl flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div className="flex items-center space-x-4">
          <div
            className={`w-12 h-12 rounded-2xl flex items-center justify-center shrink-0 border ${
              todayShift?.status === 'ClockedIn'
                ? 'bg-emerald-500/15 border-emerald-500/30 text-emerald-400'
                : todayShift?.status === 'Completed'
                ? 'bg-sky-500/15 border-sky-500/30 text-sky-400'
                : 'bg-amber-500/15 border-amber-500/30 text-amber-400'
            }`}
          >
            <CalendarCheck className="w-6 h-6" />
          </div>

          <div>
            <div className="flex items-center space-x-2">
              <span className="text-xs font-bold uppercase tracking-wider text-slate-400">
                Daily Shift Status:
              </span>
              <span
                className={`inline-flex items-center px-2 py-0.5 rounded-md text-xs font-bold border ${
                  todayShift?.status === 'ClockedIn'
                    ? 'bg-emerald-500/20 text-emerald-400 border-emerald-500/30'
                    : todayShift?.status === 'Completed'
                    ? 'bg-sky-500/20 text-sky-400 border-sky-500/30'
                    : 'bg-amber-500/20 text-amber-400 border-amber-500/30'
                }`}
              >
                {todayShift?.status === 'ClockedIn' && (
                  <span className="w-1.5 h-1.5 rounded-full bg-emerald-400 animate-pulse mr-1"></span>
                )}
                {todayShift?.status || 'Scheduled'}
              </span>
            </div>

            <div className="text-base font-extrabold text-white mt-0.5 flex flex-wrap items-center gap-2">
              <span>{todayShift?.shiftType ? todayShift.shiftType.replace('Shift', ' Shift') : 'Morning Shift (06:00 - 14:00)'}</span>
              {todayShift?.status === 'ClockedIn' && dutyTimer && (
                <span className="text-emerald-400 font-mono text-xs bg-emerald-500/10 px-2.5 py-0.5 rounded-lg border border-emerald-500/20">
                  ⏱ Active Duty: {dutyTimer}
                </span>
              )}
            </div>

            <div className="text-xs text-slate-400 flex flex-wrap items-center gap-x-3 gap-y-0.5 mt-1 font-mono">
              <span>Bus: <strong className="text-amber-400">{todayShift?.assignedBusRegistration || driver?.assignedBusRegistration || 'Assigned Bus'}</strong></span>
              {todayShift?.assignedRouteNumber && (
                <>
                  <span>•</span>
                  <span>Route: <strong className="text-sky-400">{todayShift.assignedRouteNumber}</strong></span>
                </>
              )}
              {todayShift?.totalHoursWorked && (
                <>
                  <span>•</span>
                  <span>Hours Worked: <strong className="text-white">{todayShift.totalHoursWorked}h</strong></span>
                </>
              )}
              {todayShift?.overtimeHours > 0 && (
                <>
                  <span>•</span>
                  <span className="text-amber-400 font-bold">Overtime: +{todayShift.overtimeHours}h</span>
                </>
              )}
            </div>
          </div>
        </div>

        <div className="flex items-center gap-3 self-end md:self-auto shrink-0">
          {todayShift?.status === 'ClockedIn' ? (
            <button
              onClick={handleClockOut}
              disabled={attendanceLoading}
              className="inline-flex items-center space-x-2 px-5 py-2.5 rounded-2xl bg-rose-600/20 hover:bg-rose-600 text-rose-300 hover:text-white border border-rose-500/40 text-xs font-bold transition shadow-lg shadow-rose-600/20 cursor-pointer disabled:opacity-50"
            >
              <Clock className="w-4 h-4 text-rose-400" />
              <span>{attendanceLoading ? 'Concluding...' : 'Clock Out (Conclude Shift)'}</span>
            </button>
          ) : todayShift?.status === 'Completed' ? (
            <div className="flex items-center space-x-2 px-4 py-2 rounded-xl bg-slate-800 text-xs text-slate-300 border border-slate-700">
              <CheckCircle2 className="w-4 h-4 text-sky-400" />
              <span>Shift Concluded ({todayShift.totalHoursWorked || '8'}h logged)</span>
            </div>
          ) : (
            <button
              onClick={handleClockIn}
              disabled={attendanceLoading}
              className="inline-flex items-center space-x-2 px-5 py-2.5 rounded-2xl bg-emerald-600 hover:bg-emerald-500 text-white text-xs font-bold transition shadow-lg shadow-emerald-600/30 cursor-pointer disabled:opacity-50"
            >
              <CalendarCheck className="w-4 h-4" />
              <span>{attendanceLoading ? 'Checking in...' : 'Clock In (Begin Shift)'}</span>
            </button>
          )}
        </div>
      </div>

      {/* ===================================================================== */}
      {/* ACTIVE TRIP COCKPIT (WHEN A TRIP IS RUNNING)                         */}
      {/* ===================================================================== */}
      {activeTrip ? (
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          {/* Left 2 Cols: Waypoint Station Progression & Active Trip Header */}
          <div className="lg:col-span-2 space-y-6">
            {/* Active Run Banner */}
            <div className="bg-slate-900 border border-emerald-500/40 rounded-3xl p-6 shadow-2xl relative overflow-hidden">
              <div className="absolute top-0 right-0 w-64 h-64 bg-emerald-500/5 rounded-full blur-3xl pointer-events-none"></div>

              <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 mb-4 pb-4 border-b border-slate-800">
                <div className="flex items-center space-x-3">
                  <div className="w-10 h-10 rounded-2xl bg-emerald-500/20 text-emerald-400 flex items-center justify-center font-extrabold text-sm border border-emerald-500/30">
                    R-{activeTrip.routeNumber}
                  </div>
                  <div>
                    <div className="text-lg font-extrabold text-white flex items-center space-x-2">
                      <span>{activeTrip.origin}</span>
                      <ArrowRight className="w-4 h-4 text-emerald-400 shrink-0" />
                      <span>{activeTrip.destination}</span>
                    </div>
                    <div className="text-xs text-slate-400 font-mono">
                      Direction: <strong className="text-emerald-400">{activeTrip.direction}</strong> •{' '}
                      {activeTrip.tripType} Service
                    </div>
                  </div>
                </div>

                <button
                  onClick={handleCompleteTrip}
                  disabled={actionLoading}
                  className="flex items-center space-x-2 px-4 py-2.5 rounded-2xl bg-rose-600/90 hover:bg-rose-600 text-white font-bold text-xs shadow-lg shadow-rose-600/20 transition active:scale-95 disabled:opacity-50 self-start sm:self-auto"
                >
                  <Square className="w-3.5 h-3.5 fill-current" />
                  <span>End / Complete Run</span>
                </button>
              </div>

              {/* Waypoint Advance Control Hero */}
              <div className="bg-slate-950/70 border border-slate-800 rounded-2xl p-5 mb-5 flex flex-col md:flex-row md:items-center justify-between gap-4">
                <div className="space-y-1">
                  <div className="text-[11px] font-bold uppercase tracking-wider text-slate-400 flex items-center space-x-1.5">
                    <Milestone className="w-3.5 h-3.5 text-emerald-400" />
                    <span>Current Station Stop</span>
                  </div>
                  <div className="text-xl font-extrabold text-white">
                    {activeTrip.currentStopName || `Station #${activeTrip.currentStopSequence}`}
                  </div>
                  <div className="text-xs text-slate-400 flex items-center space-x-2">
                    <span>Next Station:</span>
                    <strong className="text-sky-400">
                      {activeTrip.nextStopName || 'Approaching Terminal'}
                    </strong>
                  </div>
                </div>

                {activeTrip.isAtTerminalStop ? (
                  <div className="px-5 py-3 rounded-2xl bg-emerald-950/60 border border-emerald-500/50 text-emerald-300 font-bold text-sm flex items-center space-x-2">
                    <Flag className="w-4 h-4 text-emerald-400" />
                    <span>Terminal Destination Reached!</span>
                  </div>
                ) : (
                  <button
                    onClick={handleAdvanceStop}
                    disabled={actionLoading}
                    className="flex items-center justify-center space-x-2.5 px-6 py-4 rounded-2xl bg-gradient-to-r from-emerald-500 to-teal-400 hover:from-emerald-400 hover:to-teal-300 text-slate-950 font-black text-sm shadow-xl shadow-emerald-500/25 transition active:scale-95 disabled:opacity-50"
                  >
                    {actionLoading ? (
                      <RefreshCw className="w-4 h-4 animate-spin" />
                    ) : (
                      <Navigation className="w-4 h-4 fill-current" />
                    )}
                    <span>Arrive at Next Station Stop →</span>
                  </button>
                )}
              </div>

              {/* Waypoint Station Track */}
              <div>
                <div className="text-xs font-bold uppercase tracking-wider text-slate-400 mb-3 flex items-center justify-between">
                  <span>Corridor Waypoint Progression ({activeTrip.allStops.length} Stops)</span>
                  <span className="text-[10px] font-mono text-emerald-400">
                    Stop #{activeTrip.currentStopSequence} of {activeTrip.allStops.length}
                  </span>
                </div>

                <div className="space-y-2">
                  {activeTrip.allStops.map((st) => (
                    <div
                      key={st.stopId}
                      className={`flex items-center justify-between p-3 rounded-xl border transition ${
                        st.isCurrent
                          ? 'bg-emerald-950/40 border-emerald-500 text-white shadow-lg shadow-emerald-500/10'
                          : st.isVisited
                          ? 'bg-slate-950/40 border-slate-800/80 text-slate-400 opacity-60'
                          : 'bg-slate-950/60 border-slate-800 text-slate-300'
                      }`}
                    >
                      <div className="flex items-center space-x-3">
                        <div
                          className={`w-6 h-6 rounded-lg flex items-center justify-center font-mono text-xs font-bold ${
                            st.isCurrent
                              ? 'bg-emerald-500 text-slate-950'
                              : st.isVisited
                              ? 'bg-slate-800 text-emerald-400'
                              : 'bg-slate-800 text-slate-400'
                          }`}
                        >
                          {st.isVisited ? <Check className="w-3.5 h-3.5 stroke-[3]" /> : st.sequenceOrder}
                        </div>
                        <div>
                          <div className={`text-xs font-bold ${st.isCurrent ? 'text-white' : ''}`}>
                            {st.name}
                          </div>
                          <div className="text-[10px] text-slate-500 font-mono">
                            Lat: {parseFloat(st.latitude).toFixed(4)}, Lng: {parseFloat(st.longitude).toFixed(4)}
                          </div>
                        </div>
                      </div>

                      <div>
                        {st.isCurrent && (
                          <span className="px-2 py-0.5 rounded-full bg-emerald-500/20 text-emerald-400 border border-emerald-500/40 text-[10px] font-extrabold uppercase">
                            Current Stop
                          </span>
                        )}
                        {st.isVisited && (
                          <span className="text-[10px] text-slate-500 font-medium">Passed</span>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            </div>
          </div>

          {/* Right Col: Passenger Boarding Counter & Telemetry Meter */}
          <div className="space-y-6">
            {/* Passenger Boarding Counter Card */}
            <div className="bg-slate-900 border border-slate-800 rounded-3xl p-6 shadow-2xl flex flex-col justify-between">
              <div>
                <div className="flex items-center justify-between mb-4 pb-3 border-b border-slate-800">
                  <div className="flex items-center space-x-2">
                    <Users className="w-4 h-4 text-emerald-400" />
                    <h3 className="font-bold text-white text-sm">Passenger Counter</h3>
                  </div>
                  <span
                    className={`text-[10px] font-extrabold px-2.5 py-0.5 rounded-full border ${getCrowdBadge(
                      activeTrip.crowdLevel
                    )}`}
                  >
                    {activeTrip.crowdLevel} Crowd
                  </span>
                </div>

                {/* Big Number Occupancy Display */}
                <div className="bg-slate-950/80 border border-slate-800 rounded-2xl p-6 text-center mb-5">
                  <div className="text-[10px] font-bold uppercase tracking-wider text-slate-400 mb-1">
                    Passengers Onboard
                  </div>
                  <div className="text-5xl font-black text-white font-mono tracking-tight mb-2">
                    {activeTrip.currentOccupancy}
                    <span className="text-xl text-slate-500 font-normal"> / {activeTrip.busCapacity}</span>
                  </div>

                  {/* Progress bar */}
                  <div className="w-full bg-slate-800 h-2.5 rounded-full overflow-hidden mb-2">
                    <div
                      className={`h-full transition-all duration-300 ${
                        activeTrip.occupancyRate >= 90
                          ? 'bg-rose-500'
                          : activeTrip.occupancyRate >= 70
                          ? 'bg-amber-500'
                          : 'bg-emerald-500'
                      }`}
                      style={{ width: `${Math.min(100, activeTrip.occupancyRate)}%` }}
                    ></div>
                  </div>
                  <div className="text-[11px] text-slate-400 font-mono">
                    {activeTrip.occupancyRate}% of seating capacity
                  </div>
                </div>

                {/* Touch Counter Buttons */}
                <div className="space-y-3 mb-6">
                  {/* Boarding (+In) */}
                  <div>
                    <label className="block text-[11px] font-bold uppercase tracking-wider text-emerald-400 mb-1.5 flex items-center space-x-1">
                      <UserPlus className="w-3 h-3" />
                      <span>Passenger Boarding (+In)</span>
                    </label>
                    <div className="grid grid-cols-3 gap-2">
                      <button
                        onClick={() => handlePassengerCountChange(1, 0)}
                        className="py-3 rounded-xl bg-emerald-500/20 hover:bg-emerald-500 text-emerald-300 hover:text-slate-950 font-black text-sm border border-emerald-500/40 transition active:scale-95 cursor-pointer"
                      >
                        +1
                      </button>
                      <button
                        onClick={() => handlePassengerCountChange(2, 0)}
                        className="py-3 rounded-xl bg-emerald-500/20 hover:bg-emerald-500 text-emerald-300 hover:text-slate-950 font-black text-sm border border-emerald-500/40 transition active:scale-95 cursor-pointer"
                      >
                        +2
                      </button>
                      <button
                        onClick={() => handlePassengerCountChange(5, 0)}
                        className="py-3 rounded-xl bg-emerald-500/30 hover:bg-emerald-500 text-emerald-200 hover:text-slate-950 font-black text-sm border border-emerald-500/50 transition active:scale-95 cursor-pointer"
                      >
                        +5 Quick
                      </button>
                    </div>
                  </div>

                  {/* Alighting (-Out) */}
                  <div>
                    <label className="block text-[11px] font-bold uppercase tracking-wider text-rose-400 mb-1.5 flex items-center space-x-1">
                      <UserMinus className="w-3 h-3" />
                      <span>Passenger Alighting (-Out)</span>
                    </label>
                    <div className="grid grid-cols-3 gap-2">
                      <button
                        onClick={() => handlePassengerCountChange(0, 1)}
                        className="py-3 rounded-xl bg-rose-500/20 hover:bg-rose-500 text-rose-300 hover:text-white font-black text-sm border border-rose-500/40 transition active:scale-95 cursor-pointer"
                      >
                        -1
                      </button>
                      <button
                        onClick={() => handlePassengerCountChange(0, 2)}
                        className="py-3 rounded-xl bg-rose-500/20 hover:bg-rose-500 text-rose-300 hover:text-white font-black text-sm border border-rose-500/40 transition active:scale-95 cursor-pointer"
                      >
                        -2
                      </button>
                      <button
                        onClick={() => handlePassengerCountChange(0, 5)}
                        className="py-3 rounded-xl bg-rose-500/30 hover:bg-rose-500 text-rose-200 hover:text-white font-black text-sm border border-rose-500/50 transition active:scale-95 cursor-pointer"
                      >
                        -5 Quick
                      </button>
                    </div>
                  </div>
                </div>

                {/* Trip Boarding Totals */}
                <div className="grid grid-cols-2 gap-3 bg-slate-950/60 p-3.5 rounded-2xl border border-slate-800 text-center font-mono">
                  <div>
                    <div className="text-[10px] text-slate-500 font-bold uppercase">Total Boarded</div>
                    <div className="text-lg font-extrabold text-emerald-400">+{activeTrip.totalBoarded}</div>
                  </div>
                  <div>
                    <div className="text-[10px] text-slate-500 font-bold uppercase">Total Alighted</div>
                    <div className="text-lg font-extrabold text-slate-300">-{activeTrip.totalAlighted}</div>
                  </div>
                </div>

                {/* Terminal Turnaround Reset Button */}
                <button
                  onClick={handleTerminalResetOccupancy}
                  disabled={actionLoading || activeTrip.currentOccupancy === 0}
                  className="w-full mt-3 py-2.5 px-3 rounded-xl bg-slate-950 hover:bg-slate-800 border border-slate-700/80 text-xs font-bold text-amber-300 hover:text-white transition flex items-center justify-center space-x-2 disabled:opacity-40 disabled:cursor-not-allowed cursor-pointer"
                  title="Zero out the passenger count when arriving at the route terminal"
                >
                  <RotateCcw className="w-3.5 h-3.5 text-amber-400" />
                  <span>Terminal Turnaround Reset (Zero Pax)</span>
                </button>
              </div>
            </div>
          </div>
        </div>
      ) : (
        /* ===================================================================== */
        /* STANDBY / SCHEDULED TRIPS LIST (WHEN NO TRIP IS RUNNING)              */
        /* ===================================================================== */
        <div className="space-y-6">
          <div className="p-8 rounded-3xl bg-slate-900/60 border border-slate-800 text-center max-w-xl mx-auto shadow-2xl">
            <div className="w-16 h-16 rounded-2xl bg-amber-500/10 border border-amber-500/20 text-amber-400 flex items-center justify-center mx-auto mb-4">
              <Bus className="w-8 h-8" />
            </div>
            <h2 className="text-xl font-extrabold text-white mb-2">Ready for Next Scheduled Run</h2>
            <p className="text-xs text-slate-400 leading-relaxed mb-6">
              You are currently on standby. Select an assigned scheduled timetable run below and tap{' '}
              <strong className="text-amber-400">"Start Run"</strong> to begin waypoint tracking and open
              passenger doors.
            </p>
          </div>

          <div>
            <div className="flex items-center justify-between mb-4 px-1">
              <h3 className="text-sm font-bold uppercase tracking-wider text-slate-400 flex items-center space-x-2">
                <Clock className="w-4 h-4 text-amber-400" />
                <span>Today's Assigned Timetable Runs</span>
              </h3>
              <span className="text-xs text-slate-500 font-mono">{schedules.length} Scheduled Trips</span>
            </div>

            {schedules.length === 0 ? (
              <div className="py-12 text-center text-xs text-slate-500 italic bg-slate-900/40 rounded-2xl border border-slate-800">
                No trips scheduled for your bus or badge today. Contact fleet dispatch administration.
              </div>
            ) : (
              <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
                {schedules.map((sch) => {
                  const isCompleted = sch.status === 'Completed';

                  return (
                    <div
                      key={sch.scheduleId}
                      className={`p-5 rounded-2xl border transition flex flex-col justify-between ${
                        isCompleted
                          ? 'bg-slate-950/40 border-slate-800/60 opacity-60'
                          : 'bg-slate-900/80 border-slate-800 hover:border-slate-700 shadow-lg'
                      }`}
                    >
                      <div>
                        {/* Header: Route & Time */}
                        <div className="flex items-start justify-between mb-3">
                          <span className="px-2.5 py-1 rounded-xl bg-sky-500/10 border border-sky-500/20 text-sky-400 font-extrabold text-xs">
                            Route {sch.routeNumber}
                          </span>

                          <div className="text-right">
                            <div className="text-sm font-black text-white font-mono">{sch.departureTime}</div>
                            <div className="text-[10px] text-slate-500">arr ~{sch.arrivalTime}</div>
                          </div>
                        </div>

                        {/* Endpoints */}
                        <div className="text-sm font-bold text-white mb-2 flex items-center space-x-2">
                          <span className="truncate">{sch.origin}</span>
                          <ArrowRight className="w-3.5 h-3.5 text-amber-400 shrink-0" />
                          <span className="truncate">{sch.destination}</span>
                        </div>

                        {/* Specs */}
                        <div className="text-[11px] text-slate-400 space-y-1 mb-4">
                          <div>Direction: <strong className="text-slate-300">{sch.direction}</strong></div>
                          <div>Service: <strong className="text-slate-300">{sch.tripType}</strong></div>
                          <div>Waypoints: <strong className="text-slate-300">{sch.totalStopsCount} Stops</strong></div>
                        </div>
                      </div>

                      {/* Action */}
                      <div>
                        {isCompleted ? (
                          <div className="py-2.5 rounded-xl bg-slate-800/60 text-slate-500 font-bold text-xs text-center border border-slate-800">
                            Run Completed
                          </div>
                        ) : (
                          <button
                            onClick={() => handleStartTrip(sch.scheduleId)}
                            disabled={actionLoading}
                            className="w-full py-2.5 rounded-xl bg-gradient-to-r from-amber-500 to-orange-500 hover:from-amber-400 hover:to-orange-400 text-slate-950 font-black text-xs flex items-center justify-center space-x-2 shadow-lg shadow-amber-500/20 transition active:scale-95 disabled:opacity-50 cursor-pointer"
                          >
                            <Play className="w-3.5 h-3.5 fill-current" />
                            <span>Start Trip Run →</span>
                          </button>
                        )}
                      </div>
                    </div>
                  );
                })}
              </div>
            )}
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* CHANGE PASSWORD MODAL                                                 */}
      {/* ===================================================================== */}
      {isPasswordModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/80 backdrop-blur-sm animate-fade-in">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl w-full max-w-md p-6 shadow-2xl animate-scale-in">
            <div className="flex items-center justify-between mb-4">
              <div className="flex items-center space-x-2.5">
                <div className="w-8 h-8 rounded-lg bg-amber-500/20 text-amber-400 flex items-center justify-center">
                  <KeyRound className="w-4 h-4" />
                </div>
                <h3 className="font-bold text-white text-base">Set Private Password</h3>
              </div>
              {!driver?.mustChangePassword && (
                <button
                  onClick={() => setIsPasswordModalOpen(false)}
                  className="p-1 rounded-lg text-slate-400 hover:text-white"
                >
                  <X className="w-4 h-4" />
                </button>
              )}
            </div>

            {passwordError && (
              <div className="mb-4 p-3 rounded-xl bg-rose-500/15 border border-rose-500/30 text-rose-300 text-xs flex items-center space-x-2">
                <AlertTriangle className="w-4 h-4 shrink-0" />
                <span>{passwordError}</span>
              </div>
            )}

            <form onSubmit={handleChangePasswordSubmit} className="space-y-4">
              <div>
                <label className="block text-xs font-medium text-slate-300 mb-1">
                  Current / Temporary Password
                </label>
                <input
                  type="password"
                  value={passwordForm.currentPassword}
                  onChange={(e) =>
                    setPasswordForm({ ...passwordForm, currentPassword: e.target.value })
                  }
                  placeholder="e.g. Driver@123"
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-sm text-white placeholder-slate-600 focus:outline-none focus:border-amber-500"
                />
              </div>

              <div>
                <label className="block text-xs font-medium text-slate-300 mb-1">
                  New Private Password (min 6 characters)
                </label>
                <input
                  type="password"
                  value={passwordForm.newPassword}
                  onChange={(e) =>
                    setPasswordForm({ ...passwordForm, newPassword: e.target.value })
                  }
                  placeholder="Enter strong password"
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-sm text-white placeholder-slate-600 focus:outline-none focus:border-amber-500"
                />
              </div>

              <div>
                <label className="block text-xs font-medium text-slate-300 mb-1">
                  Confirm New Password
                </label>
                <input
                  type="password"
                  value={passwordForm.confirmPassword}
                  onChange={(e) =>
                    setPasswordForm({ ...passwordForm, confirmPassword: e.target.value })
                  }
                  placeholder="Confirm password"
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3 py-2 text-sm text-white placeholder-slate-600 focus:outline-none focus:border-amber-500"
                />
              </div>

              <div className="pt-2 flex justify-end space-x-2">
                {!driver?.mustChangePassword && (
                  <button
                    type="button"
                    onClick={() => setIsPasswordModalOpen(false)}
                    className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 text-xs font-semibold"
                  >
                    Cancel
                  </button>
                )}
                <button
                  type="submit"
                  disabled={passwordSubmitting}
                  className="px-5 py-2 rounded-xl bg-amber-500 hover:bg-amber-400 text-slate-950 font-bold text-xs flex items-center space-x-1.5 shadow-lg shadow-amber-500/20 disabled:opacity-50"
                >
                  {passwordSubmitting ? <RefreshCw className="w-3.5 h-3.5 animate-spin" /> : null}
                  <span>Activate Password</span>
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* ============================================================== */}
      {/* EMERGENCY SOS PANIC CONFIRMATION MODAL                         */}
      {/* ============================================================== */}
      {isSosConfirmOpen && (
        <div className="fixed inset-0 z-50 bg-slate-950/85 backdrop-blur-md flex items-center justify-center p-4">
          <div className="bg-slate-900 border-2 border-rose-500 rounded-3xl max-w-sm w-full p-6 space-y-4 shadow-2xl text-center animate-fade-in font-sans">
            <div className="w-14 h-14 mx-auto rounded-2xl bg-rose-500/20 text-rose-400 border border-rose-500/30 flex items-center justify-center animate-pulse">
              <ShieldAlert className="w-8 h-8" />
            </div>

            <div>
              <h3 className="text-lg font-black text-white uppercase tracking-wider">
                TRANSMIT EMERGENCY SOS?
              </h3>
              <p className="text-xs text-rose-200/90 mt-1">
                This will send a Critical SOS incident with your bus identifier and GPS coordinates (if available) to the admin incident console.
              </p>
            </div>

            <div className="p-3 rounded-xl bg-slate-950 border border-slate-800 text-left text-xs space-y-1">
              <div className="text-slate-400">Driver: <strong className="text-white">{driver?.fullName}</strong></div>
              <div className="text-slate-400">Assigned Bus: <strong className="text-white">{driver?.assignedBusRegistration || 'Active Shift Bus'}</strong></div>
            </div>

            <div className="pt-2 flex flex-col gap-2">
              <button
                onClick={handleTriggerSos}
                disabled={sosSending}
                className="w-full py-3 rounded-xl bg-rose-600 hover:bg-rose-500 text-white font-black text-xs uppercase tracking-wider shadow-lg shadow-rose-600/40 transition cursor-pointer disabled:opacity-50"
              >
                {sosSending ? 'Transmitting Distress Signal...' : 'CONFIRM & TRANSMIT SOS NOW'}
              </button>

              <button
                onClick={() => setIsSosConfirmOpen(false)}
                disabled={sosSending}
                className="w-full py-2.5 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 font-semibold text-xs transition cursor-pointer"
              >
                Cancel / False Alarm
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
