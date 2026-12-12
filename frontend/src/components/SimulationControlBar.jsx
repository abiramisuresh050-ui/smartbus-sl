import React, { useState, useEffect, useRef } from 'react';
import simulationService from '../services/simulationService';
import {
  Play,
  Pause,
  RotateCcw,
  Zap,
  Sliders,
  Sparkles,
  AlertTriangle,
  Clock,
  Radio,
  ChevronDown,
  ChevronUp,
  Activity,
  Users,
  Compass,
} from 'lucide-react';

export default function SimulationControlBar({ onTickCompleted }) {
  const [status, setStatus] = useState(null);
  const [loading, setLoading] = useState(false);
  const [expanded, setExpanded] = useState(false);
  const [selectedScenario, setSelectedScenario] = useState('Normal');
  const [selectedInterval, setSelectedInterval] = useState(3);
  const [feedback, setFeedback] = useState(null);

  const pollIntervalRef = useRef(null);

  const fetchStatus = async () => {
    try {
      const data = await simulationService.getStatus();
      setStatus(data);
      if (data?.activeScenario) setSelectedScenario(data.activeScenario);
      if (data?.tickIntervalSeconds) setSelectedInterval(data.tickIntervalSeconds);
    } catch (err) {
      console.warn('Failed to fetch simulation status:', err);
    }
  };

  useEffect(() => {
    fetchStatus();

    // Poll status periodically while component is mounted
    pollIntervalRef.current = setInterval(() => {
      fetchStatus();
    }, 3000);

    return () => {
      if (pollIntervalRef.current) clearInterval(pollIntervalRef.current);
    };
  }, []);

  const handleTogglePlay = async () => {
    setLoading(true);
    setFeedback(null);
    try {
      if (status?.isRunning) {
        await simulationService.stop();
        setFeedback('Simulation paused.');
      } else {
        await simulationService.start(selectedInterval, selectedScenario);
        setFeedback('Continuous simulation started!');
      }
      await fetchStatus();
      if (onTickCompleted) onTickCompleted();
    } catch (err) {
      console.error('Simulation toggle failed:', err);
      setFeedback('Error toggling simulation.');
    } finally {
      setLoading(false);
    }
  };

  const handleStepTick = async () => {
    setLoading(true);
    setFeedback(null);
    try {
      const result = await simulationService.stepTick(selectedScenario);
      setFeedback(result.message || 'Advanced 1 simulation step!');
      await fetchStatus();
      if (onTickCompleted) onTickCompleted();
    } catch (err) {
      console.error('Step tick failed:', err);
      setFeedback('Failed to advance tick.');
    } finally {
      setLoading(false);
    }
  };

  const handleScenarioChange = async (newScenario) => {
    setSelectedScenario(newScenario);
    try {
      await simulationService.setScenario(newScenario);
      setFeedback(`Scenario set to ${newScenario}`);
      await fetchStatus();
      if (onTickCompleted) onTickCompleted();
    } catch (err) {
      console.error('Failed to change scenario:', err);
    }
  };

  const handleResetFleet = async () => {
    if (!window.confirm('Reset all simulated buses to staggered stations along their routes?')) return;
    setLoading(true);
    setFeedback(null);
    try {
      const result = await simulationService.resetFleet();
      setFeedback(result.message || 'Fleet positions reset across route stations!');
      await fetchStatus();
      if (onTickCompleted) onTickCompleted();
    } catch (err) {
      console.error('Failed to reset simulation:', err);
      setFeedback('Error resetting fleet.');
    } finally {
      setLoading(false);
    }
  };

  const isRunning = status?.isRunning ?? false;

  const scenarios = [
    { id: 'Normal', label: 'Normal Traffic (35-48 km/h)', icon: Sparkles },
    { id: 'MorningPeakRush', label: 'Morning Peak Rush (85-98% full)', icon: Users },
    { id: 'EveningPeakRush', label: 'Evening Peak Rush (80-95% full)', icon: Users },
    { id: 'SevereCongestion', label: 'Severe Congestion (8-15 km/h)', icon: Clock },
    { id: 'HeavyRain', label: 'Monsoon Heavy Rain (16-24 km/h)', icon: Activity },
    { id: 'BreakdownAlert', label: 'Breakdown / Emergency Hazard', icon: AlertTriangle },
  ];

  return (
    <div className="bg-slate-900 border border-slate-800 rounded-2xl shadow-xl overflow-hidden transition-all">
      {/* Primary Control Bar */}
      <div className="p-3 sm:p-4 flex flex-wrap items-center justify-between gap-3">
        {/* Left: Indicator & Status */}
        <div className="flex items-center gap-3">
          <div
            className={`w-3 h-3 rounded-full ${
              isRunning ? 'bg-emerald-400 animate-ping' : 'bg-slate-600'
            }`}
          />
          <div>
            <div className="flex items-center gap-2">
              <span className="text-xs font-bold text-white uppercase tracking-wider flex items-center gap-1.5">
                <Radio className="w-3.5 h-3.5 text-indigo-400" />
                Fleet Simulation Engine
              </span>
              <span
                className={`text-[10px] px-2 py-0.5 rounded-full font-bold ${
                  isRunning
                    ? 'bg-emerald-500/15 text-emerald-400 border border-emerald-500/30'
                    : 'bg-slate-800 text-slate-400 border border-slate-700'
                }`}
              >
                {isRunning ? 'RUNNING AUTO' : 'PAUSED'}
              </span>
            </div>
            <div className="text-[11px] text-slate-400 mt-0.5 flex items-center gap-2">
              <span>{status?.busesSimulatedCount ?? 0} buses simulated</span>
              <span>•</span>
              <span>{status?.totalPingsGenerated ?? 0} GPS pings</span>
              <span>•</span>
              <span>{status?.totalBoardingEvents ?? 0} stop events</span>
            </div>
          </div>
        </div>

        {/* Center: Controls (Play/Pause, Step, Scenario, Reset) */}
        <div className="flex flex-wrap items-center gap-2">
          {/* Play/Pause Button */}
          <button
            onClick={handleTogglePlay}
            disabled={loading}
            className={`inline-flex items-center gap-1.5 px-3.5 py-1.5 rounded-xl text-xs font-bold transition-all shadow-md cursor-pointer ${
              isRunning
                ? 'bg-amber-500/20 text-amber-300 hover:bg-amber-500/30 border border-amber-500/40'
                : 'bg-emerald-600 hover:bg-emerald-500 text-white shadow-emerald-600/30'
            }`}
          >
            {isRunning ? <Pause className="w-3.5 h-3.5" /> : <Play className="w-3.5 h-3.5" />}
            <span>{isRunning ? 'Pause Loop' : 'Start Live Sim'}</span>
          </button>

          {/* Manual Step 1 Tick */}
          <button
            onClick={handleStepTick}
            disabled={loading || isRunning}
            title={isRunning ? 'Simulation is already running automatically' : 'Step 1 tick'}
            className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-200 border border-slate-700 text-xs font-semibold disabled:opacity-40 transition-all cursor-pointer"
          >
            <Zap className="w-3.5 h-3.5 text-indigo-400" />
            <span>Step 1 Tick</span>
          </button>

          {/* Scenario Selector */}
          <select
            value={selectedScenario}
            onChange={(e) => handleScenarioChange(e.target.value)}
            className="bg-slate-950 border border-slate-700 text-slate-200 text-xs rounded-xl px-2.5 py-1.5 focus:outline-none focus:ring-1 focus:ring-indigo-500"
          >
            {scenarios.map((s) => (
              <option key={s.id} value={s.id}>
                {s.label}
              </option>
            ))}
          </select>

          {/* Reset Fleet */}
          <button
            onClick={handleResetFleet}
            disabled={loading}
            title="Reset buses across route stations"
            className="p-2 rounded-xl bg-slate-800 hover:bg-rose-950/40 hover:text-rose-400 text-slate-400 border border-slate-700 transition-all cursor-pointer"
          >
            <RotateCcw className="w-3.5 h-3.5" />
          </button>

          {/* Details toggle */}
          <button
            onClick={() => setExpanded(!expanded)}
            className="p-1.5 rounded-xl bg-slate-800/60 hover:bg-slate-800 text-slate-400 hover:text-white transition-all text-xs flex items-center gap-1 border border-slate-700/60"
          >
            {expanded ? <ChevronUp className="w-4 h-4" /> : <ChevronDown className="w-4 h-4" />}
          </button>
        </div>
      </div>

      {/* Optional Feedback banner */}
      {feedback && (
        <div className="px-4 py-1.5 bg-slate-950/80 border-t border-slate-800 text-[11px] text-indigo-300 flex items-center justify-between">
          <span>{feedback}</span>
          <button onClick={() => setFeedback(null)} className="text-slate-500 hover:text-slate-300">
            ×
          </button>
        </div>
      )}

      {/* Expandable Bus Telemetry State Drawer */}
      {expanded && (
        <div className="p-4 border-t border-slate-800/80 bg-slate-950/70 space-y-3">
          <div className="flex items-center justify-between text-xs text-slate-400">
            <span className="font-semibold text-slate-300">Simulated Fleet Telemetry Roster</span>
            <span>Tick Interval: {status?.tickIntervalSeconds ?? 3}s • Scenario: {status?.activeScenario ?? 'Normal'}</span>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
            {(status?.activeBuses || []).map((bus) => {
              const occRate = bus.occupancyRate ?? 0;
              const crowdColor =
                bus.crowdLevel === 'Crowded' ? 'text-rose-400' : bus.crowdLevel === 'Moderate' ? 'text-amber-400' : 'text-emerald-400';
              return (
                <div
                  key={bus.busId}
                  className="p-3 rounded-xl bg-slate-900 border border-slate-800/80 space-y-2 text-xs"
                >
                  <div className="flex items-center justify-between">
                    <span className="font-bold text-white">{bus.registrationNumber}</span>
                    <span
                      className={`px-2 py-0.5 rounded-full text-[10px] font-semibold ${
                        bus.state === 'Moving'
                          ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20'
                          : bus.state === 'Breakdown'
                          ? 'bg-rose-500/15 text-rose-400 border border-rose-500/30'
                          : 'bg-cyan-500/10 text-cyan-400 border border-cyan-500/20'
                      }`}
                    >
                      {bus.state}
                    </span>
                  </div>

                  <div className="text-[11px] text-slate-400">
                    <div>Route {bus.routeNumber} ({bus.direction})</div>
                    <div className="truncate text-slate-300 mt-0.5">
                      {bus.currentStation} → {bus.nextStation}
                    </div>
                  </div>

                  <div className="flex items-center justify-between text-[11px] pt-1 border-t border-slate-800">
                    <span className="text-slate-400">Speed: <strong className="text-white">{bus.speedKmh} km/h</strong></span>
                    <span className={crowdColor}>
                      {bus.currentOccupancy}/{bus.capacity} ({occRate}%)
                    </span>
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}

