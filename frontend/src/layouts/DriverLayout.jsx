import React, { useState } from 'react';
import { Outlet, NavLink, useNavigate } from 'react-router-dom';
import { useDriverAuth } from '../contexts/DriverAuthContext';
import {
  Bus,
  Gauge,
  MapPin,
  Clock,
  LogOut,
  Radio,
  Menu,
  X,
  User,
  Shield,
  Activity,
  KeyRound,
  Compass,
  QrCode,
  Scan,
} from 'lucide-react';

export default function DriverLayout() {
  const { driver, logout } = useDriverAuth();
  const navigate = useNavigate();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  const handleLogout = async () => {
    await logout();
    navigate('/driver/login');
  };

  const navItems = [
    { name: 'Shift Cockpit', to: '/driver/dashboard', icon: Gauge },
    { name: 'QR Validator Scanner', to: '/driver/validate', icon: QrCode },
    { name: 'Driver Profile & License', to: '/driver/profile', icon: User },
  ];

  return (
    <div className="h-screen w-full bg-slate-950 text-slate-100 flex flex-col md:flex-row overflow-hidden font-sans">
      {/* Mobile Top Header */}
      <header className="md:hidden flex items-center justify-between px-4 py-3 bg-slate-900 border-b border-slate-800 shrink-0">
        <div className="flex items-center space-x-2">
          <div className="w-8 h-8 rounded-lg bg-gradient-to-tr from-amber-500 to-orange-500 flex items-center justify-center">
            <Bus className="w-5 h-5 text-slate-950" />
          </div>
          <span className="font-bold text-base text-white">SmartBus Driver</span>
        </div>
        <button
          onClick={() => setMobileMenuOpen(!mobileMenuOpen)}
          className="p-2 text-slate-400 hover:text-white"
        >
          {mobileMenuOpen ? <X className="w-6 h-6" /> : <Menu className="w-6 h-6" />}
        </button>
      </header>

      {/* Sidebar Navigation (Non-scrolling, fixed full height) */}
      <aside
        className={`${
          mobileMenuOpen ? 'flex' : 'hidden'
        } md:flex flex-col w-full md:w-64 h-full bg-slate-900 border-r border-slate-800/80 p-4 shrink-0 z-20 overflow-hidden`}
      >
        {/* Brand */}
        <div className="hidden md:flex items-center space-x-3 px-2 py-4 mb-4 border-b border-slate-800 shrink-0">
          <div className="w-10 h-10 rounded-xl bg-gradient-to-tr from-amber-500 to-orange-500 flex items-center justify-center shadow-lg shadow-amber-500/20">
            <Bus className="w-6 h-6 text-slate-950" />
          </div>
          <div>
            <h1 className="font-extrabold text-base tracking-tight text-white leading-tight">
              SmartBus <span className="text-amber-400">Driver</span>
            </h1>
            <span className="text-[10px] uppercase tracking-wider text-amber-300 font-bold bg-amber-500/15 px-2 py-0.5 rounded-full border border-amber-500/30">
              Cockpit Console
            </span>
          </div>
        </div>

        {/* Assigned Vehicle Pill */}
        <div className="mb-6 p-3 rounded-xl bg-slate-950/70 border border-slate-800/80 shrink-0">
          <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500 block mb-1">
            Assigned Vehicle
          </span>
          {driver?.assignedBusId ? (
            <div className="flex items-center justify-between">
              <span className="text-sm font-mono font-bold text-white">
                {driver.assignedBusRegistration || driver.assignedBusId}
              </span>
              <span className="text-xs font-bold text-amber-400">
                Route {driver.assignedRouteNumber || '750'}
              </span>
            </div>
          ) : (
            <span className="text-xs text-amber-300 flex items-center space-x-1">
              <Clock className="w-3 h-3" />
              <span>Standby Crew</span>
            </span>
          )}
        </div>

        {/* Navigation Items */}
        <nav className="space-y-1.5 flex-1 min-h-0 overflow-y-auto py-1">
          <div className="px-2 text-[10px] font-bold uppercase tracking-wider text-slate-400 mb-2">
            Driver Operations
          </div>
          {navItems.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.to === '/driver/dashboard'}
                onClick={() => setMobileMenuOpen(false)}
                className={({ isActive }) =>
                  `flex items-center space-x-3 px-3 py-2.5 rounded-xl text-sm font-medium transition-all ${
                    isActive
                      ? 'bg-amber-500/15 text-amber-300 border border-amber-500/30 shadow-sm'
                      : 'text-slate-400 hover:text-slate-200 hover:bg-slate-800/50'
                  }`
                }
              >
                <Icon className="w-4 h-4 shrink-0" />
                <span>{item.name}</span>
              </NavLink>
            );
          })}
        </nav>

        {/* Bottom Profile & Sign Out (Pinned to bottom) */}
        <div className="pt-4 border-t border-slate-800/80 mt-auto shrink-0">
          <NavLink
            to="/driver/profile"
            className="flex items-center space-x-3 p-2 rounded-xl bg-slate-950/60 hover:bg-slate-800/80 border border-slate-800 mb-3 transition group cursor-pointer"
            title="Edit Driver Profile & Security"
          >
            <div className="w-9 h-9 rounded-lg bg-amber-500/20 text-amber-400 flex items-center justify-center font-bold text-sm group-hover:scale-105 transition">
              {driver?.fullName ? driver.fullName.charAt(0) : 'D'}
            </div>
            <div className="flex-1 min-w-0">
              <p className="text-xs font-semibold text-white truncate group-hover:text-amber-400 transition">
                {driver?.fullName || 'Shift Driver'}
              </p>
              <div className="flex items-center space-x-1">
                <span className="text-[10px] text-amber-400 font-mono font-medium truncate">
                  {driver?.driverNumber || 'DRV'}
                </span>
                <span className="text-slate-600">&bull;</span>
                <span className="text-[10px] text-emerald-400 font-medium">Settings</span>
              </div>
            </div>
          </NavLink>

          <button
            onClick={handleLogout}
            className="w-full flex items-center justify-center space-x-2 px-3 py-2.5 text-xs font-semibold text-rose-400 hover:text-rose-300 hover:bg-rose-500/10 rounded-xl border border-rose-500/20 transition-all cursor-pointer"
          >
            <LogOut className="w-4 h-4" />
            <span>End Shift Session</span>
          </button>
        </div>
      </aside>

      {/* Main Content Area (Independent scroll container) */}
      <div className="flex-1 flex flex-col min-w-0 h-full overflow-y-auto">
        {/* Top Desktop Bar */}
        <header className="hidden md:flex items-center justify-between px-8 py-4 bg-slate-900/60 backdrop-blur-md border-b border-slate-800/80 sticky top-0 z-10">
          <div className="flex items-center space-x-3">
            <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-semibold bg-amber-500/10 text-amber-300 border border-amber-500/20">
              <span className="w-1.5 h-1.5 rounded-full bg-amber-400 animate-pulse mr-1.5"></span>
              Shift In Progress &bull; Corridor 750
            </span>
          </div>

          <div className="flex items-center space-x-4 text-xs text-slate-400">
            <span className="font-mono">Vehicle: {driver?.assignedBusRegistration || 'ND-4521'}</span>
            <span className="text-slate-600">|</span>
            <span className="text-slate-300 font-medium">Driver: {driver?.fullName || 'Driver'}</span>
          </div>
        </header>

        {/* Content Outlet */}
        <main className="p-6 md:p-8 flex-1">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
