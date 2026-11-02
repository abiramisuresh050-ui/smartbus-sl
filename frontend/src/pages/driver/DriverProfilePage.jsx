import React, { useState, useEffect } from 'react';
import { driverProfileService } from '../../services/driverProfileService';
import { useDriverAuth } from '../../contexts/DriverAuthContext';
import {
  Bus,
  ShieldCheck,
  CreditCard,
  Phone,
  Mail,
  Lock,
  KeyRound,
  CheckCircle2,
  AlertCircle,
  Save,
  RefreshCw,
  X,
  Route,
  Award,
  IdCard,
  AlertTriangle,
  User,
} from 'lucide-react';

export default function DriverProfilePage() {
  const { driver: contextDriver, updateDriver, refreshProfile: refreshAuthProfile } = useDriverAuth();
  const [profile, setProfile] = useState(null);
  const [loading, setLoading] = useState(true);

  // Profile Form
  const [contactForm, setContactForm] = useState({
    contactNumber: '',
    email: '',
  });
  const [contactSaving, setContactSaving] = useState(false);

  // Password Form
  const [passwordForm, setPasswordForm] = useState({
    currentPassword: '',
    newPassword: '',
    confirmPassword: '',
  });
  const [passwordSaving, setPasswordSaving] = useState(false);

  // Feedback Toast
  const [feedback, setFeedback] = useState({ type: null, message: null });

  const fetchProfile = async () => {
    setLoading(true);
    try {
      const data = await driverProfileService.getProfile();
      setProfile(data);
      setContactForm({
        contactNumber: data.contactNumber || '',
        email: data.email || '',
      });
    } catch (err) {
      console.error('Failed to load driver profile:', err);
      setFeedback({ type: 'error', message: 'Could not load driver profile.' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchProfile();
  }, []);

  const handleUpdateContact = async (e) => {
    e.preventDefault();
    if (!contactForm.contactNumber.trim() || contactForm.contactNumber.trim().length < 9) {
      setFeedback({ type: 'error', message: 'Please provide a valid contact number (at least 9 digits).' });
      return;
    }

    setContactSaving(true);
    try {
      const res = await driverProfileService.updateProfile({
        contactNumber: contactForm.contactNumber.trim(),
        email: contactForm.email.trim() || null,
      });

      setProfile(res.driver);
      updateDriver(res.driver);
      setFeedback({ type: 'success', message: 'Driver contact details updated successfully!' });
    } catch (err) {
      console.error('Failed to update driver profile:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Failed to update contact details.',
      });
    } finally {
      setContactSaving(false);
    }
  };

  const handleChangePassword = async (e) => {
    e.preventDefault();
    if (!passwordForm.currentPassword) {
      setFeedback({ type: 'error', message: 'Please enter your current password.' });
      return;
    }
    if (passwordForm.newPassword.length < 6) {
      setFeedback({ type: 'error', message: 'New password must be at least 6 characters long.' });
      return;
    }
    if (passwordForm.newPassword !== passwordForm.confirmPassword) {
      setFeedback({ type: 'error', message: 'New passwords do not match.' });
      return;
    }

    setPasswordSaving(true);
    try {
      const res = await driverProfileService.changePassword({
        currentPassword: passwordForm.currentPassword,
        newPassword: passwordForm.newPassword,
      });

      setFeedback({ type: 'success', message: res.message || 'Driver password changed successfully!' });
      setPasswordForm({
        currentPassword: '',
        newPassword: '',
        confirmPassword: '',
      });
      await fetchProfile();
      await refreshAuthProfile();
    } catch (err) {
      console.error('Failed to change password:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Failed to change password. Verify your current credentials.',
      });
    } finally {
      setPasswordSaving(false);
    }
  };

  return (
    <div className="space-y-6 max-w-5xl mx-auto font-sans pb-16">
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
      <div className="p-6 rounded-3xl bg-gradient-to-r from-slate-900 via-slate-900 to-amber-950/40 border border-slate-800 shadow-xl flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-amber-500/15 text-amber-300 text-xs font-semibold border border-amber-500/30 mb-3">
            <Award className="w-3.5 h-3.5 mr-1 text-amber-400" />
            <span>Certified Fleet Captain</span>
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-white tracking-tight">
            Captain Profile & Driver Credentials
          </h1>
          <p className="text-slate-400 text-sm mt-1">
            Review certified vehicle license endorsements, dispatch contact phone, and cockpit security credentials.
          </p>
        </div>

        <button
          onClick={fetchProfile}
          disabled={loading}
          className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-2xl bg-slate-800 hover:bg-slate-700 text-slate-200 text-xs font-bold border border-slate-700 transition self-start md:self-auto cursor-pointer"
        >
          <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin text-amber-400' : ''}`} />
          <span>Refresh Details</span>
        </button>
      </div>

      {profile?.mustChangePassword && (
        <div className="p-4 rounded-2xl bg-amber-500/15 border border-amber-500/30 flex items-center justify-between gap-3 text-xs text-amber-200 shadow-lg">
          <div className="flex items-center space-x-2.5">
            <AlertTriangle className="w-5 h-5 text-amber-400 shrink-0" />
            <div>
              <strong className="text-white">Temporary Password Active:</strong> You are currently using a system-generated dispatch password. Please set a private cockpit password below.
            </div>
          </div>
        </div>
      )}

      {loading ? (
        <div className="p-16 text-center text-slate-400 space-y-3">
          <RefreshCw className="w-8 h-8 mx-auto animate-spin text-amber-400" />
          <p className="text-sm">Loading driver profile...</p>
        </div>
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          {/* Left Column: Official Captain License Card */}
          <div className="space-y-6">
            <div className="p-6 rounded-3xl bg-slate-900 border border-slate-800 shadow-xl relative overflow-hidden">
              <div className="absolute top-0 right-0 w-32 h-32 bg-amber-500/10 rounded-full blur-2xl pointer-events-none"></div>

              <div className="text-center pb-6 border-b border-slate-800">
                <div className="w-20 h-20 rounded-3xl bg-gradient-to-tr from-amber-500 to-orange-500 flex items-center justify-center mx-auto text-slate-950 font-black text-2xl shadow-xl shadow-amber-500/20 mb-4">
                  {profile?.fullName ? profile.fullName.charAt(0).toUpperCase() : 'D'}
                </div>
                <h2 className="text-xl font-extrabold text-white">{profile?.fullName}</h2>
                <div className="text-xs text-slate-400 font-mono mt-1">Badge: {profile?.driverNumber}</div>

                <div className="mt-3 inline-flex items-center px-3 py-1 rounded-full text-xs font-bold bg-amber-500/15 text-amber-400 border border-amber-500/30">
                  <ShieldCheck className="w-3.5 h-3.5 mr-1 text-amber-400" />
                  <span>Licensed Passenger Transit Driver</span>
                </div>
              </div>

              <div className="pt-5 space-y-3.5 text-xs text-slate-300">
                <div className="flex items-center justify-between">
                  <span className="text-slate-500 flex items-center gap-1.5">
                    <IdCard className="w-3.5 h-3.5 text-slate-400" /> National ID (NIC)
                  </span>
                  <span className="font-mono text-slate-200">{profile?.nicNumber || 'N/A'}</span>
                </div>

                <div className="flex items-center justify-between">
                  <span className="text-slate-500 flex items-center gap-1.5">
                    <Award className="w-3.5 h-3.5 text-slate-400" /> Driver License No
                  </span>
                  <span className="font-mono text-amber-400 font-bold">{profile?.licenseNumber}</span>
                </div>

                <div className="flex items-center justify-between">
                  <span className="text-slate-500 flex items-center gap-1.5">
                    <Bus className="w-3.5 h-3.5 text-slate-400" /> Assigned Bus
                  </span>
                  <span className="font-bold text-white font-mono">
                    {profile?.assignedBusRegistration || 'Unassigned'}
                  </span>
                </div>

                <div className="flex items-center justify-between">
                  <span className="text-slate-500 flex items-center gap-1.5">
                    <Route className="w-3.5 h-3.5 text-slate-400" /> Assigned Corridor
                  </span>
                  <span className="text-sky-400 font-semibold truncate max-w-[150px]">
                    {profile?.assignedRouteNumber ? `Route ${profile.assignedRouteNumber}` : 'General Fleet'}
                  </span>
                </div>
              </div>
            </div>

            {/* Regulatory Notice Card */}
            <div className="p-5 rounded-3xl bg-slate-900/60 border border-slate-800/80 text-xs text-slate-400 space-y-2">
              <span className="font-bold uppercase tracking-wider text-slate-300 block mb-1">
                Regulatory Endorsements
              </span>
              <p className="text-[11px] text-slate-400 leading-relaxed">
                National Transport Commission (NTC) Sri Lanka commercial passenger endorsement active. All driving telemetry, route compliance, and passenger counts are logged securely.
              </p>
            </div>
          </div>

          {/* Right 2 Columns: Contact Details & Password Change */}
          <div className="lg:col-span-2 space-y-6">
            {/* Dispatch Contact Form */}
            <div className="p-6 rounded-3xl bg-slate-900 border border-slate-800 shadow-xl">
              <div className="flex items-center space-x-3 pb-4 border-b border-slate-800 mb-5">
                <div className="w-9 h-9 rounded-xl bg-amber-500/15 flex items-center justify-center text-amber-400">
                  <Phone className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="font-extrabold text-white text-base">Dispatch Contact Details</h3>
                  <p className="text-xs text-slate-400">Ensure your contact number is accurate for emergency radio/dispatch</p>
                </div>
              </div>

              <form onSubmit={handleUpdateContact} className="space-y-4 text-xs">
                <div>
                  <label className="block text-slate-300 font-bold mb-1.5">
                    Dispatch Phone Number *
                  </label>
                  <div className="relative">
                    <Phone className="w-4 h-4 text-slate-500 absolute left-3.5 top-3" />
                    <input
                      type="text"
                      required
                      value={contactForm.contactNumber}
                      onChange={(e) => setContactForm({ ...contactForm, contactNumber: e.target.value })}
                      className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-3.5 py-2.5 text-white font-mono focus:outline-none focus:border-amber-500"
                      placeholder="e.g. +94771234567"
                    />
                  </div>
                  <span className="text-[11px] text-slate-500 mt-1 block">
                    Used by transit dispatch coordinators to contact you during active trips.
                  </span>
                </div>

                <div>
                  <label className="block text-slate-300 font-bold mb-1.5">
                    Driver Email Address (Optional)
                  </label>
                  <div className="relative">
                    <Mail className="w-4 h-4 text-slate-500 absolute left-3.5 top-3" />
                    <input
                      type="email"
                      value={contactForm.email}
                      onChange={(e) => setContactForm({ ...contactForm, email: e.target.value })}
                      className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-3.5 py-2.5 text-white focus:outline-none focus:border-amber-500"
                      placeholder="e.g. sunil.driver@smartbus.lk"
                    />
                  </div>
                  <span className="text-[11px] text-slate-500 mt-1 block">
                    Optional email for shift schedule updates and roster notices.
                  </span>
                </div>

                <div className="pt-2 flex justify-end">
                  <button
                    type="submit"
                    disabled={contactSaving}
                    className="inline-flex items-center space-x-2 px-5 py-2.5 rounded-xl bg-amber-600 hover:bg-amber-500 text-slate-950 font-bold transition shadow-lg shadow-amber-600/25 disabled:opacity-50 cursor-pointer"
                  >
                    <Save className="w-4 h-4 text-slate-950" />
                    <span>{contactSaving ? 'Saving...' : 'Save Contact Details'}</span>
                  </button>
                </div>
              </form>
            </div>

            {/* Change Password Form */}
            <div className="p-6 rounded-3xl bg-slate-900 border border-slate-800 shadow-xl">
              <div className="flex items-center space-x-3 pb-4 border-b border-slate-800 mb-5">
                <div className="w-9 h-9 rounded-xl bg-indigo-500/15 flex items-center justify-center text-indigo-400">
                  <Lock className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="font-extrabold text-white text-base">Cockpit Access & Password</h3>
                  <p className="text-xs text-slate-400">Keep your vehicle validation scanner and shift cockpit secure</p>
                </div>
              </div>

              <form onSubmit={handleChangePassword} className="space-y-4 text-xs">
                <div>
                  <label className="block text-slate-300 font-bold mb-1.5">Current Password *</label>
                  <input
                    type="password"
                    required
                    value={passwordForm.currentPassword}
                    onChange={(e) => setPasswordForm({ ...passwordForm, currentPassword: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-white focus:outline-none focus:border-indigo-500"
                    placeholder="Enter current password"
                  />
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                  <div>
                    <label className="block text-slate-300 font-bold mb-1.5">New Password *</label>
                    <input
                      type="password"
                      required
                      value={passwordForm.newPassword}
                      onChange={(e) => setPasswordForm({ ...passwordForm, newPassword: e.target.value })}
                      className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-white focus:outline-none focus:border-indigo-500"
                      placeholder="Minimum 6 characters"
                    />
                  </div>

                  <div>
                    <label className="block text-slate-300 font-bold mb-1.5">Confirm New Password *</label>
                    <input
                      type="password"
                      required
                      value={passwordForm.confirmPassword}
                      onChange={(e) => setPasswordForm({ ...passwordForm, confirmPassword: e.target.value })}
                      className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-white focus:outline-none focus:border-indigo-500"
                      placeholder="Re-type new password"
                    />
                  </div>
                </div>

                <div className="pt-2 flex justify-end">
                  <button
                    type="submit"
                    disabled={passwordSaving}
                    className="inline-flex items-center space-x-2 px-5 py-2.5 rounded-xl bg-indigo-600 hover:bg-indigo-500 text-white font-bold transition shadow-lg shadow-indigo-600/25 disabled:opacity-50 cursor-pointer"
                  >
                    <KeyRound className="w-4 h-4" />
                    <span>{passwordSaving ? 'Updating...' : 'Update Password'}</span>
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

