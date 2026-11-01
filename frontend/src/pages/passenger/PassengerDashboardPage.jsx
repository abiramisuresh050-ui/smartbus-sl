import React, { useState } from 'react';
import { usePassengerAuth } from '../../contexts/PassengerAuthContext';
import {
  Bus,
  CreditCard,
  MapPin,
  Clock,
  Users,
  Navigation,
  ArrowUpRight,
  TrendingUp,
  CheckCircle2,
  AlertCircle,
  Plus,
  RefreshCw,
  Sparkles,
  QrCode,
  ShieldCheck,
  ChevronRight,
  Compass,
  Phone,
  Calendar,
  Radio,
  FileText,
} from 'lucide-react';

export default function PassengerDashboardPage() {
  const { passenger } = usePassengerAuth();

  // Transit pass balance (Real initial state: LKR 0.00 until wallet/payment module is connected)
  const [passBalance, setPassBalance] = useState(0.0);
  const [topUpModalOpen, setTopUpModalOpen] = useState(false);
  const [topUpAmount, setTopUpAmount] = useState('1000');
  const [topUpSuccess, setTopUpSuccess] = useState(null);

  // Live bus fleet tracking (Empty initial state: will populate from live GPS/telemetry feed)
  const [buses, setBuses] = useState([]);

  // Commuter travel history (Empty initial state: will populate from passenger trip logging API)
  const [recentTrips, setRecentTrips] = useState([]);

  const handleTopUpSubmit = (e) => {
    e.preventDefault();
    const amount = parseFloat(topUpAmount);
    if (!isNaN(amount) && amount > 0) {
      const newTotal = passBalance + amount;
      setPassBalance(newTotal);
      setTopUpSuccess(`Topped up LKR ${amount.toFixed(2)} (Payment Gateway integration pending).`);
      setTimeout(() => {
        setTopUpModalOpen(false);
        setTopUpSuccess(null);
      }, 1800);
    }
  };

  const getCrowdBreadcrumb = (level) => {
    switch (level) {
      case 'Low':
        return {
          bg: 'bg-emerald-500/10 text-emerald-400 border-emerald-500/20',
          dot: 'bg-emerald-400',
          label: 'Low Crowd (Seats Available)',
        };
      case 'Moderate':
        return {
          bg: 'bg-amber-500/10 text-amber-400 border-amber-500/20',
          dot: 'bg-amber-400',
          label: 'Moderate (Few Seats)',
        };
      case 'Crowded':
        return {
          bg: 'bg-rose-500/10 text-rose-400 border-rose-500/20',
          dot: 'bg-rose-400',
          label: 'Crowded (Standing Only)',
        };
      default:
        return {
          bg: 'bg-slate-500/10 text-slate-400 border-slate-500/20',
          dot: 'bg-slate-400',
          label: 'Normal',
        };
    }
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-8 font-sans">
      {/* 1. Commuter Welcome Banner (Real user data from backend) */}
      <div className="relative rounded-2xl overflow-hidden bg-gradient-to-r from-slate-900 via-slate-900/90 to-slate-900 border border-slate-800 p-6 sm:p-8 shadow-xl">
        <div className="absolute top-0 right-0 -mr-16 -mt-16 w-64 h-64 bg-emerald-500/10 rounded-full blur-3xl pointer-events-none" />

        <div className="flex flex-col md:flex-row md:items-center justify-between gap-6 relative z-10">
          <div>
            <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 text-xs font-semibold mb-3">
              <Sparkles className="w-3.5 h-3.5" />
              <span>Verified SmartBus SL Commuter</span>
            </div>
            <h1 className="text-2xl sm:text-3xl font-extrabold text-white tracking-tight">
              Ayubowan, {passenger?.fullName || 'Transit Commuter'}!
            </h1>
            <p className="mt-1 text-sm text-slate-400">
              Your digital public transit pass is active. Pilot Route 750 telemetry integration is online.
            </p>
            <div className="mt-4 flex flex-wrap items-center gap-4 text-xs text-slate-400">
              <span className="flex items-center space-x-1.5">
                <Phone className="w-3.5 h-3.5 text-slate-500" />
                <span>{passenger?.phoneNumber || 'No phone recorded'}</span>
              </span>
              {passenger?.nicNumber && (
                <span className="flex items-center space-x-1.5">
                  <CreditCard className="w-3.5 h-3.5 text-slate-500" />
                  <span>NIC: {passenger.nicNumber}</span>
                </span>
              )}
              <span className="flex items-center space-x-1.5">
                <Calendar className="w-3.5 h-3.5 text-slate-500" />
                <span>
                  Member since{' '}
                  {passenger?.createdAtUtc
                    ? new Date(passenger.createdAtUtc).toLocaleDateString()
                    : '2026'}
                </span>
              </span>
            </div>
          </div>

          {/* Quick Actions */}
          <div className="flex flex-wrap items-center gap-3">
            <button
              onClick={() => setTopUpModalOpen(true)}
              className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-xl font-bold text-xs text-slate-950 bg-gradient-to-r from-emerald-400 to-teal-400 hover:from-emerald-300 hover:to-teal-300 shadow-lg shadow-emerald-500/20 transition-all cursor-pointer"
            >
              <Plus className="w-4 h-4" />
              <span>Top Up Pass</span>
            </button>
            <button
              onClick={() => alert(`NFC Commuter Pass ready for turnstiles: SL-PASS-750-${passenger?.id || '0000'}`)}
              className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-xl font-bold text-xs text-slate-200 bg-slate-800 hover:bg-slate-700 border border-slate-700 transition-all cursor-pointer"
            >
              <QrCode className="w-4 h-4 text-emerald-400" />
              <span>Show Boarding QR</span>
            </button>
          </div>
        </div>
      </div>

      {/* 2. Primary Cards Grid: Digital NFC Pass & Corridor Summary */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Digital Transit Pass Card */}
        <div className="rounded-2xl p-6 bg-gradient-to-br from-emerald-950/70 via-slate-900 to-slate-950 border border-emerald-500/30 shadow-xl relative overflow-hidden flex flex-col justify-between">
          <div className="absolute top-0 right-0 p-6 opacity-10">
            <Bus className="w-36 h-36 text-emerald-400" />
          </div>

          <div>
            <div className="flex items-center justify-between mb-6">
              <div className="flex items-center space-x-2">
                <div className="w-8 h-8 rounded-lg bg-emerald-400 text-slate-950 flex items-center justify-center font-black text-sm">
                  SL
                </div>
                <div>
                  <span className="text-xs font-bold text-white tracking-wider uppercase">SmartBus SL</span>
                  <span className="block text-[10px] text-emerald-400 font-mono">DIGITAL TRANSIT PASS</span>
                </div>
              </div>
              <div className="w-6 h-6 rounded-md bg-emerald-500/20 border border-emerald-400/40 flex items-center justify-center">
                <CreditCard className="w-3.5 h-3.5 text-emerald-300" />
              </div>
            </div>

            <div className="text-xs text-slate-400 uppercase tracking-wider mb-1 font-semibold">Available Fare Balance</div>
            <div className="text-3xl sm:text-4xl font-black text-white font-mono flex items-baseline space-x-2">
              <span className="text-base sm:text-lg font-bold text-emerald-400">LKR</span>
              <span>{passBalance.toFixed(2)}</span>
            </div>
            {passBalance === 0 && (
              <span className="inline-block mt-2 text-[10px] text-amber-300/80 bg-amber-500/10 px-2 py-0.5 rounded border border-amber-500/20">
                Wallet module pending payment gateway setup
              </span>
            )}
          </div>

          <div className="mt-8 pt-4 border-t border-slate-800/80 flex items-center justify-between text-xs">
            <div>
              <span className="text-[10px] text-slate-500 uppercase tracking-wider block">Pass Holder</span>
              <span className="font-semibold text-slate-200">{passenger?.fullName || 'Commuter'}</span>
            </div>
            <div className="text-right">
              <span className="text-[10px] text-slate-500 uppercase tracking-wider block">Pass Number</span>
              <span className="font-mono font-semibold text-emerald-400">
                SL-750-{passenger?.id?.toString().padStart(4, '0') || '1024'}
              </span>
            </div>
          </div>
        </div>

        {/* Live Corridor Quick Stats */}
        <div className="rounded-2xl p-6 bg-slate-900/90 border border-slate-800 flex flex-col justify-between">
          <div>
            <div className="flex items-center justify-between mb-4">
              <h2 className="text-sm font-bold text-white uppercase tracking-wider flex items-center space-x-2">
                <Navigation className="w-4 h-4 text-emerald-400" />
                <span>Pilot Corridor 750</span>
              </h2>
              <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20">
                CORRIDOR ACTIVE
              </span>
            </div>
            <p className="text-xs text-slate-400 leading-relaxed mb-4">
              Colombo Fort ↔ Battaramulla ↔ Athurugiriya corridor waypoint framework is ready.
            </p>

            <div className="space-y-3">
              <div className="flex items-center justify-between p-3 rounded-xl bg-slate-950/60 border border-slate-800/80">
                <span className="text-xs text-slate-400">Active Live Telemetry Feeds:</span>
                <span className="text-xs font-bold text-slate-300 font-mono">
                  {buses.length > 0 ? `${buses.length} Active` : '0 Feeds Streaming'}
                </span>
              </div>
              <div className="flex items-center justify-between p-3 rounded-xl bg-slate-950/60 border border-slate-800/80">
                <span className="text-xs text-slate-400">Scheduled Corridor Headway:</span>
                <span className="text-xs font-bold text-emerald-400 font-mono">10 - 15 Mins</span>
              </div>
              <div className="flex items-center justify-between p-3 rounded-xl bg-slate-950/60 border border-slate-800/80">
                <span className="text-xs text-slate-400">Corridor Fare Stages:</span>
                <span className="text-xs font-bold text-white font-mono">LKR 40.00 – LKR 70.00</span>
              </div>
            </div>
          </div>
        </div>

        {/* Commuter Safety & Assistance */}
        <div className="rounded-2xl p-6 bg-slate-900/90 border border-slate-800 flex flex-col justify-between">
          <div>
            <div className="flex items-center justify-between mb-4">
              <h2 className="text-sm font-bold text-white uppercase tracking-wider flex items-center space-x-2">
                <ShieldCheck className="w-4 h-4 text-teal-400" />
                <span>Commuter Support</span>
              </h2>
            </div>
            <p className="text-xs text-slate-400 leading-relaxed mb-4">
              Need assistance on Route 750 or lost an item aboard a transit unit? Dedicated dispatchers are on duty.
            </p>

            <div className="p-4 rounded-xl bg-teal-500/10 border border-teal-500/20 space-y-2 mb-4">
              <div className="flex items-center justify-between">
                <span className="text-xs text-slate-300 font-medium">SLTB Transit Emergency:</span>
                <span className="text-sm font-black text-teal-300 font-mono">1955</span>
              </div>
              <div className="flex items-center justify-between">
                <span className="text-xs text-slate-300 font-medium">Route 750 Controller:</span>
                <span className="text-xs font-bold text-teal-300 font-mono">011-286-4411</span>
              </div>
            </div>
          </div>

          <button
            onClick={() => alert('Commuter Transit Advisory: Please tap-and-go with your card at boarding stations.')}
            className="w-full py-2.5 px-4 rounded-xl text-xs font-semibold text-slate-300 bg-slate-800/80 hover:bg-slate-700/80 border border-slate-700 transition-colors"
          >
            View Passenger Travel Guidelines
          </button>
        </div>
      </div>

      {/* 3. Real-Time Bus Fleet & Crowd Density Tracker (Live Feed Hook) */}
      <div className="rounded-2xl bg-slate-900/90 border border-slate-800 p-6 shadow-xl">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 mb-6">
          <div>
            <div className="flex items-center space-x-2">
              <h2 className="text-lg font-bold text-white">Live Route 750 Buses & Crowd Levels</h2>
              <span className="w-2 h-2 rounded-full bg-slate-500"></span>
            </div>
            <p className="text-xs text-slate-400 mt-0.5">
              Awaiting live Edge AI computer vision passenger counting and GPS telemetry broadcasts.
            </p>
          </div>
          <button
            onClick={() => {
              // Refresh action
              alert('Searching for active vehicle telemetry streams on Route 750...');
            }}
            className="inline-flex items-center space-x-1.5 px-3 py-1.5 rounded-lg text-xs font-semibold text-slate-300 bg-slate-800 hover:bg-slate-700 border border-slate-700 transition-all cursor-pointer self-start sm:self-auto"
          >
            <RefreshCw className="w-3.5 h-3.5 text-emerald-400" />
            <span>Check Telemetry Feeds</span>
          </button>
        </div>

        {/* Empty State when no live buses are broadcasting */}
        {buses.length === 0 ? (
          <div className="text-center py-12 px-4 rounded-xl bg-slate-950/40 border border-slate-800/80">
            <div className="w-12 h-12 rounded-2xl bg-emerald-500/10 text-emerald-400 flex items-center justify-center mx-auto mb-3 border border-emerald-500/20">
              <Bus className="w-6 h-6 text-slate-400" />
            </div>
            <h3 className="text-sm font-bold text-white mb-1">No Active Buses Broadcasting on Route 750</h3>
            <p className="text-xs text-slate-400 max-w-md mx-auto leading-relaxed">
              Real-time vehicle GPS positions, arrival ETAs, and Edge AI passenger crowd levels (Low / Moderate / Crowded) will automatically stream here once the live fleet telemetry module is connected.
            </p>
          </div>
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
            {buses.map((bus) => {
              const crowd = getCrowdBreadcrumb(bus.crowdLevel);
              return (
                <div
                  key={bus.id}
                  className="rounded-xl p-5 bg-slate-950/70 border border-slate-800 flex flex-col justify-between space-y-4"
                >
                  <div>
                    <div className="flex items-center justify-between mb-2">
                      <div className="flex items-center space-x-2">
                        <div className="w-8 h-8 rounded-lg bg-slate-900 border border-slate-800 text-emerald-400 flex items-center justify-center font-bold text-xs">
                          <Bus className="w-4 h-4" />
                        </div>
                        <div>
                          <div className="text-sm font-extrabold text-white font-mono">{bus.id}</div>
                          <div className="text-[11px] text-slate-400 font-semibold">{bus.direction}</div>
                        </div>
                      </div>
                      <div className="text-right">
                        <div className="text-lg font-black text-emerald-400 font-mono">
                          {bus.etaMinutes} min
                        </div>
                        <div className="text-[10px] text-slate-500 uppercase tracking-wider font-semibold">ETA to Stop</div>
                      </div>
                    </div>

                    <div className="mt-3 p-3 rounded-lg bg-slate-900/60 border border-slate-800/80 space-y-1 text-xs">
                      <div className="flex items-center justify-between text-slate-300">
                        <span className="text-slate-500">Current:</span>
                        <span className="font-semibold">{bus.currentStop}</span>
                      </div>
                      <div className="flex items-center justify-between text-slate-300">
                        <span className="text-slate-500">Next stop:</span>
                        <span className="font-semibold text-emerald-300">{bus.nextStop}</span>
                      </div>
                    </div>
                  </div>

                  <div>
                    <div className="flex items-center justify-between text-xs mb-1.5">
                      <span className="text-slate-400 flex items-center space-x-1">
                        <Users className="w-3.5 h-3.5 text-slate-500" />
                        <span>Crowd Density:</span>
                      </span>
                      <span className={`inline-flex items-center space-x-1 px-2 py-0.5 rounded-full text-[10px] font-bold border ${crowd.bg}`}>
                        <span className={`w-1.5 h-1.5 rounded-full ${crowd.dot}`} />
                        <span>{crowd.label}</span>
                      </span>
                    </div>

                    <div className="w-full bg-slate-800 h-2 rounded-full overflow-hidden">
                      <div
                        className={`h-full ${
                          bus.crowdLevel === 'Low'
                            ? 'bg-emerald-400'
                            : bus.crowdLevel === 'Moderate'
                            ? 'bg-amber-400'
                            : 'bg-rose-500'
                        }`}
                        style={{ width: `${bus.crowdPercentage}%` }}
                      />
                    </div>
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </div>

      {/* 4. Recent Commuter Trips & Travel History (Empty State Hook) */}
      <div className="rounded-2xl bg-slate-900/90 border border-slate-800 p-6 shadow-xl">
        <div className="flex items-center justify-between mb-4">
          <div>
            <h2 className="text-base font-bold text-white">Your Recent Transit Trips</h2>
            <p className="text-xs text-slate-400">Boarding and tap-out history on Sri Lanka transit corridors</p>
          </div>
        </div>

        {recentTrips.length === 0 ? (
          <div className="text-center py-10 px-4 rounded-xl bg-slate-950/40 border border-slate-800/80">
            <Clock className="w-8 h-8 text-slate-600 mx-auto mb-2" />
            <h4 className="text-xs font-bold text-slate-300">No Trips Recorded Yet</h4>
            <p className="text-[11px] text-slate-500 max-w-sm mx-auto mt-1">
              Your turnstile tap-ins, corridor routes, vehicle registrations, and fare deductions will appear here as you travel.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead>
                <tr className="border-b border-slate-800 text-slate-400 uppercase tracking-wider font-semibold">
                  <th className="py-3 px-4">Trip ID / Date</th>
                  <th className="py-3 px-4">Corridor & Vehicle</th>
                  <th className="py-3 px-4">Origin ↔ Destination</th>
                  <th className="py-3 px-4">Fare (LKR)</th>
                  <th className="py-3 px-4 text-right">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800/60 font-medium text-slate-300">
                {recentTrips.map((trip) => (
                  <tr key={trip.id} className="hover:bg-slate-800/30 transition-colors">
                    <td className="py-3 px-4 font-mono font-bold text-white">{trip.id}</td>
                    <td className="py-3 px-4">{trip.route}</td>
                    <td className="py-3 px-4">{trip.from} → {trip.to}</td>
                    <td className="py-3 px-4 font-mono font-bold text-white">LKR {trip.fare.toFixed(2)}</td>
                    <td className="py-3 px-4 text-right">{trip.status}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Top-Up Modal */}
      {topUpModalOpen && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl p-6 sm:p-8 max-w-md w-full shadow-2xl relative">
            <h3 className="text-lg font-bold text-white mb-2 flex items-center space-x-2">
              <CreditCard className="w-5 h-5 text-emerald-400" />
              <span>Top Up SmartBus SL Transit Pass</span>
            </h3>
            <p className="text-xs text-slate-400 mb-6">
              Recharge your digital fare pass. Payment gateway integration will be connected in the wallet module.
            </p>

            {topUpSuccess ? (
              <div className="p-4 rounded-xl bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 text-xs font-semibold flex items-center space-x-2">
                <CheckCircle2 className="w-5 h-5" />
                <span>{topUpSuccess}</span>
              </div>
            ) : (
              <form onSubmit={handleTopUpSubmit} className="space-y-4">
                <div>
                  <label className="block text-xs font-semibold text-slate-300 uppercase tracking-wider mb-2">
                    Select Recharge Amount (LKR)
                  </label>
                  <div className="grid grid-cols-3 gap-2 mb-3">
                    {['500', '1000', '2000'].map((amt) => (
                      <button
                        key={amt}
                        type="button"
                        onClick={() => setTopUpAmount(amt)}
                        className={`py-2 px-3 rounded-xl text-xs font-bold font-mono transition-all border ${
                          topUpAmount === amt
                            ? 'bg-emerald-500/20 text-emerald-300 border-emerald-500/50'
                            : 'bg-slate-800/80 text-slate-400 border-slate-700 hover:text-white'
                        }`}
                      >
                        LKR {amt}
                      </button>
                    ))}
                  </div>
                  <input
                    type="number"
                    min="100"
                    step="50"
                    value={topUpAmount}
                    onChange={(e) => setTopUpAmount(e.target.value)}
                    className="w-full px-3 py-2.5 bg-slate-950 border border-slate-800 rounded-xl text-white font-mono text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500"
                    placeholder="Enter custom amount"
                    required
                  />
                </div>

                <div className="pt-2 flex items-center justify-end space-x-3">
                  <button
                    type="button"
                    onClick={() => setTopUpModalOpen(false)}
                    className="px-4 py-2 rounded-xl text-xs font-semibold text-slate-400 hover:text-white bg-slate-800 border border-slate-700"
                  >
                    Cancel
                  </button>
                  <button
                    type="submit"
                    className="px-4 py-2 rounded-xl text-xs font-bold text-slate-950 bg-gradient-to-r from-emerald-400 to-teal-400 hover:from-emerald-300 hover:to-teal-300 shadow-md shadow-emerald-500/20"
                  >
                    Confirm Top Up
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
