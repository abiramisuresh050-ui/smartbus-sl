import React, { useState, useEffect } from 'react';
import { useAuth } from '../../contexts/AuthContext';
import { authService } from '../../services/authService';
import {
  Bus,
  Activity,
  Users,
  Route,
  Camera,
  CheckCircle2,
  Clock,
  ArrowUpRight,
  TrendingUp,
  RefreshCw,
  Cpu,
} from 'lucide-react';

export default function AdminDashboardPage() {
  const { admin } = useAuth();
  const [backendHealth, setBackendHealth] = useState(null);
  const [isRefreshing, setIsRefreshing] = useState(false);

  const fetchHealth = async () => {
    setIsRefreshing(true);
    try {
      const data = await authService.getStatus();
      setBackendHealth(data);
    } catch (err) {
      console.error('Failed to get status:', err);
    } finally {
      setIsRefreshing(false);
    }
  };

  useEffect(() => {
    fetchHealth();
  }, []);

  return (
    <div className="space-y-8 max-w-7xl mx-auto">
      {/* Top Welcome Banner */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 p-6 rounded-2xl bg-gradient-to-r from-slate-900 via-slate-900 to-emerald-950/40 border border-slate-800 shadow-xl">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-emerald-500/10 text-emerald-400 text-xs font-semibold border border-emerald-500/20 mb-3">
            <span className="w-2 h-2 rounded-full bg-emerald-400 animate-pulse"></span>
            <span>Route 750 Fleet Operations</span>
          </div>
          <h1 className="text-2xl md:text-3xl font-extrabold text-white">
            Welcome back, {admin?.fullName || 'Fleet Administrator'}
          </h1>
          <p className="text-sm text-slate-400 mt-1">
            Overview of the Route 750 pilot. Fleet figures below are static samples; see Live Fleet Tracking for current data.
          </p>
        </div>

        <button
          onClick={fetchHealth}
          disabled={isRefreshing}
          className="self-start md:self-center inline-flex items-center space-x-2 px-4 py-2.5 rounded-xl bg-slate-800 hover:bg-slate-700/80 text-xs font-semibold text-slate-200 border border-slate-700 transition-all cursor-pointer disabled:opacity-50"
        >
          <RefreshCw className={`w-3.5 h-3.5 ${isRefreshing ? 'animate-spin' : ''}`} />
          <span>Refresh System Health</span>
        </button>
      </div>

      {/* Metric Stat Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
        {/* Card 1: Fleet Registered */}
        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-3">
            <span className="text-xs font-semibold uppercase tracking-wider">Registered Fleet</span>
            <div className="p-2 rounded-xl bg-emerald-500/10 text-emerald-400">
              <Bus className="w-5 h-5" />
            </div>
          </div>
          <div className="text-3xl font-black text-white">2 Buses (sample)</div>
          <div className="mt-2 flex items-center text-xs text-emerald-400 font-medium">
            <CheckCircle2 className="w-3.5 h-3.5 mr-1" />
            <span>Database Seeded (Route 750)</span>
          </div>
        </div>

        {/* Card 2: Live Fleet Telemetry */}
        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-3">
            <span className="text-xs font-semibold uppercase tracking-wider">Telemetry Streams</span>
            <div className="p-2 rounded-xl bg-teal-500/10 text-teal-400">
              <Users className="w-5 h-5" />
            </div>
          </div>
          <div className="text-3xl font-black text-slate-300">Standby</div>
          <div className="mt-2 flex items-center text-xs text-slate-400 font-medium">
            <span className="px-2 py-0.5 rounded-md bg-slate-800 border border-slate-700 mr-1.5 font-bold">
              0 Active Feeds
            </span>
            <span>Awaiting edge broadcast</span>
          </div>
        </div>

        {/* Card 3: Edge AI Vision Engine */}
        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-3">
            <span className="text-xs font-semibold uppercase tracking-wider">Edge AI Model</span>
            <div className="p-2 rounded-xl bg-indigo-500/10 text-indigo-400">
              <Cpu className="w-5 h-5" />
            </div>
          </div>
          <div className="text-2xl font-black text-white truncate">YOLOv8 + IoU Tracker</div>
          <div className="mt-2 flex items-center text-xs text-indigo-400 font-medium">
            <Camera className="w-3.5 h-3.5 mr-1" />
            <span>Line-Crossing IN/OUT Ready</span>
          </div>
        </div>

        {/* Card 4: Backend Health (Real API) */}
        <div className="p-5 rounded-2xl bg-slate-900/80 border border-slate-800 shadow-lg">
          <div className="flex items-center justify-between text-slate-400 mb-3">
            <span className="text-xs font-semibold uppercase tracking-wider">API Core Status</span>
            <div className="p-2 rounded-xl bg-emerald-500/10 text-emerald-400">
              <Activity className="w-5 h-5" />
            </div>
          </div>
          <div className="text-3xl font-black text-white">
            {backendHealth?.status || 'Unknown'}
          </div>
          <div className="mt-2 flex items-center text-xs text-emerald-400 font-medium">
            <CheckCircle2 className="w-3.5 h-3.5 mr-1" />
            <span>API & SQL database check</span>
          </div>
        </div>
      </div>

      {/* Fleet Live Table Section */}
      <div className="rounded-2xl bg-slate-900/80 border border-slate-800 shadow-xl overflow-hidden">
        <div className="p-6 border-b border-slate-800/80 flex items-center justify-between">
          <div>
            <h2 className="text-lg font-bold text-white">Route 750 Seeded Fleet Units</h2>
            <p className="text-xs text-slate-400 mt-0.5">
              Static sample rows, not live data
            </p>
          </div>
          <span className="text-xs text-slate-500 font-mono">Sample Data</span>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm text-slate-300">
            <thead className="bg-slate-950/60 text-xs uppercase font-semibold text-slate-400 tracking-wider border-b border-slate-800">
              <tr>
                <th className="px-6 py-4">Bus Identifier</th>
                <th className="px-6 py-4">Registration</th>
                <th className="px-6 py-4">Vehicle Model</th>
                <th className="px-6 py-4">Capacity</th>
                <th className="px-6 py-4">Crowd Density</th>
                <th className="px-6 py-4 text-right">Telemetry Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800/60">
              <tr className="hover:bg-slate-800/30 transition-colors">
                <td className="px-6 py-4 font-semibold text-white flex items-center space-x-3">
                  <div className="w-8 h-8 rounded-lg bg-emerald-500/20 text-emerald-400 flex items-center justify-center">
                    <Bus className="w-4 h-4" />
                  </div>
                  <span>BUS-750-01</span>
                </td>
                <td className="px-6 py-4 font-mono text-xs">ND-4521</td>
                <td className="px-6 py-4">Ashok Leyland Viking</td>
                <td className="px-6 py-4 font-mono">54 Seats</td>
                <td className="px-6 py-4 text-xs text-slate-400">
                  0 / 54 (Standby)
                </td>
                <td className="px-6 py-4 text-right text-xs text-amber-400 font-medium">
                  Standby • Awaiting Broadcast
                </td>
              </tr>

              <tr className="hover:bg-slate-800/30 transition-colors">
                <td className="px-6 py-4 font-semibold text-white flex items-center space-x-3">
                  <div className="w-8 h-8 rounded-lg bg-emerald-500/20 text-emerald-400 flex items-center justify-center">
                    <Bus className="w-4 h-4" />
                  </div>
                  <span>BUS-750-02</span>
                </td>
                <td className="px-6 py-4 font-mono text-xs">WP-8932</td>
                <td className="px-6 py-4">Tata Marcopolo</td>
                <td className="px-6 py-4 font-mono">54 Seats</td>
                <td className="px-6 py-4 text-xs text-slate-400">
                  0 / 54 (Standby)
                </td>
                <td className="px-6 py-4 text-right text-xs text-amber-400 font-medium">
                  Standby • Awaiting Broadcast
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}

