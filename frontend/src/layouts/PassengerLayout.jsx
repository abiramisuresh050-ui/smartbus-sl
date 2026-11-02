import React, { useState } from 'react';
import { Outlet, NavLink, useNavigate, Link } from 'react-router-dom';
import { usePassengerAuth } from '../contexts/PassengerAuthContext';
import {
  Bus,
  LayoutDashboard,
  Navigation,
  CreditCard,
  LogOut,
  Clock,
  Radio,
  Menu,
  X,
  User,
  ShieldCheck,
  Compass,
  Phone,
  HelpCircle,
  QrCode,
  Ticket,
} from 'lucide-react';

export default function PassengerLayout() {
  const { passenger, logout } = usePassengerAuth();
  const navigate = useNavigate();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  const handleLogout = async () => {
    await logout();
    navigate('/passenger/login');
  };

  const navItems = [
    { name: 'Commuter Dashboard', to: '/passenger/dashboard', icon: LayoutDashboard },
    { name: 'Digital Passes & Tickets', to: '/passenger/tickets', icon: QrCode },
    { name: 'Commuter Profile & Pass', to: '/passenger/profile', icon: User },
    { name: 'Public Transit Portal', to: '/', icon: Bus },
  ];

  return (
    <div className="h-screen w-full bg-slate-950 text-slate-100 flex flex-col md:flex-row overflow-hidden font-sans">
      {/* Mobile Top Header */}
      <header className="md:hidden flex items-center justify-between px-4 py-3 bg-slate-900 border-b border-slate-800 shrink-0">
        <div className="flex items-center space-x-2">
          <div className="w-8 h-8 rounded-lg bg-gradient-to-tr from-emerald-500 to-teal-400 flex items-center justify-center">
            <Bus className="w-5 h-5 text-slate-950" />
          </div>
          <span className="font-bold text-base text-white">SmartBus Commuter</span>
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
          <div className="w-10 h-10 rounded-xl bg-gradient-to-tr from-emerald-500 to-teal-400 flex items-center justify-center shadow-lg shadow-emerald-500/20">
            <Bus className="w-6 h-6 text-slate-950" />
          </div>
          <div>
            <h1 className="font-extrabold text-base tracking-tight text-white leading-tight">
              SmartBus <span className="text-emerald-400">SL</span>
            </h1>
            <span className="text-[10px] uppercase tracking-wider text-emerald-300 font-bold bg-emerald-500/15 px-2 py-0.5 rounded-full border border-emerald-500/30">
              Commuter Hub
            </span>
          </div>
        </div>

        {/* Corridor Pill */}
        <div className="mb-6 p-3 rounded-xl bg-slate-950/70 border border-slate-800/80 shrink-0">
          <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500 block mb-1">
            Active Corridor
          </span>
          <div className="flex items-center space-x-2">
            <div className="w-2 h-2 rounded-full bg-emerald-400 animate-pulse"></div>
            <span className="text-xs font-bold text-white">Route 750 (Fort ↔ Athurugiriya)</span>
          </div>
        </div>

        {/* Navigation Items */}
        <nav className="space-y-1.5 flex-1 min-h-0 overflow-y-auto py-1">
          <div className="px-2 text-[10px] font-bold uppercase tracking-wider text-slate-400 mb-2">
            Passenger Menu
          </div>
          {navItems.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.to === '/passenger/dashboard'}
                onClick={() => setMobileMenuOpen(false)}
                className={({ isActive }) =>
                  `flex items-center space-x-3 px-3 py-2.5 rounded-xl text-sm font-medium transition-all ${
                    isActive
                      ? 'bg-emerald-500/15 text-emerald-400 border border-emerald-500/30 shadow-sm'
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

        {/* Commuter Transit Helpline */}
        <div className="my-4 p-3 rounded-xl bg-emerald-500/10 border border-emerald-500/20 text-xs shrink-0">
          <div className="flex items-center space-x-1.5 text-emerald-300 font-semibold mb-1">
            <Phone className="w-3.5 h-3.5" />
            <span>Transit Helpline</span>
          </div>
          <p className="text-[11px] text-slate-400">Dial 1955 for SLTB transit support</p>
        </div>

        {/* Bottom Profile & Sign Out (Pinned to bottom) */}
        <div className="pt-4 border-t border-slate-800/80 mt-auto shrink-0">
          <NavLink
            to="/passenger/profile"
            className="flex items-center space-x-3 p-2 rounded-xl bg-slate-950/60 hover:bg-slate-800/80 border border-slate-800 mb-3 transition group cursor-pointer"
            title="Edit Commuter Profile & Settings"
          >
            <div className="w-9 h-9 rounded-lg bg-emerald-500/20 text-emerald-400 flex items-center justify-center font-bold text-sm group-hover:scale-105 transition">
              {passenger?.fullName ? passenger.fullName.charAt(0) : 'C'}
            </div>
            <div className="flex-1 min-w-0">
              <p className="text-xs font-semibold text-white truncate group-hover:text-teal-400 transition">
                {passenger?.fullName || 'Commuter'}
              </p>
              <div className="flex items-center space-x-1">
                <ShieldCheck className="w-3 h-3 text-emerald-400" />
                <span className="text-[10px] text-emerald-400 font-mono font-medium truncate">
                  {passenger?.phoneNumber || 'Verified'} &bull; Pass
                </span>
              </div>
            </div>
          </NavLink>

          <button
            onClick={handleLogout}
            className="w-full flex items-center justify-center space-x-2 px-3 py-2.5 text-xs font-semibold text-rose-400 hover:text-rose-300 hover:bg-rose-500/10 rounded-xl border border-rose-500/20 transition-all cursor-pointer"
          >
            <LogOut className="w-4 h-4" />
            <span>Sign Out Session</span>
          </button>
        </div>
      </aside>

      {/* Main Content Area (Independent scroll container) */}
      <div className="flex-1 flex flex-col min-w-0 h-full overflow-y-auto">
        {/* Top Desktop Bar */}
        <header className="hidden md:flex items-center justify-between px-8 py-4 bg-slate-900/60 backdrop-blur-md border-b border-slate-800/80 sticky top-0 z-10">
          <div className="flex items-center space-x-3">
            <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-semibold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20">
              <span className="w-1.5 h-1.5 rounded-full bg-emerald-400 animate-pulse mr-1.5"></span>
              Pilot Route 750 &bull; Live Telemetry & Passenger Counting
            </span>
          </div>

          <div className="flex items-center space-x-4 text-xs text-slate-400">
            <span className="font-mono">Digital NFC Transit Pass: Active</span>
            <span className="text-slate-600">|</span>
            <span className="text-slate-300 font-medium">{passenger?.fullName || 'Commuter'}</span>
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
