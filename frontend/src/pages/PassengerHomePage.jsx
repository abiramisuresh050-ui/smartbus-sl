import React from 'react';
import { Link } from 'react-router-dom';
import { usePassengerAuth } from '../contexts/PassengerAuthContext';
import ServiceAlertBanner from '../components/ServiceAlertBanner';
import {
  Bus,
  MapPin,
  Users,
  Radio,
  Navigation,
  UserPlus,
  LogIn,
  LayoutDashboard,
  ShieldCheck,
  CreditCard,
  Clock,
  ArrowRight,
} from 'lucide-react';

export default function PassengerHomePage() {
  const { passenger, isAuthenticated } = usePassengerAuth();

  return (
    <div className="min-h-screen bg-slate-950 text-white flex flex-col justify-between">
      {/* Top Public Passenger Navbar */}
      <nav className="border-b border-slate-800 bg-slate-900/60 backdrop-blur-md px-6 py-4 flex items-center justify-between">
        <div className="flex items-center space-x-3">
          <div className="w-10 h-10 rounded-xl bg-gradient-to-tr from-emerald-500 to-teal-400 flex items-center justify-center shadow-lg shadow-emerald-500/20">
            <Bus className="w-6 h-6 text-slate-950" />
          </div>
          <div>
            <span className="font-bold text-lg text-white">
              SmartBus <span className="text-emerald-400">SL</span>
            </span>
            <span className="block text-[10px] text-slate-400 uppercase tracking-widest font-semibold">
              Sri Lanka Public Transit Network
            </span>
          </div>
        </div>

        {/* Public Passenger Actions & Status */}
        <div className="flex items-center space-x-3">
          <div className="hidden sm:flex items-center space-x-2 px-3 py-1.5 rounded-full bg-emerald-500/10 border border-emerald-500/20 text-xs font-semibold text-emerald-400">
            <span className="w-2 h-2 rounded-full bg-emerald-400 animate-pulse"></span>
            <span>Pilot Corridor Active</span>
          </div>

          {isAuthenticated ? (
            <Link
              to="/passenger/dashboard"
              className="inline-flex items-center space-x-2 px-4 py-1.5 rounded-xl text-xs font-bold text-slate-950 bg-gradient-to-r from-emerald-400 to-teal-400 hover:from-emerald-300 hover:to-teal-300 transition-all shadow-md shadow-emerald-500/20"
            >
              <LayoutDashboard className="w-3.5 h-3.5" />
              <span>Dashboard ({passenger?.fullName?.split(' ')[0] || 'Commuter'})</span>
            </Link>
          ) : (
            <>
              <Link
                to="/passenger/login"
                className="inline-flex items-center space-x-1.5 px-3.5 py-1.5 rounded-xl text-xs font-semibold text-slate-300 hover:text-white bg-slate-800/80 hover:bg-slate-700 border border-slate-700 transition-all"
              >
                <LogIn className="w-3.5 h-3.5 text-emerald-400" />
                <span>Sign In</span>
              </Link>
              <Link
                to="/register"
                className="inline-flex items-center space-x-1.5 px-3.5 py-1.5 rounded-xl text-xs font-bold text-slate-950 bg-gradient-to-r from-emerald-400 to-teal-400 hover:from-emerald-300 hover:to-teal-300 transition-all shadow-md shadow-emerald-500/20"
              >
                <UserPlus className="w-3.5 h-3.5" />
                <span>Register</span>
              </Link>
            </>
          )}
        </div>
      </nav>

      {/* Hero Section */}
      <div className="max-w-4xl mx-auto px-6 py-20 text-center">
        <div className="inline-flex items-center space-x-2 px-3.5 py-1.5 rounded-full bg-emerald-500/10 text-emerald-400 text-xs font-semibold border border-emerald-500/20 mb-8">
          <Radio className="w-3.5 h-3.5 animate-pulse" />
          <span>Pilot Route 750: Colombo Fort ↔ Battaramulla ↔ Athurugiriya</span>
        </div>

        <div className="max-w-2xl mx-auto mb-8 text-left">
          <ServiceAlertBanner />
        </div>

        <h1 className="text-4xl sm:text-6xl font-black tracking-tight text-white leading-tight">
          Track Your Bus with <br />
          <span className="bg-gradient-to-r from-emerald-400 via-teal-300 to-cyan-400 bg-clip-text text-transparent">
            Live Crowd Density & ETA
          </span>
        </h1>

        <p className="mt-6 text-base sm:text-lg text-slate-400 max-w-2xl mx-auto leading-relaxed">
          Know before you board. SmartBus SL provides commuters with live GPS tracking, real-time passenger crowd levels (Low, Moderate, Crowded) powered by edge computer vision, and dynamic arrival forecasts.
        </p>

        {/* Passenger Primary Actions */}
        <div className="mt-10 flex flex-col sm:flex-row items-center justify-center gap-4">
          {isAuthenticated ? (
            <Link
              to="/passenger/dashboard"
              className="w-full sm:w-auto inline-flex items-center justify-center space-x-2 px-8 py-3.5 rounded-xl font-semibold text-sm text-slate-950 bg-gradient-to-r from-emerald-400 to-teal-400 hover:from-emerald-300 hover:to-teal-300 shadow-lg shadow-emerald-500/20 transition-all cursor-pointer"
            >
              <LayoutDashboard className="w-4 h-4" />
              <span>Go to My Commuter Dashboard</span>
              <ArrowRight className="w-4 h-4 ml-1" />
            </Link>
          ) : (
            <>
              <Link
                to="/register"
                className="w-full sm:w-auto inline-flex items-center justify-center space-x-2 px-8 py-3.5 rounded-xl font-semibold text-sm text-slate-950 bg-gradient-to-r from-emerald-400 to-teal-400 hover:from-emerald-300 hover:to-teal-300 shadow-lg shadow-emerald-500/20 transition-all cursor-pointer"
              >
                <UserPlus className="w-4 h-4" />
                <span>Create Commuter Account</span>
              </Link>
              <Link
                to="/passenger/login"
                className="w-full sm:w-auto inline-flex items-center justify-center space-x-2 px-6 py-3.5 rounded-xl font-semibold text-sm text-slate-300 bg-slate-900 hover:bg-slate-800 border border-slate-800 transition-all cursor-pointer"
              >
                <LogIn className="w-4 h-4 text-emerald-400" />
                <span>Sign In to Your Pass</span>
              </Link>
            </>
          )}

          <button
            type="button"
            onClick={() => alert('Live passenger map view is currently streaming telemetry for Route 750!')}
            className="w-full sm:w-auto inline-flex items-center justify-center space-x-2 px-6 py-3.5 rounded-xl font-semibold text-sm text-slate-300 bg-slate-900 hover:bg-slate-800 border border-slate-800 transition-all cursor-pointer"
          >
            <Navigation className="w-4 h-4 text-emerald-400" />
            <span>View Live Bus Map</span>
          </button>
        </div>
      </div>

      {/* Feature Highlights for Commuters */}
      <div className="max-w-5xl mx-auto px-6 pb-20 grid grid-cols-1 md:grid-cols-3 gap-6">
        <div className="p-6 rounded-2xl bg-slate-900/60 border border-slate-800/80">
          <div className="w-10 h-10 rounded-xl bg-emerald-500/10 text-emerald-400 flex items-center justify-center mb-4">
            <Users className="w-5 h-5" />
          </div>
          <h3 className="text-base font-bold text-white mb-2">Live Crowd Status</h3>
          <p className="text-xs text-slate-400 leading-relaxed">
            Automated passenger counting gives you real-time visibility into available seating before the bus arrives.
          </p>
        </div>

        <div className="p-6 rounded-2xl bg-slate-900/60 border border-slate-800/80">
          <div className="w-10 h-10 rounded-xl bg-teal-500/10 text-teal-400 flex items-center justify-center mb-4">
            <Clock className="w-5 h-5" />
          </div>
          <h3 className="text-base font-bold text-white mb-2">Accurate ETAs</h3>
          <p className="text-xs text-slate-400 leading-relaxed">
            Dynamic arrival forecasts based on traffic conditions and current vehicle speeds across Corridor 750.
          </p>
        </div>

        <div className="p-6 rounded-2xl bg-slate-900/60 border border-slate-800/80">
          <div className="w-10 h-10 rounded-xl bg-cyan-500/10 text-cyan-400 flex items-center justify-center mb-4">
            <CreditCard className="w-5 h-5" />
          </div>
          <h3 className="text-base font-bold text-white mb-2">Contactless Transit Pass</h3>
          <p className="text-xs text-slate-400 leading-relaxed">
            Digital transit cards and QR payments eliminate cash hassle for Sri Lankan bus commuters.
          </p>
        </div>
      </div>

      {/* Footer */}
      <footer className="border-t border-slate-900 bg-slate-950 py-6 px-6 text-center text-xs text-slate-600">
        <div className="max-w-4xl mx-auto flex flex-col sm:flex-row items-center justify-between gap-4">
          <div className="flex items-center space-x-2">
            <span className="w-2 h-2 rounded-full bg-emerald-400"></span>
            <span>SmartBus SL Pilot &bull; Colombo Fort – Athurugiriya</span>
          </div>
          <div className="text-slate-500">
            Powered by Automated Passenger Counting & Edge AI &bull; {new Date().getFullYear()}
          </div>
        </div>
      </footer>
    </div>
  );
}
