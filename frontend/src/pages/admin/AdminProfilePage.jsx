import React, { useState, useEffect } from 'react';
import { adminProfileService } from '../../services/adminProfileService';
import { useAuth } from '../../contexts/AuthContext';
import {
  Shield,
  User,
  Mail,
  KeyRound,
  CheckCircle2,
  AlertCircle,
  Clock,
  Calendar,
  Lock,
  Save,
  RefreshCw,
  X,
  BadgeCheck,
  Server,
} from 'lucide-react';

export default function AdminProfilePage() {
  const { admin: contextAdmin, updateAdmin } = useAuth();
  const [profile, setProfile] = useState(null);
  const [loading, setLoading] = useState(true);

  // Profile Form
  const [profileForm, setProfileForm] = useState({
    fullName: '',
    email: '',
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
      const data = await adminProfileService.getProfile();
      setProfile(data);
      setProfileForm({
        fullName: data.fullName || '',
        email: data.email || '',
      });
    } catch (err) {
      console.error('Failed to load admin profile:', err);
      setFeedback({ type: 'error', message: 'Could not load administrator profile.' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchProfile();
  }, []);

  const handleUpdateProfile = async (e) => {
    e.preventDefault();
    if (!profileForm.fullName.trim()) {
      setFeedback({ type: 'error', message: 'Full name cannot be empty.' });
      return;
    }
    if (!profileForm.email.trim()) {
      setFeedback({ type: 'error', message: 'Email address cannot be empty.' });
      return;
    }

    setProfileSaving(true);
    try {
      const res = await adminProfileService.updateProfile({
        fullName: profileForm.fullName.trim(),
        email: profileForm.email.trim(),
      });

      setProfile(res.admin);
      updateAdmin(res.admin);
      setFeedback({ type: 'success', message: 'Administrator profile updated successfully!' });
    } catch (err) {
      console.error('Failed to update profile:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Failed to update administrator profile.',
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
      const res = await adminProfileService.changePassword({
        currentPassword: passwordForm.currentPassword,
        newPassword: passwordForm.newPassword,
      });

      setFeedback({ type: 'success', message: res.message || 'Password changed successfully!' });
      setPasswordForm({
        currentPassword: '',
        newPassword: '',
        confirmPassword: '',
      });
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
      <div className="p-6 rounded-3xl bg-gradient-to-r from-slate-900 via-slate-900 to-emerald-950/40 border border-slate-800 shadow-xl flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-emerald-500/15 text-emerald-300 text-xs font-semibold border border-emerald-500/30 mb-3">
            <Shield className="w-3.5 h-3.5 mr-1 text-emerald-400" />
            <span>Control Center Security</span>
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-white tracking-tight">
            Administrator Profile & Security
          </h1>
          <p className="text-slate-400 text-sm mt-1">
            Manage your transit system executive credentials, personal details, and account security.
          </p>
        </div>

        <button
          onClick={fetchProfile}
          disabled={loading}
          className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-2xl bg-slate-800 hover:bg-slate-700 text-slate-200 text-xs font-bold border border-slate-700 transition self-start md:self-auto cursor-pointer"
        >
          <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin text-emerald-400' : ''}`} />
          <span>Refresh Details</span>
        </button>
      </div>

      {loading ? (
        <div className="p-16 text-center text-slate-400 space-y-3">
          <RefreshCw className="w-8 h-8 mx-auto animate-spin text-emerald-400" />
          <p className="text-sm">Loading administrator profile...</p>
        </div>
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          {/* Left Column: Admin Identity Badge Card */}
          <div className="space-y-6">
            <div className="p-6 rounded-3xl bg-slate-900 border border-slate-800 shadow-xl relative overflow-hidden">
              <div className="absolute top-0 right-0 w-32 h-32 bg-emerald-500/10 rounded-full blur-2xl pointer-events-none"></div>

              <div className="text-center pb-6 border-b border-slate-800">
                <div className="w-20 h-20 rounded-3xl bg-gradient-to-tr from-emerald-500 to-teal-400 flex items-center justify-center mx-auto text-slate-950 font-black text-2xl shadow-xl shadow-emerald-500/20 mb-4">
                  {profile?.fullName ? profile.fullName.charAt(0).toUpperCase() : 'A'}
                </div>
                <h2 className="text-xl font-extrabold text-white">{profile?.fullName}</h2>
                <div className="text-xs text-slate-400 font-mono mt-1">@{profile?.username}</div>

                <div className="mt-3 inline-flex items-center px-3 py-1 rounded-full text-xs font-bold bg-emerald-500/15 text-emerald-400 border border-emerald-500/30">
                  <BadgeCheck className="w-3.5 h-3.5 mr-1 text-emerald-400" />
                  <span>{profile?.role || 'Administrator'}</span>
                </div>
              </div>

              <div className="pt-5 space-y-3.5 text-xs text-slate-300">
                <div className="flex items-center justify-between">
                  <span className="text-slate-500 flex items-center gap-1.5">
                    <User className="w-3.5 h-3.5 text-slate-400" /> Account ID
                  </span>
                  <span className="font-mono text-slate-200">ADM-{String(profile?.id).padStart(4, '0')}</span>
                </div>

                <div className="flex items-center justify-between">
                  <span className="text-slate-500 flex items-center gap-1.5">
                    <Calendar className="w-3.5 h-3.5 text-slate-400" /> Member Since
                  </span>
                  <span className="text-slate-200">
                    {profile?.createdAtUtc ? new Date(profile.createdAtUtc).toLocaleDateString() : 'N/A'}
                  </span>
                </div>

                <div className="flex items-center justify-between">
                  <span className="text-slate-500 flex items-center gap-1.5">
                    <Clock className="w-3.5 h-3.5 text-slate-400" /> Last Active
                  </span>
                  <span className="text-slate-200">
                    {profile?.lastLoginAtUtc ? new Date(profile.lastLoginAtUtc).toLocaleString([], { dateStyle: 'short', timeStyle: 'short' }) : 'Active now'}
                  </span>
                </div>

                <div className="flex items-center justify-between">
                  <span className="text-slate-500 flex items-center gap-1.5">
                    <Server className="w-3.5 h-3.5 text-slate-400" /> Status
                  </span>
                  <span className="inline-flex items-center text-emerald-400 font-bold">
                    <span className="w-1.5 h-1.5 rounded-full bg-emerald-400 mr-1.5"></span>
                    Operational
                  </span>
                </div>
              </div>
            </div>

            {/* Quick Permissions Summary */}
            <div className="p-5 rounded-3xl bg-slate-900/60 border border-slate-800/80 text-xs text-slate-400 space-y-2.5">
              <span className="font-bold uppercase tracking-wider text-slate-300 block mb-1">
                Authorization Scope
              </span>
              <div className="flex items-center gap-2 text-slate-300">
                <CheckCircle2 className="w-3.5 h-3.5 text-emerald-400 shrink-0" />
                <span>Full Fleet & Schedule Dispatch Control</span>
              </div>
              <div className="flex items-center gap-2 text-slate-300">
                <CheckCircle2 className="w-3.5 h-3.5 text-emerald-400 shrink-0" />
                <span>Driver Shift Roster & GPS Oversight</span>
              </div>
              <div className="flex items-center gap-2 text-slate-300">
                <CheckCircle2 className="w-3.5 h-3.5 text-emerald-400 shrink-0" />
                <span>Emergency Broadcast & Incident Command</span>
              </div>
            </div>
          </div>

          {/* Right 2 Columns: Edit Profile & Password Change */}
          <div className="lg:col-span-2 space-y-6">
            {/* Personal Details Form */}
            <div className="p-6 rounded-3xl bg-slate-900 border border-slate-800 shadow-xl">
              <div className="flex items-center space-x-3 pb-4 border-b border-slate-800 mb-5">
                <div className="w-9 h-9 rounded-xl bg-emerald-500/15 flex items-center justify-center text-emerald-400">
                  <User className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="font-extrabold text-white text-base">Personal Information</h3>
                  <p className="text-xs text-slate-400">Update your public display name and administrative email</p>
                </div>
              </div>

              <form onSubmit={handleUpdateProfile} className="space-y-4 text-xs">
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                  <div>
                    <label className="block text-slate-300 font-bold mb-1.5">Username</label>
                    <input
                      type="text"
                      value={profile?.username || ''}
                      disabled
                      className="w-full bg-slate-950/60 border border-slate-800/80 rounded-xl px-3.5 py-2.5 text-slate-500 cursor-not-allowed font-mono"
                    />
                    <span className="text-[11px] text-slate-500 mt-1 block">Username cannot be changed.</span>
                  </div>

                  <div>
                    <label className="block text-slate-300 font-bold mb-1.5">Role</label>
                    <input
                      type="text"
                      value={profile?.role || 'Administrator'}
                      disabled
                      className="w-full bg-slate-950/60 border border-slate-800/80 rounded-xl px-3.5 py-2.5 text-slate-500 cursor-not-allowed font-mono"
                    />
                  </div>
                </div>

                <div>
                  <label className="block text-slate-300 font-bold mb-1.5">Full Name *</label>
                  <input
                    type="text"
                    required
                    value={profileForm.fullName}
                    onChange={(e) => setProfileForm({ ...profileForm, fullName: e.target.value })}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-white focus:outline-none focus:border-emerald-500"
                    placeholder="e.g. Johnathan Silva"
                  />
                </div>

                <div>
                  <label className="block text-slate-300 font-bold mb-1.5">Email Address *</label>
                  <div className="relative">
                    <Mail className="w-4 h-4 text-slate-500 absolute left-3.5 top-3" />
                    <input
                      type="email"
                      required
                      value={profileForm.email}
                      onChange={(e) => setProfileForm({ ...profileForm, email: e.target.value })}
                      className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-3.5 py-2.5 text-white focus:outline-none focus:border-emerald-500"
                      placeholder="e.g. admin@smartbus.lk"
                    />
                  </div>
                  <span className="text-[11px] text-slate-500 mt-1 block">Used for critical dispatch incident notifications.</span>
                </div>

                <div className="pt-2 flex justify-end">
                  <button
                    type="submit"
                    disabled={profileSaving}
                    className="inline-flex items-center space-x-2 px-5 py-2.5 rounded-xl bg-emerald-600 hover:bg-emerald-500 text-white font-bold transition shadow-lg shadow-emerald-600/25 disabled:opacity-50 cursor-pointer"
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
                  <p className="text-xs text-slate-400">Regularly rotate your administrative credentials</p>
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

