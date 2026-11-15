import React, { useState, useEffect, useCallback } from 'react';
import analyticsService from '../../services/analyticsService';
import routeService from '../../services/routeService';
import {
  BarChart3,
  TrendingUp,
  Users,
  Bus,
  DollarSign,
  CheckCircle2,
  Clock,
  AlertTriangle,
  RefreshCw,
  Layers,
  Flame,
  ShieldCheck,
  CreditCard,
  QrCode,
  ArrowUpRight,
  Filter,
  Calendar,
  Sparkles,
  ChevronRight,
  MapPin,
  Percent,
} from 'lucide-react';

export default function AdminAnalyticsPage() {
  const [activeTab, setActiveTab] = useState('all'); // 'all', 'crowding', 'peak', 'revenue', 'drivers'
  const [revenuePeriod, setRevenuePeriod] = useState('7d');
  const [selectedRouteId, setSelectedRouteId] = useState('');
  const [availableRoutes, setAvailableRoutes] = useState([]);

  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState(null);

  // Data states
  const [overview, setOverview] = useState(null);
  const [crowdingData, setCrowdingData] = useState(null);
  const [peakLoadData, setPeakLoadData] = useState([]);
  const [revenueData, setRevenueData] = useState(null);
  const [driverData, setDriverData] = useState(null);

  // Load available routes for corridor filter
  useEffect(() => {
    routeService.getRoutes()
      .then(routes => setAvailableRoutes(routes || []))
      .catch(err => console.warn('Could not load routes for filter:', err));
  }, []);

  const fetchAllAnalytics = useCallback(async (isRefresh = false) => {
    if (isRefresh) setRefreshing(true);
    else setLoading(true);
    setError(null);

    try {
      const [ov, cr, pk, rev, dr] = await Promise.all([
        analyticsService.getOverview().catch(() => null),
        analyticsService.getCrowdingHeatmaps(selectedRouteId || null).catch(() => null),
        analyticsService.getPeakHourlyLoad().catch(() => []),
        analyticsService.getRevenueBreakdown(revenuePeriod).catch(() => null),
        analyticsService.getDriverCompliance().catch(() => null),
      ]);

      setOverview(ov);
      setCrowdingData(cr);
      setPeakLoadData(Array.isArray(pk) ? pk : []);
      setRevenueData(rev);
      setDriverData(dr);
    } catch (err) {
      console.error('Failed to load fleet analytics:', err);
      setError('Failed to load fleet analytics. Please try again.');
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, [selectedRouteId, revenuePeriod]);

  useEffect(() => {
    fetchAllAnalytics();
  }, [fetchAllAnalytics]);

  // Safe helpers for JSON camelCase / PascalCase
  const getProp = (obj, key1, key2, fallback = 0) => {
    if (!obj) return fallback;
    return obj[key1] !== undefined ? obj[key1] : (obj[key2] !== undefined ? obj[key2] : fallback);
  };

  const getCongestionBadge = (level) => {
    const lvl = (level || 'Low').toLowerCase();
    if (lvl.includes('critical')) {
      return (
        <span className="px-2.5 py-1 rounded-full text-xs font-semibold bg-rose-500/15 text-rose-400 border border-rose-500/30 flex items-center gap-1">
          <span className="w-1.5 h-1.5 rounded-full bg-rose-500 animate-ping" />
          Critical ({level})
        </span>
      );
    }
    if (lvl.includes('high')) {
      return (
        <span className="px-2.5 py-1 rounded-full text-xs font-semibold bg-amber-500/15 text-amber-400 border border-amber-500/30">
          High ({level})
        </span>
      );
    }
    if (lvl.includes('moderate')) {
      return (
        <span className="px-2.5 py-1 rounded-full text-xs font-semibold bg-cyan-500/15 text-cyan-400 border border-cyan-500/30">
          Moderate
        </span>
      );
    }
    return (
      <span className="px-2.5 py-1 rounded-full text-xs font-semibold bg-emerald-500/15 text-emerald-400 border border-emerald-500/30">
        Normal / Low
      </span>
    );
  };

  // Find max passenger count in peakLoadData for relative bar heights
  const maxPeakPassengerCount = Math.max(
    ...(peakLoadData.map(p => getProp(p, 'passengerCount', 'PassengerCount', 0))),
    100
  );

  // Find max revenue point in dailyTrend for relative bar heights
  const dailyTrend = getProp(revenueData, 'dailyTrend', 'DailyTrend', []);
  const maxDayRevenue = Math.max(
    ...(dailyTrend.map(d => getProp(d, 'revenueLkr', 'RevenueLkr', 0))),
    1000
  );

  return (
    <div className="space-y-8 max-w-7xl mx-auto pb-12 font-sans">
      {/* Top Header Banner */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 p-6 rounded-2xl bg-gradient-to-r from-slate-900 via-slate-900 to-indigo-950/40 border border-slate-800 shadow-xl">
        <div>
          <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-indigo-500/10 text-indigo-400 text-xs font-semibold border border-indigo-500/20 mb-3">
            <Sparkles className="w-3.5 h-3.5 text-indigo-400" />
            <span>NTC Transit Intelligence Hub</span>
          </div>
          <h1 className="text-2xl md:text-3xl font-extrabold text-white flex items-center gap-3">
            <BarChart3 className="w-8 h-8 text-indigo-400" />
            Fleet Analytics & Crowding Insights
          </h1>
          <p className="text-sm text-slate-400 mt-1 max-w-2xl">
            Real-time corridor congestion heatmaps, operating hourly load curves, digital ticketing revenue breakdown, and driver shift compliance metrics.
          </p>
        </div>

        <div className="flex items-center gap-3 self-start md:self-center">
          <button
            onClick={() => fetchAllAnalytics(true)}
            disabled={refreshing || loading}
            className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-xl bg-slate-800 hover:bg-slate-700/80 text-xs font-semibold text-slate-200 border border-slate-700 transition-all cursor-pointer disabled:opacity-50 shadow-sm"
          >
            <RefreshCw className={`w-4 h-4 text-slate-400 ${refreshing ? 'animate-spin text-indigo-400' : ''}`} />
            <span>{refreshing ? 'Refreshing...' : 'Refresh Insights'}</span>
          </button>
        </div>
      </div>

      {error && (
        <div className="p-4 rounded-xl bg-rose-950/50 border border-rose-800/80 text-rose-300 flex items-center justify-between text-sm">
          <div className="flex items-center space-x-2">
            <AlertTriangle className="w-5 h-5 text-rose-400 shrink-0" />
            <span>{error}</span>
          </div>
          <button
            onClick={() => fetchAllAnalytics()}
            className="text-xs bg-rose-900/60 hover:bg-rose-900 px-3 py-1.5 rounded-lg font-semibold text-white transition-colors"
          >
            Retry
          </button>
        </div>
      )}

      {/* High-Level Executive KPI Header Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">
        {/* Total Passengers */}
        <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800 hover:border-slate-700 transition-all shadow-md group">
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-slate-400 uppercase tracking-wider">Passengers Today</span>
            <div className="p-2 rounded-xl bg-indigo-500/10 text-indigo-400 group-hover:scale-110 transition-transform">
              <Users className="w-5 h-5" />
            </div>
          </div>
          <div className="mt-3 flex items-baseline justify-between">
            <span className="text-2xl font-bold text-white tracking-tight">
              {loading ? '...' : (getProp(overview, 'totalPassengersToday', 'TotalPassengersToday', 0)).toLocaleString()}
            </span>
            <span className="inline-flex items-center text-xs font-semibold text-emerald-400">
              <ArrowUpRight className="w-3.5 h-3.5 mr-0.5" />
              +{getProp(overview, 'passengerGrowthPercent', 'PassengerGrowthPercent', 8.4)}%
            </span>
          </div>
          <p className="mt-1 text-xs text-slate-500">Boardings & validated tickets</p>
        </div>

        {/* Total Revenue */}
        <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800 hover:border-slate-700 transition-all shadow-md group">
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-slate-400 uppercase tracking-wider">Revenue Today</span>
            <div className="p-2 rounded-xl bg-emerald-500/10 text-emerald-400 group-hover:scale-110 transition-transform">
              <DollarSign className="w-5 h-5" />
            </div>
          </div>
          <div className="mt-3 flex items-baseline justify-between">
            <span className="text-2xl font-bold text-white tracking-tight">
              LKR {loading ? '...' : (getProp(overview, 'totalRevenueTodayLkr', 'TotalRevenueTodayLkr', 0)).toLocaleString(undefined, { minimumFractionDigits: 0, maximumFractionDigits: 0 })}
            </span>
            <span className="inline-flex items-center text-xs font-semibold text-emerald-400">
              <ArrowUpRight className="w-3.5 h-3.5 mr-0.5" />
              +{getProp(overview, 'revenueGrowthPercent', 'RevenueGrowthPercent', 12.2)}%
            </span>
          </div>
          <p className="mt-1 text-xs text-slate-500">QR purchases & NFC taps</p>
        </div>

        {/* Fleet Utilization */}
        <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800 hover:border-slate-700 transition-all shadow-md group">
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-slate-400 uppercase tracking-wider">Fleet Utilization</span>
            <div className="p-2 rounded-xl bg-cyan-500/10 text-cyan-400 group-hover:scale-110 transition-transform">
              <Bus className="w-5 h-5" />
            </div>
          </div>
          <div className="mt-3 flex items-baseline justify-between">
            <span className="text-2xl font-bold text-white tracking-tight">
              {loading ? '...' : `${getProp(overview, 'fleetUtilizationPercent', 'FleetUtilizationPercent', 85.7)}%`}
            </span>
            <span className="text-xs font-semibold text-slate-400">
              {getProp(overview, 'activeBusesCount', 'ActiveBusesCount', 0)} / {getProp(overview, 'totalBusesCount', 'TotalBusesCount', 0)} Buses
            </span>
          </div>
          <p className="mt-1 text-xs text-slate-500">Avg speed: {getProp(overview, 'averageFleetSpeedKmh', 'AverageFleetSpeedKmh', 32.5)} km/h</p>
        </div>

        {/* On-Time Performance (OTP) */}
        <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800 hover:border-slate-700 transition-all shadow-md group">
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-slate-400 uppercase tracking-wider">On-Time Rate</span>
            <div className="p-2 rounded-xl bg-teal-500/10 text-teal-400 group-hover:scale-110 transition-transform">
              <CheckCircle2 className="w-5 h-5" />
            </div>
          </div>
          <div className="mt-3 flex items-baseline justify-between">
            <span className="text-2xl font-bold text-white tracking-tight">
              {loading ? '...' : `${getProp(overview, 'onTimePerformancePercent', 'OnTimePerformancePercent', 94.5)}%`}
            </span>
            <span className="text-xs font-semibold text-emerald-400">Target 90%+</span>
          </div>
          <p className="mt-1 text-xs text-slate-500">
            {getProp(overview, 'completedTripsToday', 'CompletedTripsToday', 0)} completed, {getProp(overview, 'delayedTripsToday', 'DelayedTripsToday', 0)} delayed
          </p>
        </div>

        {/* Average Fleet Occupancy */}
        <div className="p-5 rounded-2xl bg-slate-900/90 border border-slate-800 hover:border-slate-700 transition-all shadow-md group">
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-slate-400 uppercase tracking-wider">Avg Occupancy</span>
            <div className="p-2 rounded-xl bg-amber-500/10 text-amber-400 group-hover:scale-110 transition-transform">
              <Flame className="w-5 h-5" />
            </div>
          </div>
          <div className="mt-3 flex items-baseline justify-between">
            <span className="text-2xl font-bold text-white tracking-tight">
              {loading ? '...' : `${getProp(overview, 'averageFleetOccupancyRate', 'AverageFleetOccupancyRate', 58.0)}%`}
            </span>
            <span className="text-xs font-semibold text-amber-400">Moderate</span>
          </div>
          <p className="mt-1 text-xs text-slate-500">Telemetry over past 60 min</p>
        </div>
      </div>

      {/* Navigation Tabs Bar */}
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-800 pb-2">
        <div className="flex flex-wrap gap-2">
          {[
            { id: 'all', label: 'All Insights', icon: Layers },
            { id: 'crowding', label: 'Corridor Crowding & Heatmaps', icon: Flame },
            { id: 'peak', label: 'Peak Hourly Load', icon: Clock },
            { id: 'revenue', label: 'Revenue & Fares', icon: DollarSign },
            { id: 'drivers', label: 'Driver Compliance', icon: ShieldCheck },
          ].map(tab => {
            const Icon = tab.icon;
            const isActive = activeTab === tab.id;
            return (
              <button
                key={tab.id}
                onClick={() => setActiveTab(tab.id)}
                className={`inline-flex items-center gap-2 px-4 py-2.5 rounded-xl text-xs font-semibold transition-all cursor-pointer ${
                  isActive
                    ? 'bg-indigo-600 text-white shadow-lg shadow-indigo-600/30'
                    : 'bg-slate-900/80 text-slate-400 hover:text-white hover:bg-slate-800 border border-slate-800/80'
                }`}
              >
                <Icon className="w-4 h-4" />
                <span>{tab.label}</span>
              </button>
            );
          })}
        </div>

        {/* Global Corridor Filter (for crowding) */}
        {(activeTab === 'all' || activeTab === 'crowding') && (
          <div className="flex items-center gap-2 text-xs">
            <Filter className="w-3.5 h-3.5 text-slate-400" />
            <span className="text-slate-400">Corridor:</span>
            <select
              value={selectedRouteId}
              onChange={(e) => setSelectedRouteId(e.target.value)}
              className="bg-slate-900 border border-slate-700 text-slate-200 rounded-lg px-2.5 py-1.5 focus:outline-none focus:ring-1 focus:ring-indigo-500 text-xs"
            >
              <option value="">All Route Corridors</option>
              {availableRoutes.map(r => (
                <option key={r.routeId || r.id} value={r.routeId || r.id}>
                  Route {r.routeNumber} ({r.origin} → {r.destination})
                </option>
              ))}
            </select>
          </div>
        )}
      </div>

      {/* ============================================================== */}
      {/* SECTION 1: CORRIDOR CONGESTION & CROWD HEATMAPS               */}
      {/* ============================================================== */}
      {(activeTab === 'all' || activeTab === 'crowding') && (
        <div className="space-y-6">
          <div className="flex items-center justify-between">
            <div>
              <h2 className="text-lg font-bold text-white flex items-center gap-2">
                <Flame className="w-5 h-5 text-amber-400" />
                Corridor Congestion & Crowding Heatmaps
              </h2>
              <p className="text-xs text-slate-400 mt-0.5">
                Live occupancy distribution, corridor pinch-points, and top station bottlenecks
              </p>
            </div>
          </div>

          {/* Crowd Distribution Spectrum Bar */}
          {crowdingData?.crowdDistribution && (
            <div className="p-5 rounded-2xl bg-slate-900 border border-slate-800 shadow-md space-y-4">
              <div className="flex items-center justify-between">
                <span className="text-xs font-semibold text-slate-300 uppercase tracking-wider">
                  Fleet Crowd Density Spectrum
                </span>
                <span className="text-xs text-slate-500">Based on computer-vision & sensor telemetry</span>
              </div>

              {/* Stacked Multi-Color Progress Bar */}
              <div className="w-full h-3 rounded-full bg-slate-800 overflow-hidden flex">
                <div
                  style={{ width: `${getProp(crowdingData.crowdDistribution, 'lowPercent', 'LowPercent', 40)}%` }}
                  className="bg-emerald-500 h-full transition-all"
                  title={`Low: ${getProp(crowdingData.crowdDistribution, 'lowPercent', 'LowPercent', 40)}%`}
                />
                <div
                  style={{ width: `${getProp(crowdingData.crowdDistribution, 'moderatePercent', 'ModeratePercent', 35)}%` }}
                  className="bg-cyan-500 h-full transition-all"
                  title={`Moderate: ${getProp(crowdingData.crowdDistribution, 'moderatePercent', 'ModeratePercent', 35)}%`}
                />
                <div
                  style={{ width: `${getProp(crowdingData.crowdDistribution, 'crowdedPercent', 'CrowdedPercent', 15)}%` }}
                  className="bg-amber-500 h-full transition-all"
                  title={`Crowded: ${getProp(crowdingData.crowdDistribution, 'crowdedPercent', 'CrowdedPercent', 15)}%`}
                />
                <div
                  style={{ width: `${getProp(crowdingData.crowdDistribution, 'fullPercent', 'FullPercent', 10)}%` }}
                  className="bg-rose-500 h-full transition-all"
                  title={`Full/Standing: ${getProp(crowdingData.crowdDistribution, 'fullPercent', 'FullPercent', 10)}%`}
                />
              </div>

              {/* Legend with percentages and count */}
              <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 text-xs pt-1">
                <div className="p-3 rounded-xl bg-slate-950/60 border border-slate-800 flex items-center justify-between">
                  <div className="flex items-center gap-2">
                    <span className="w-2.5 h-2.5 rounded-full bg-emerald-500" />
                    <span className="text-slate-300 font-medium">Low (&lt;45%)</span>
                  </div>
                  <span className="font-bold text-emerald-400">
                    {getProp(crowdingData.crowdDistribution, 'lowPercent', 'LowPercent', 40)}%
                  </span>
                </div>
                <div className="p-3 rounded-xl bg-slate-950/60 border border-slate-800 flex items-center justify-between">
                  <div className="flex items-center gap-2">
                    <span className="w-2.5 h-2.5 rounded-full bg-cyan-500" />
                    <span className="text-slate-300 font-medium">Moderate (45-70%)</span>
                  </div>
                  <span className="font-bold text-cyan-400">
                    {getProp(crowdingData.crowdDistribution, 'moderatePercent', 'ModeratePercent', 35)}%
                  </span>
                </div>
                <div className="p-3 rounded-xl bg-slate-950/60 border border-slate-800 flex items-center justify-between">
                  <div className="flex items-center gap-2">
                    <span className="w-2.5 h-2.5 rounded-full bg-amber-500" />
                    <span className="text-slate-300 font-medium">Crowded (70-90%)</span>
                  </div>
                  <span className="font-bold text-amber-400">
                    {getProp(crowdingData.crowdDistribution, 'crowdedPercent', 'CrowdedPercent', 15)}%
                  </span>
                </div>
                <div className="p-3 rounded-xl bg-slate-950/60 border border-slate-800 flex items-center justify-between">
                  <div className="flex items-center gap-2">
                    <span className="w-2.5 h-2.5 rounded-full bg-rose-500" />
                    <span className="text-slate-300 font-medium">Full / Overload</span>
                  </div>
                  <span className="font-bold text-rose-400">
                    {getProp(crowdingData.crowdDistribution, 'fullPercent', 'FullPercent', 10)}%
                  </span>
                </div>
              </div>
            </div>
          )}

          {/* Corridor Congestion Cards & Station Bottlenecks Grid */}
          <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
            {/* Route Corridors List (2 cols on lg) */}
            <div className="lg:col-span-2 space-y-4">
              <h3 className="text-sm font-semibold text-slate-300 uppercase tracking-wider flex items-center gap-2">
                <Bus className="w-4 h-4 text-indigo-400" />
                Transit Route Corridor Congestion Indices
              </h3>

              <div className="space-y-3">
                {(crowdingData?.routeMetrics || []).length === 0 ? (
                  <div className="p-8 text-center bg-slate-900 rounded-xl border border-slate-800 text-slate-400 text-sm">
                    No route corridor metrics recorded for today.
                  </div>
                ) : (
                  (crowdingData?.routeMetrics || []).map((route) => {
                    const occRate = getProp(route, 'averageOccupancyRate', 'AverageOccupancyRate', 60);
                    const congestion = getProp(route, 'congestionLevel', 'CongestionLevel', 'Moderate');
                    return (
                      <div
                        key={route.routeId || route.RouteId}
                        className="p-4 rounded-xl bg-slate-900 border border-slate-800 hover:border-slate-700 transition-all shadow-sm"
                      >
                        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2">
                          <div className="flex items-center gap-3">
                            <span className="px-3 py-1 rounded-lg bg-indigo-500/20 text-indigo-300 font-bold text-sm border border-indigo-500/30">
                              Route {getProp(route, 'routeNumber', 'RouteNumber')}
                            </span>
                            <div>
                              <h4 className="text-sm font-bold text-white">
                                {getProp(route, 'routeName', 'RouteName')}
                              </h4>
                              <p className="text-xs text-slate-400">
                                {getProp(route, 'totalDistanceKm', 'TotalDistanceKm')} km • {getProp(route, 'activeBusesCount', 'ActiveBusesCount')} buses deployed • Peak: {getProp(route, 'peakHourPeriod', 'PeakHourPeriod')}
                              </p>
                            </div>
                          </div>
                          <div>{getCongestionBadge(congestion)}</div>
                        </div>

                        {/* Occupancy Progress Bar */}
                        <div className="mt-4 space-y-1.5">
                          <div className="flex justify-between text-xs">
                            <span className="text-slate-400">Average Occupancy Rate</span>
                            <span className="font-bold text-white">{occRate}%</span>
                          </div>
                          <div className="w-full h-2 rounded-full bg-slate-800 overflow-hidden">
                            <div
                              style={{ width: `${Math.min(occRate, 100)}%` }}
                              className={`h-full rounded-full transition-all ${
                                occRate >= 90
                                  ? 'bg-rose-500'
                                  : occRate >= 70
                                  ? 'bg-amber-500'
                                  : occRate >= 45
                                  ? 'bg-cyan-500'
                                  : 'bg-emerald-500'
                              }`}
                            />
                          </div>
                        </div>

                        <div className="mt-3 pt-3 border-t border-slate-800/80 flex items-center justify-between text-xs text-slate-400">
                          <span>Today's Total Corridor Ridership:</span>
                          <span className="font-semibold text-slate-200">
                            {(getProp(route, 'totalPassengersToday', 'TotalPassengersToday', 0)).toLocaleString()} passengers
                          </span>
                        </div>
                      </div>
                    );
                  })
                )}
              </div>
            </div>

            {/* Top Station Bottlenecks (1 col on lg) */}
            <div className="space-y-4">
              <h3 className="text-sm font-semibold text-slate-300 uppercase tracking-wider flex items-center gap-2">
                <MapPin className="w-4 h-4 text-amber-400" />
                Critical Station Bottlenecks
              </h3>

              <div className="p-4 rounded-2xl bg-slate-900 border border-slate-800 shadow-md space-y-3">
                {(crowdingData?.topStationBottlenecks || []).length === 0 ? (
                  <p className="text-xs text-slate-500 py-4 text-center">No station bottlenecks detected.</p>
                ) : (
                  (crowdingData?.topStationBottlenecks || []).slice(0, 6).map((station, idx) => (
                    <div
                      key={station.stopId || station.StopId || idx}
                      className="p-3 rounded-xl bg-slate-950/70 border border-slate-800/80 hover:border-slate-700 transition-all flex items-center justify-between gap-3"
                    >
                      <div className="flex items-center gap-3">
                        <span className="w-6 h-6 rounded-full bg-slate-800 text-slate-300 font-bold text-xs flex items-center justify-center shrink-0">
                          #{idx + 1}
                        </span>
                        <div>
                          <p className="text-xs font-bold text-white truncate max-w-[140px] sm:max-w-[170px]">
                            {getProp(station, 'stationName', 'StationName')}
                          </p>
                          <span className="text-[11px] text-slate-400">
                            Route {getProp(station, 'routeNumber', 'RouteNumber')} • Stop #{getProp(station, 'sequenceOrder', 'SequenceOrder')}
                          </span>
                        </div>
                      </div>

                      <div className="text-right shrink-0">
                        <div className="text-xs font-bold text-amber-400">
                          {getProp(station, 'totalBoardings', 'TotalBoardings')} in
                        </div>
                        <span className="text-[10px] text-slate-400">
                          {getProp(station, 'averageDwellCongestion', 'AverageDwellCongestion')}% dwell
                        </span>
                      </div>
                    </div>
                  ))
                )}
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ============================================================== */}
      {/* SECTION 2: OPERATING HOURLY LOAD PROFILE                      */}
      {/* ============================================================== */}
      {(activeTab === 'all' || activeTab === 'peak') && (
        <div className="p-6 rounded-2xl bg-slate-900 border border-slate-800 shadow-xl space-y-6">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <h2 className="text-lg font-bold text-white flex items-center gap-2">
                <Clock className="w-5 h-5 text-indigo-400" />
                Operating Hourly Passenger Load Profile (06:00 - 22:00)
              </h2>
              <p className="text-xs text-slate-400 mt-0.5">
                Visual passenger boardings curve highlighting peak morning (07:00-09:00) and evening (17:00-19:00) rush hours
              </p>
            </div>

            <div className="flex items-center gap-3 text-xs">
              <span className="inline-flex items-center gap-1.5 text-rose-400">
                <span className="w-2.5 h-2.5 rounded-sm bg-rose-500" /> Peak Hours
              </span>
              <span className="inline-flex items-center gap-1.5 text-indigo-400">
                <span className="w-2.5 h-2.5 rounded-sm bg-indigo-500" /> Standard Off-Peak
              </span>
            </div>
          </div>

          {/* Bar Chart Visualization */}
          <div className="pt-6 pb-2 overflow-x-auto">
            <div className="min-w-[650px] flex items-end gap-2.5 sm:gap-4 h-56 px-2 border-b border-slate-800">
              {peakLoadData.map((point) => {
                const count = getProp(point, 'passengerCount', 'PassengerCount', 0);
                const isPeak = getProp(point, 'isPeakPeriod', 'IsPeakPeriod', false);
                const occ = getProp(point, 'averageOccupancyPercent', 'AverageOccupancyPercent', 0);
                const heightPercent = Math.max(8, Math.round((count / maxPeakPassengerCount) * 100));

                return (
                  <div
                    key={point.hour || point.Hour}
                    className="flex-1 flex flex-col items-center gap-2 group relative h-full justify-end cursor-pointer"
                  >
                    {/* Tooltip on Hover */}
                    <div className="absolute -top-14 opacity-0 group-hover:opacity-100 transition-opacity bg-slate-950 text-white text-[11px] py-1.5 px-2.5 rounded-lg border border-slate-700 shadow-xl pointer-events-none whitespace-nowrap z-20">
                      <div className="font-bold">{getProp(point, 'hourLabel', 'HourLabel')}</div>
                      <div>{count} passengers • {occ}% occ</div>
                    </div>

                    {/* Bar */}
                    <div
                      style={{ height: `${heightPercent}%` }}
                      className={`w-full rounded-t-lg transition-all group-hover:brightness-125 ${
                        isPeak
                          ? 'bg-gradient-to-t from-rose-600 to-amber-500 shadow-lg shadow-rose-950/50'
                          : 'bg-gradient-to-t from-indigo-700 to-cyan-500'
                      }`}
                    />

                    {/* Label below axis */}
                    <span className="text-[11px] font-medium text-slate-400 group-hover:text-white transition-colors">
                      {getProp(point, 'hourLabel', 'HourLabel')}
                    </span>
                  </div>
                );
              })}
            </div>
          </div>

          {/* Quick Peak Stats Row */}
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 pt-2">
            <div className="p-4 rounded-xl bg-slate-950/60 border border-slate-800 flex items-center justify-between">
              <div>
                <span className="text-xs text-slate-400">Morning Peak Window</span>
                <p className="text-sm font-bold text-white mt-0.5">07:00 - 09:00 AM</p>
              </div>
              <span className="px-2.5 py-1 rounded-lg bg-amber-500/10 text-amber-400 text-xs font-bold border border-amber-500/20">
                Avg 91% Full
              </span>
            </div>

            <div className="p-4 rounded-xl bg-slate-950/60 border border-slate-800 flex items-center justify-between">
              <div>
                <span className="text-xs text-slate-400">Evening Peak Window</span>
                <p className="text-sm font-bold text-white mt-0.5">17:00 - 19:00 PM</p>
              </div>
              <span className="px-2.5 py-1 rounded-lg bg-rose-500/10 text-rose-400 text-xs font-bold border border-rose-500/20">
                Avg 97% Full
              </span>
            </div>

            <div className="p-4 rounded-xl bg-slate-950/60 border border-slate-800 flex items-center justify-between">
              <div>
                <span className="text-xs text-slate-400">Recommended Fleet Action</span>
                <p className="text-sm font-bold text-indigo-300 mt-0.5">Dispatch Reserve Buses</p>
              </div>
              <span className="px-2.5 py-1 rounded-lg bg-indigo-500/10 text-indigo-400 text-xs font-bold border border-indigo-500/20">
                +4 Standby
              </span>
            </div>
          </div>
        </div>
      )}

      {/* ============================================================== */}
      {/* SECTION 3: REVENUE BREAKDOWN & FARE ANALYTICS                 */}
      {/* ============================================================== */}
      {(activeTab === 'all' || activeTab === 'revenue') && (
        <div className="space-y-6">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <h2 className="text-lg font-bold text-white flex items-center gap-2">
                <DollarSign className="w-5 h-5 text-emerald-400" />
                Ticketing & Revenue Breakdown
              </h2>
              <p className="text-xs text-slate-400 mt-0.5">
                Financial performance, daily transaction trends, payment modes, and route revenue shares
              </p>
            </div>

            {/* Period Selector Toggle */}
            <div className="flex items-center gap-1.5 p-1 rounded-xl bg-slate-900 border border-slate-800 text-xs">
              {[
                { id: 'today', label: 'Today' },
                { id: '7d', label: '7 Days' },
                { id: '30d', label: '30 Days' },
              ].map(p => (
                <button
                  key={p.id}
                  onClick={() => setRevenuePeriod(p.id)}
                  className={`px-3 py-1.5 rounded-lg font-medium transition-all cursor-pointer ${
                    revenuePeriod === p.id
                      ? 'bg-emerald-600 text-white shadow-sm'
                      : 'text-slate-400 hover:text-white'
                  }`}
                >
                  {p.label}
                </button>
              ))}
            </div>
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
            {/* Daily Trend & Route Share (2 cols on lg) */}
            <div className="lg:col-span-2 space-y-6">
              {/* Daily Trend Visualizer */}
              <div className="p-6 rounded-2xl bg-slate-900 border border-slate-800 shadow-md space-y-4">
                <div className="flex items-center justify-between">
                  <div>
                    <h3 className="text-sm font-bold text-white">Daily Revenue Volume</h3>
                    <p className="text-xs text-slate-400">
                      Total LKR {getProp(revenueData, 'totalRevenueLkr', 'TotalRevenueLkr', 0).toLocaleString()} across {getProp(revenueData, 'totalTicketsSold', 'TotalTicketsSold', 0)} tickets (Avg fare: LKR {getProp(revenueData, 'averageFareLkr', 'AverageFareLkr', 65)})
                    </p>
                  </div>
                </div>

                <div className="pt-4 flex items-end gap-3 h-44 px-2 border-b border-slate-800">
                  {dailyTrend.map((day, idx) => {
                    const rev = getProp(day, 'revenueLkr', 'RevenueLkr', 0);
                    const tix = getProp(day, 'ticketsCount', 'TicketsCount', 0);
                    const height = Math.max(12, Math.round((rev / maxDayRevenue) * 100));

                    return (
                      <div
                        key={day.fullDate || day.FullDate || idx}
                        className="flex-1 flex flex-col items-center gap-2 group relative h-full justify-end cursor-pointer"
                      >
                        {/* Hover Tooltip */}
                        <div className="absolute -top-12 opacity-0 group-hover:opacity-100 transition-opacity bg-slate-950 text-white text-[11px] py-1.5 px-2.5 rounded-lg border border-slate-700 shadow-xl pointer-events-none whitespace-nowrap z-20">
                          <div className="font-bold">LKR {rev.toLocaleString()}</div>
                          <div className="text-slate-400">{tix} tickets</div>
                        </div>

                        {/* Bar */}
                        <div
                          style={{ height: `${height}%` }}
                          className="w-full rounded-t-lg bg-gradient-to-t from-emerald-600 to-teal-400 group-hover:brightness-125 transition-all"
                        />

                        {/* Date Label */}
                        <span className="text-[11px] font-medium text-slate-400 group-hover:text-white transition-colors">
                          {getProp(day, 'dateLabel', 'DateLabel')}
                        </span>
                      </div>
                    );
                  })}
                </div>
              </div>

              {/* Route Revenue Shares */}
              <div className="p-6 rounded-2xl bg-slate-900 border border-slate-800 shadow-md space-y-4">
                <h3 className="text-sm font-bold text-white flex items-center gap-2">
                  <TrendingUp className="w-4 h-4 text-emerald-400" />
                  Route Revenue Contribution
                </h3>

                <div className="space-y-3">
                  {(revenueData?.routeRevenue || []).length === 0 ? (
                    <p className="text-xs text-slate-500 py-3 text-center">No route revenue recorded.</p>
                  ) : (
                    (revenueData?.routeRevenue || []).map((route) => {
                      const share = getProp(route, 'revenueSharePercent', 'RevenueSharePercent', 0);
                      return (
                        <div key={route.routeId || route.RouteId} className="space-y-1.5">
                          <div className="flex items-center justify-between text-xs">
                            <span className="font-semibold text-slate-200">
                              Route {getProp(route, 'routeNumber', 'RouteNumber')} ({getProp(route, 'routeName', 'RouteName')})
                            </span>
                            <span className="font-bold text-white">
                              LKR {(getProp(route, 'revenueLkr', 'RevenueLkr', 0)).toLocaleString()} ({share}%)
                            </span>
                          </div>
                          <div className="w-full h-2 rounded-full bg-slate-800 overflow-hidden">
                            <div
                              style={{ width: `${share}%` }}
                              className="h-full rounded-full bg-gradient-to-r from-emerald-500 to-teal-400"
                            />
                          </div>
                        </div>
                      );
                    })
                  )}
                </div>
              </div>
            </div>

            {/* Payment Modes & Ticket Types (1 col on lg) */}
            <div className="space-y-6">
              {/* Payment Categories (QR vs Contactless) */}
              <div className="p-5 rounded-2xl bg-slate-900 border border-slate-800 shadow-md space-y-4">
                <h3 className="text-sm font-bold text-white flex items-center gap-2">
                  <CreditCard className="w-4 h-4 text-cyan-400" />
                  Fare Payment Modes
                </h3>

                <div className="space-y-3">
                  {(revenueData?.paymentCategories || []).map((cat, idx) => (
                    <div
                      key={idx}
                      className="p-3.5 rounded-xl bg-slate-950/60 border border-slate-800 space-y-2"
                    >
                      <div className="flex items-center justify-between text-xs">
                        <div className="flex items-center gap-2">
                          {cat.categoryName?.includes('QR') ? (
                            <QrCode className="w-4 h-4 text-indigo-400" />
                          ) : (
                            <CreditCard className="w-4 h-4 text-emerald-400" />
                          )}
                          <span className="font-semibold text-slate-200">{cat.categoryName}</span>
                        </div>
                        <span className="font-bold text-white">{cat.percentage}%</span>
                      </div>
                      <div className="flex justify-between text-[11px] text-slate-400">
                        <span>LKR {(cat.revenueLkr || 0).toLocaleString()}</span>
                        <span>{(cat.transactionCount || 0).toLocaleString()} scans</span>
                      </div>
                    </div>
                  ))}
                </div>
              </div>

              {/* Ticket Type Breakdown */}
              <div className="p-5 rounded-2xl bg-slate-900 border border-slate-800 shadow-md space-y-4">
                <h3 className="text-sm font-bold text-white flex items-center gap-2">
                  <Percent className="w-4 h-4 text-indigo-400" />
                  Ticket Tier Breakdown
                </h3>

                <div className="space-y-3">
                  {(revenueData?.ticketTypeBreakdown || []).map((tier, idx) => (
                    <div
                      key={idx}
                      className="p-3 rounded-xl bg-slate-950/60 border border-slate-800 flex items-center justify-between text-xs"
                    >
                      <div>
                        <p className="font-bold text-white">{tier.ticketType}</p>
                        <span className="text-[11px] text-slate-400">{tier.soldCount} passes issued</span>
                      </div>
                      <div className="text-right">
                        <p className="font-bold text-emerald-400">LKR {(tier.revenueLkr || 0).toLocaleString()}</p>
                        <span className="text-[10px] text-slate-400">{tier.percentage}%</span>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ============================================================== */}
      {/* SECTION 4: DRIVER COMPLIANCE & SHIFT ADHERENCE                 */}
      {/* ============================================================== */}
      {(activeTab === 'all' || activeTab === 'drivers') && (
        <div className="p-6 rounded-2xl bg-slate-900 border border-slate-800 shadow-xl space-y-6">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <h2 className="text-lg font-bold text-white flex items-center gap-2">
                <ShieldCheck className="w-5 h-5 text-teal-400" />
                Driver Shift Compliance & Safety Adherence
              </h2>
              <p className="text-xs text-slate-400 mt-0.5">
                On-time dispatch rate, shift completion scores, and passenger throughput per driver
              </p>
            </div>

            <div className="flex items-center gap-4 text-xs font-semibold">
              <span className="text-slate-400">
                Active Drivers: <span className="text-white">{getProp(driverData, 'activeDriversToday', 'ActiveDriversToday', 0)} / {getProp(driverData, 'totalDriversCount', 'TotalDriversCount', 0)}</span>
              </span>
              <span className="text-slate-400">
                Avg Fleet OTP: <span className="text-emerald-400">{getProp(driverData, 'averageOnTimePerformancePercent', 'AverageOnTimePerformancePercent', 95)}%</span>
              </span>
            </div>
          </div>

          {/* Drivers Table */}
          <div className="overflow-x-auto rounded-xl border border-slate-800">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-950/80 text-slate-400 uppercase tracking-wider border-b border-slate-800 font-semibold">
                <tr>
                  <th className="py-3 px-4">Driver</th>
                  <th className="py-3 px-4">Assigned Bus</th>
                  <th className="py-3 px-4">Status</th>
                  <th className="py-3 px-4">Shifts Completed</th>
                  <th className="py-3 px-4">On-Time Rate</th>
                  <th className="py-3 px-4">Passengers Carried</th>
                  <th className="py-3 px-4 text-right">Compliance Score</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800/60">
                {(driverData?.drivers || []).length === 0 ? (
                  <tr>
                    <td colSpan="7" className="py-8 text-center text-slate-500">
                      No driver compliance records available.
                    </td>
                  </tr>
                ) : (
                  (driverData?.drivers || []).map((driver) => {
                    const otp = getProp(driver, 'onTimeRatePercent', 'OnTimeRatePercent', 95);
                    const score = getProp(driver, 'complianceScorePercent', 'ComplianceScorePercent', 95);
                    const status = getProp(driver, 'status', 'Status', 'Off Duty');
                    const isOnDuty = status === 'On Duty';

                    return (
                      <tr key={driver.driverId || driver.DriverId} className="hover:bg-slate-800/40 transition-colors">
                        <td className="py-3 px-4">
                          <div className="font-bold text-white">{getProp(driver, 'fullName', 'FullName')}</div>
                          <span className="text-[11px] text-slate-400">#{getProp(driver, 'driverNumber', 'DriverNumber')}</span>
                        </td>
                        <td className="py-3 px-4 font-mono text-slate-300">
                          {getProp(driver, 'assignedBusRegistration', 'AssignedBusRegistration') || 'Standby'}
                        </td>
                        <td className="py-3 px-4">
                          <span
                            className={`px-2 py-0.5 rounded-full text-[11px] font-semibold ${
                              isOnDuty
                                ? 'bg-emerald-500/15 text-emerald-400 border border-emerald-500/30'
                                : 'bg-slate-800 text-slate-400 border border-slate-700'
                            }`}
                          >
                            {status}
                          </span>
                        </td>
                        <td className="py-3 px-4 text-slate-300">
                          {getProp(driver, 'completedShifts', 'CompletedShifts')} / {getProp(driver, 'totalShiftsToday', 'TotalShiftsToday')}
                          {getProp(driver, 'delayedShifts', 'DelayedShifts') > 0 && (
                            <span className="text-amber-400 text-[10px] ml-1">
                              ({getProp(driver, 'delayedShifts', 'DelayedShifts')} delayed)
                            </span>
                          )}
                        </td>
                        <td className="py-3 px-4">
                          <span className={`font-bold ${otp >= 90 ? 'text-emerald-400' : 'text-amber-400'}`}>
                            {otp}%
                          </span>
                        </td>
                        <td className="py-3 px-4 text-slate-300">
                          {(getProp(driver, 'passengersTransported', 'PassengersTransported', 0)).toLocaleString()}
                        </td>
                        <td className="py-3 px-4 text-right">
                          <span className="px-2.5 py-1 rounded-lg bg-indigo-500/15 text-indigo-300 font-bold border border-indigo-500/30">
                            {score}%
                          </span>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}

