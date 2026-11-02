import React, { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { passengerProfileService } from '../../services/passengerProfileService';
import { usePassengerAuth } from '../../contexts/PassengerAuthContext';
import {
  Bus,
  User,
  Phone,
  Mail,
  Lock,
  KeyRound,
  CheckCircle2,
  AlertCircle,
  Save,
  RefreshCw,
  X,
  CreditCard,
  QrCode,
  ShieldCheck,
  Calendar,
  Ticket,
  Sparkles,
  ArrowRight,
  IdCard,
} from 'lucide-react';

export default function PassengerProfilePage() {
  const { passenger: contextPassenger, updatePassenger, refreshProfile: refreshAuthProfile } = usePassengerAuth();
  const [profile, setProfile] = useState(null);
  const [loading, setLoading] = useState(true);

  // Profile Form
  const [personalForm, setPersonalForm] = useState({
    fullName: '',
    phoneNumber: '',
    email: '',
    nicNumber: '',
  });
  const [profileSaving, setProfileSaving] = useState(false);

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
      const data = await passengerProfileService.getProfile();
      setProfile(data);
      setPersonalForm({
        fullName: data.fullName || '',
        phoneNumber: data.phoneNumber || '',
        email: data.email || '',
        nicNumber: data.nicNumber || '',
      });
    } catch (err) {
      console.error('Failed to load passenger profile:', err);
      setFeedback({ type: 'error', message: 'Could not load commuter profile.' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchProfile();
  }, []);

  const handleUpdateProfile = async (e) => {
    e.preventDefault();
    if (!personalForm.fullName.trim()) {
      setFeedback({ type: 'error', message: 'Full name cannot be empty.' });
      return;
    }
    if (!personalForm.phoneNumber.trim() || personalForm.phoneNumber.trim().length < 9) {
      setFeedback({ type: 'error', message: 'Please enter a valid phone number (at least 9 digits).' });
      return;
    }

    setProfileSaving(true);
    try {
      const res = await passengerProfileService.updateProfile({
        fullName: personalForm.fullName.trim(),
        phoneNumber: personalForm.phoneNumber.trim(),
        email: personalForm.email.trim() || null,
        nicNumber: personalForm.nicNumber.trim() || null,
      });

      setProfile(res.passenger);
      updatePassenger(res.passenger);
      setFeedback({ type: 'success', message: 'Commuter profile updated successfully!' });
    } catch (err) {
      console.error('Failed to update passenger profile:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Failed to update profile.',
      });
    } finally {
      setProfileSaving(false);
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
      const res = await passengerProfileService.changePassword({
        currentPassword: passwordForm.currentPassword,
        newPassword: passwordForm.newPassword,
      });

      setFeedback({ type: 'success', message: res.message || 'Password updated successfully!' });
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
        message: err.response?.data?.message || 'Failed to change password. Please verify current credentials.',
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
      <div className="p-6 rounded-3xl bg-gradient-to-r from-slate-900 via-slate-900 to-teal-950/40 border border-slate-800 shadow-xl flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-teal-500/15 text-teal-300 text-xs font-semibold border border-teal-500/30 mb-3">
            <Sparkles className="w-3.5 h-3.5 mr-1 text-teal-400" />
            <span>Digital Transit Identity</span>
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-white tracking-tight">
            Commuter Profile & Transit Pass
          </h1>
          <p className="text-slate-400 text-sm mt-1">
            Manage your personal travel contact details, account security, and digital contactless pass settings.
          </p>
        </div>

        <button
          onClick={fetchProfile}
          disabled={loading}
          className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-2xl bg-slate-800 hover:bg-slate-700 text-slate-200 text-xs font-bold border border-slate-700 transition self-start md:self-auto cursor-pointer"
        >
          <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin text-teal-400' : ''}`} />
          <span>Refresh Details</span>
        </button>
      </div>

      {loading ? (
        <div className="p-16 text-center text-slate-400 space-y-3">
          <RefreshCw className="w-8 h-8 mx-auto animate-spin text-teal-400" />
          <p className="text-sm">Loading commuter profile...</p>
        </div>
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          {/* Left Column: Digital Transit ID Card */}
          <div className="space-y-6">
            {/* Holographic Transit Card */}
            <div className="p-6 rounded-3xl bg-gradient-to-br from-teal-900/60 via-slate-900 to-slate-900 border border-teal-500/30 shadow-2xl relative overflow-hidden">
              <div className="absolute top-0 right-0 w-36 h-36 bg-teal-500/10 rounded-full blur-2xl pointer-events-none"></div>

              <div className="flex items-center justify-between pb-4 border-b border-slate-800/80">
                <div className="flex items-center space-x-2">
                  <div className="w-7 h-7 rounded-lg bg-teal-400 text-slate-950 flex items-center justify-center font-black text-xs">
                    <Bus className="w-4 h-4 fill-current" />
                  </div>
                  <span className="font-extrabold text-white text-sm tracking-tight">
                    SmartBus <span className="text-teal-400">SL</span>
                  </span>
                </div>
                <div className="text-[10px] font-mono uppercase tracking-wider text-teal-300 font-bold bg-teal-500/20 px-2 py-0.5 rounded-full border border-teal-500/30">
                  Contactless NFC
                </div>
              </div>

              <div className="my-5">
                <div className="text-[11px] text-slate-400 uppercase tracking-wider font-semibold">
                  Cardholder
                </div>
                <div className="text-xl font-extrabold text-white mt-0.5">{profile?.fullName}</div>
                <div className="text-xs font-mono text-slate-400 mt-1 flex items-center gap-2">
                  <span>ID: <strong className="text-teal-300">PASS-{String(profile?.id).padStart(5, '0')}</strong></span>
                  {profile?.nicNumber && <span>&bull; NIC: {profile.nicNumber}</span>}
                </div>
              </div>

              {/* Wallet & Rides Balance Row */}
              <div className="grid grid-cols-2 gap-3 p-3.5 rounded-2xl bg-slate-950/70 border border-slate-800/90 text-xs">
                <div>
                  <div className="text-slate-400 text-[10px] uppercase font-bold">Transit Wallet</div>
                  <div className="text-lg font-black text-emerald-400 font-mono mt-0.5">
                    Rs. {Number(profile?.walletBalance || 0).toFixed(2)}
                  </div>
                </div>

                <div>
                  <div className="text-slate-400 text-[10px] uppercase font-bold">Rides Taken</div>
                  <div className="text-lg font-black text-white font-mono mt-0.5">
                    {profile?.totalTicketsPurchased || 0}
                  </div>
                </div>
              </div>

              <div className="pt-4 flex items-center justify-between text-xs text-slate-400 border-t border-slate-800/80 mt-4">
                <span>Member since {profile?.createdAtUtc ? new Date(profile.createdAtUtc).toLocaleDateString() : 'N/A'}</span>
                <Link
                  to="/passenger/tickets"
                  className="text-teal-400 hover:text-teal-300 font-bold inline-flex items-center gap-1 transition"
                >
                  <span>Passes</span>
                  <ArrowRight className="w-3.5 h-3.5" />
                </Link>
              </div>
            </div>

            {/* Commuter Benefits Card */}
            <div className="p-5 rounded-3xl bg-slate-900/60 border border-slate-800/80 text-xs text-slate-400 space-y-2.5">
              <span className="font-bold uppercase tracking-wider text-slate-300 block mb-1">
                Passenger Privileges
              </span>
              <div className="flex items-center gap-2 text-slate-300">
                <CheckCircle2 className="w-3.5 h-3.5 text-teal-400 shrink-0" />
                <span>Instant QR Boarding & Contactless Turnstile Tap</span>
              </div>
              <div className="flex items-center gap-2 text-slate-300">
                <CheckCircle2 className="w-3.5 h-3.5 text-teal-400 shrink-0" />
                <span>Official NTC/IR Transit Tax Invoice Generation</span>
              </div>
              <div className="flex items-center gap-2 text-slate-300">
                <CheckCircle2 className="w-3.5 h-3.5 text-teal-400 shrink-0" />
                <span>Multi-Modal Transfer Buffers on Intersecting Routes</span>
              </div>
            </div>
          </div>

          {/* Right 2 Columns: Edit Profile & Password Form */}
          <div className="lg:col-span-2 space-y-6">
            {/* Personal & Travel Contact Form */}
            <div className="p-6 rounded-3xl bg-slate-900 border border-slate-800 shadow-xl">
              <div className="flex items-center space-x-3 pb-4 border-b border-slate-800 mb-5">
                <div className="w-9 h-9 rounded-xl bg-teal-500/15 flex items-center justify-center text-teal-400">
                  <User className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="font-extrabold text-white text-base">Traveler Contact Details</h3>
                  <p className="text-xs text-slate-400">Keep your phone and email updated for SMS ticket receipts</p>
                </div>
              </div>

              <form onSubmit={handleUpdateProfile} className="space-y-4 text-xs">
                <div>
                  <label className="block text-slate-300 font-bold mb-1.5">Full Name *</label>
                  <input
                    type="text"
                    required
                    value={personalForm.fullName}
                    onChange={(e) => setPersonalForm({ ...personalForm, fullName: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-white focus:outline-none focus:border-teal-500"
                    placeholder="e.g. Kasun Jayasuriya"
                  />
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                  <div>
                    <label className="block text-slate-300 font-bold mb-1.5">Mobile Phone *</label>
                    <div className="relative">
                      <Phone className="w-4 h-4 text-slate-500 absolute left-3.5 top-3" />
                      <input
                        type="text"
                        required
                        value={personalForm.phoneNumber}
                        onChange={(e) => setPersonalForm({ ...personalForm, phoneNumber: e.target.value })}
                        className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-3.5 py-2.5 text-white font-mono focus:outline-none focus:border-teal-500"
                        placeholder="e.g. +94771234567"
                      />
                    </div>
                    <span className="text-[11px] text-slate-500 mt-1 block">Used for boarding verification & alerts.</span>
                  </div>

                  <div>
                    <label className="block text-slate-300 font-bold mb-1.5">National ID (NIC)</label>
                    <div className="relative">
                      <IdCard className="w-4 h-4 text-slate-500 absolute left-3.5 top-3" />
                      <input
                        type="text"
                        value={personalForm.nicNumber}
                        onChange={(e) => setPersonalForm({ ...personalForm, nicNumber: e.target.value })}
                        className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-3.5 py-2.5 text-white font-mono focus:outline-none focus:border-teal-500"
                        placeholder="e.g. 199201234567"
                      />
                    </div>
                  </div>
                </div>

                <div>
                  <label className="block text-slate-300 font-bold mb-1.5">Notification Email</label>
                  <div className="relative">
                    <Mail className="w-4 h-4 text-slate-500 absolute left-3.5 top-3" />
                    <input
                      type="email"
                      value={personalForm.email}
                      onChange={(e) => setPersonalForm({ ...personalForm, email: e.target.value })}
                      className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-3.5 py-2.5 text-white focus:outline-none focus:border-teal-500"
                      placeholder="e.g. kasun@gmail.com"
                    />
                  </div>
                  <span className="text-[11px] text-slate-500 mt-1 block">Official tax receipt PDFs will be dispatched here.</span>
                </div>

                <div className="pt-2 flex justify-end">
                  <button
                    type="submit"
                    disabled={profileSaving}
                    className="inline-flex items-center space-x-2 px-5 py-2.5 rounded-xl bg-teal-600 hover:bg-teal-500 text-white font-bold transition shadow-lg shadow-teal-600/25 disabled:opacity-50 cursor-pointer"
                  >
                    <Save className="w-4 h-4" />
                    <span>{profileSaving ? 'Saving...' : 'Save Profile Changes'}</span>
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
                  <h3 className="font-extrabold text-white text-base">Account Security & Password</h3>
                  <p className="text-xs text-slate-400">Keep your digital wallet and passenger account secure</p>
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

