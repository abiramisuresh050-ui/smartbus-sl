import React, { useState, useEffect, useRef } from 'react';
import { useDriverAuth } from '../../contexts/DriverAuthContext';
import ticketService from '../../services/ticketService';
import QrCameraScanner from '../../components/QrCameraScanner';
import {
  QrCode,
  Scan,
  CheckCircle2,
  AlertCircle,
  XCircle,
  Users,
  Bus,
  CreditCard,
  RefreshCw,
  Clock,
  Sparkles,
  Zap,
  Volume2,
  VolumeX,
  ShieldCheck,
  Check,
  X,
  Gauge,
  Radio,
} from 'lucide-react';

export default function DriverValidatorPage() {
  const { driver } = useDriverAuth();

  // Scan input & camera
  const [cameraOn, setCameraOn] = useState(false);
  const [scanInput, setScanInput] = useState('');
  const [scanning, setScanning] = useState(false);
  const [soundEnabled, setSoundEnabled] = useState(true);

  // Validation Result display state
  const [validationResult, setValidationResult] = useState(null);

  // Shift summary & history
  const [shiftData, setShiftData] = useState(null);
  const [historyLoading, setHistoryLoading] = useState(true);

  // Notification feedback
  const [feedback, setFeedback] = useState({ type: null, message: null });

  // Web Audio Beep generator (zero external mp3 dependency)
  const playSound = (isSuccess) => {
    if (!soundEnabled) return;
    try {
      const audioCtx = new (window.AudioContext || window.webkitAudioContext)();
      const osc = audioCtx.createOscillator();
      const gain = audioCtx.createGain();

      osc.connect(gain);
      gain.connect(audioCtx.destination);

      if (isSuccess) {
        // High double beep for success
        osc.frequency.setValueAtTime(880, audioCtx.currentTime); // A5
        osc.frequency.setValueAtTime(1320, audioCtx.currentTime + 0.1); // E6
        gain.gain.setValueAtTime(0.2, audioCtx.currentTime);
        gain.gain.exponentialRampToValueAtTime(0.01, audioCtx.currentTime + 0.25);
        osc.start(audioCtx.currentTime);
        osc.stop(audioCtx.currentTime + 0.25);
      } else {
        // Low buzz for failure
        osc.type = 'sawtooth';
        osc.frequency.setValueAtTime(220, audioCtx.currentTime); // A3
        gain.gain.setValueAtTime(0.3, audioCtx.currentTime);
        gain.gain.exponentialRampToValueAtTime(0.01, audioCtx.currentTime + 0.35);
        osc.start(audioCtx.currentTime);
        osc.stop(audioCtx.currentTime + 0.35);
      }
    } catch (e) {
      // AudioContext unavailable or blocked by policy
    }
  };

  // Load shift history on mount
  useEffect(() => {
    loadShiftHistory();
  }, []);

  const loadShiftHistory = async () => {
    setHistoryLoading(true);
    try {
      const data = await ticketService.getValidatorShiftHistory();
      setShiftData(data);
    } catch (err) {
      console.error('Validator history load error:', err);
    } finally {
      setHistoryLoading(false);
    }
  };

  // Handle QR Scan submission
  const handleScanSubmit = async (e, customPayload = null) => {
    if (e) e.preventDefault();
    const payload = (customPayload || scanInput).trim();

    if (!payload) {
      setFeedback({ type: 'error', message: 'Please enter or scan a valid QR code payload.' });
      return;
    }

    setScanning(true);
    try {
      const result = await ticketService.validateQrScan({
        qrPayload: payload,
        busId: driver?.assignedBusId || null,
      });

      setValidationResult(result);
      playSound(result.isValid);

      if (result.isValid) {
        setScanInput('');
        await loadShiftHistory();
      }
    } catch (err) {
      console.error('QR scan error:', err);
      playSound(false);
      setValidationResult({
        isValid: false,
        code: 'SCAN_ERROR',
        message: err.response?.data?.message || 'Server communication error during QR scan.',
      });
    } finally {
      setScanning(false);
    }
  };

  // Rejection tests: these codes are fake on purpose, the server must refuse them.
  // A real scan needs a genuine ticket/pass payload copied from a passenger's app.
  const handleTestScan = (type) => {
    if (type === 'forged-ticket') {
      // Looks like a SmartBus ticket but the signature is wrong
      handleScanSubmit(null, `SMARTBUS:TKT:TKT-${Date.now()}:1:ROUTE-100:120.00:${Math.floor(Date.now() / 1000) + 86400}:00000000`);
    } else if (type === 'forged-pass') {
      // Pass for passenger 1 without a valid signature
      handleScanSubmit(null, `SMARTBUS:PASS:1:0000000000000000`);
    } else if (type === 'unknown-ticket') {
      // Plain ticket number that does not exist
      handleScanSubmit(null, `TKT-UNKNOWN-99`);
    }
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-8 font-sans">
      {/* Toast Feedback */}
      {feedback.message && (
        <div
          className={`fixed top-5 right-5 z-50 flex items-center space-x-3 px-4 py-3 rounded-xl shadow-2xl text-xs font-semibold backdrop-blur-md border animate-in slide-in-from-top-2 ${
            feedback.type === 'error'
              ? 'bg-rose-950/90 text-rose-200 border-rose-500/40'
              : 'bg-emerald-950/90 text-emerald-200 border-emerald-500/40'
          }`}
        >
          {feedback.type === 'error' ? (
            <AlertCircle className="w-4 h-4 text-rose-400 shrink-0" />
          ) : (
            <CheckCircle2 className="w-4 h-4 text-emerald-400 shrink-0" />
          )}
          <span>{feedback.message}</span>
          <button
            onClick={() => setFeedback({ type: null, message: null })}
            className="text-slate-400 hover:text-white"
          >
            <X className="w-3.5 h-3.5" />
          </button>
        </div>
      )}

      {/* 1. Header & Live Shift Summary */}
      <div className="relative rounded-2xl overflow-hidden bg-gradient-to-r from-slate-900 via-slate-900/90 to-slate-900 border border-slate-800 p-6 sm:p-8 shadow-xl">
        <div className="flex flex-col md:flex-row md:items-center justify-between gap-6 relative z-10">
          <div>
            <div className="inline-flex items-center space-x-2 px-3 py-1 rounded-full bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 text-xs font-semibold mb-3">
              <Scan className="w-3.5 h-3.5" />
              <span>SmartBus SL On-Board Validator</span>
            </div>
            <h1 className="text-2xl sm:text-3xl font-extrabold text-white tracking-tight">
              Contactless QR & Pass Scanner
            </h1>
            <p className="mt-1 text-sm text-slate-400">
              Assigned Bus: <strong className="text-white font-mono">{driver?.assignedBusId || 'Fleet Unit'}</strong> • Driver: {driver?.fullName || 'Shift Driver'}
            </p>
          </div>

          <div className="flex items-center space-x-3">
            <button
              onClick={() => setSoundEnabled(!soundEnabled)}
              className={`p-2.5 rounded-xl border text-xs font-semibold flex items-center space-x-2 transition-colors cursor-pointer ${
                soundEnabled
                  ? 'bg-emerald-500/15 text-emerald-300 border-emerald-500/40'
                  : 'bg-slate-800 text-slate-400 border-slate-700'
              }`}
              title="Toggle Audio Feedback Beep"
            >
              {soundEnabled ? <Volume2 className="w-4 h-4" /> : <VolumeX className="w-4 h-4" />}
              <span>{soundEnabled ? 'Audio Beeper: ON' : 'Muted'}</span>
            </button>
          </div>
        </div>

        {/* Shift Stat Strips */}
        <div className="grid grid-cols-2 sm:grid-cols-4 gap-4 mt-6 pt-6 border-t border-slate-800/80">
          <div className="p-3.5 rounded-xl bg-slate-950/70 border border-slate-800/80">
            <span className="text-[10px] text-slate-500 font-bold uppercase tracking-wider block">Total Scans Today</span>
            <span className="text-2xl font-black text-white font-mono">{shiftData?.totalScansToday || 0}</span>
          </div>
          <div className="p-3.5 rounded-xl bg-slate-950/70 border border-slate-800/80">
            <span className="text-[10px] text-slate-500 font-bold uppercase tracking-wider block">Valid Boardings</span>
            <span className="text-2xl font-black text-emerald-400 font-mono">{shiftData?.validTicketsCount || 0}</span>
          </div>
          <div className="p-3.5 rounded-xl bg-slate-950/70 border border-slate-800/80">
            <span className="text-[10px] text-slate-500 font-bold uppercase tracking-wider block">Total Fare Validated</span>
            <span className="text-2xl font-black text-white font-mono">
              LKR {shiftData ? shiftData.totalFareCollected.toFixed(2) : '0.00'}
            </span>
          </div>
          <div className="p-3.5 rounded-xl bg-slate-950/70 border border-slate-800/80">
            <span className="text-[10px] text-slate-500 font-bold uppercase tracking-wider block">Bus Occupancy Now</span>
            <span className="text-2xl font-black text-emerald-300 font-mono">
              {shiftData?.currentOccupancy || 0} Passengers
            </span>
          </div>
        </div>
      </div>

      {/* 2. Scanning Cockpit & Instant Result Display */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
        {/* Scanner Viewfinder / Input Box */}
        <div className="lg:col-span-7 rounded-2xl bg-slate-900/90 border border-slate-800 p-6 shadow-xl space-y-6">
          <div className="flex items-center justify-between">
            <h2 className="text-base font-bold text-white flex items-center space-x-2">
              <QrCode className="w-5 h-5 text-emerald-400" />
              <span>Optical Scanner Viewfinder</span>
            </h2>
            <span className="text-xs text-emerald-400 flex items-center space-x-1.5 font-semibold">
              <span className="w-2 h-2 rounded-full bg-emerald-400 animate-ping" />
              <span>{scanning ? 'CHECKING…' : 'READY TO SCAN'}</span>
            </span>
          </div>

          {/* Camera Scanner Frame */}
          <div className="relative rounded-2xl overflow-hidden bg-slate-950 border-2 border-slate-800 min-h-64 flex flex-col items-center justify-center text-center shadow-inner">
            <QrCameraScanner
              active={cameraOn}
              paused={scanning}
              onDecode={(text) => handleScanSubmit(null, text)}
            />

            {!cameraOn && (
              <div className="p-6 flex flex-col items-center">
                <Scan className="w-16 h-16 text-emerald-400/40 mb-3" />
                <span className="text-sm font-bold text-white tracking-wide">
                  Camera is off
                </span>
                <span className="text-xs text-slate-400 mt-1 max-w-xs">
                  Start the camera and hold the passenger QR code inside the frame.
                </span>
              </div>
            )}
          </div>

          <button
            type="button"
            onClick={() => setCameraOn((on) => !on)}
            className={`w-full py-2.5 rounded-xl text-xs font-bold flex items-center justify-center space-x-2 transition-colors cursor-pointer ${
              cameraOn
                ? 'bg-slate-800 hover:bg-slate-700 text-slate-200 border border-slate-700'
                : 'bg-emerald-500 hover:bg-emerald-400 text-slate-950'
            }`}
          >
            <Scan className="w-4 h-4" />
            <span>{cameraOn ? 'Stop Camera' : 'Start Camera'}</span>
          </button>

          {/* Manual Input or Handheld Laser Barcode Reader */}
          <form onSubmit={handleScanSubmit} className="space-y-3">
            <label className="block text-xs font-bold text-slate-400 uppercase tracking-wider">
              Barcode / Laser Scanner Stream Input
            </label>
            <div className="flex gap-2">
              <input
                type="text"
                value={scanInput}
                onChange={(e) => setScanInput(e.target.value)}
                placeholder="Scan or paste the QR payload (SMARTBUS:TKT:... / SMARTBUS:PASS:...)"
                className="flex-1 min-w-0 px-4 py-2.5 bg-slate-950 border border-slate-800 rounded-xl text-sm font-mono text-white placeholder-slate-500 focus:outline-none focus:border-emerald-500"
              />
              <button
                type="submit"
                disabled={scanning}
                className="px-5 py-2.5 bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold text-xs rounded-xl shadow-lg shadow-emerald-500/20 transition-all flex items-center space-x-1.5 cursor-pointer shrink-0"
              >
                {scanning ? <RefreshCw className="w-4 h-4 animate-spin" /> : <span>Scan & Validate</span>}
              </button>
            </div>
          </form>

          {/* Fast Quick-Demo Scan Buttons */}
          <div className="pt-2">
            <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500 block mb-2">
              Rejection tests (fake codes, should all be refused):
            </span>
            <div className="grid grid-cols-3 gap-2">
              <button
                onClick={() => handleTestScan('forged-ticket')}
                className="py-2 px-3 rounded-xl bg-slate-950 hover:bg-emerald-950/40 border border-slate-800 hover:border-emerald-500/40 text-slate-200 text-xs font-semibold flex items-center justify-center space-x-1 transition-all cursor-pointer"
              >
                <Zap className="w-3.5 h-3.5 text-emerald-400" />
                <span>Forged Ticket</span>
              </button>
              <button
                onClick={() => handleTestScan('forged-pass')}
                className="py-2 px-3 rounded-xl bg-slate-950 hover:bg-teal-950/40 border border-slate-800 hover:border-teal-500/40 text-slate-200 text-xs font-semibold flex items-center justify-center space-x-1 transition-all cursor-pointer"
              >
                <CreditCard className="w-3.5 h-3.5 text-teal-400" />
                <span>Forged Pass</span>
              </button>
              <button
                onClick={() => handleTestScan('unknown-ticket')}
                className="py-2 px-3 rounded-xl bg-slate-950 hover:bg-rose-950/40 border border-slate-800 hover:border-rose-500/40 text-slate-200 text-xs font-semibold flex items-center justify-center space-x-1 transition-all cursor-pointer"
              >
                <XCircle className="w-3.5 h-3.5 text-rose-400" />
                <span>Unknown Ticket</span>
              </button>
            </div>
          </div>
        </div>

        {/* Validation Result Box */}
        <div className="lg:col-span-5 space-y-6">
          <div
            className={`rounded-2xl p-6 sm:p-8 border shadow-2xl transition-all ${
              !validationResult
                ? 'bg-slate-900/60 border-slate-800 text-center py-20'
                : validationResult.isValid
                ? 'bg-gradient-to-br from-emerald-950/90 via-slate-900 to-slate-950 border-emerald-500/50 shadow-emerald-500/10'
                : 'bg-gradient-to-br from-rose-950/90 via-slate-900 to-slate-950 border-rose-500/50 shadow-rose-500/10'
            }`}
          >
            {!validationResult ? (
              <div className="space-y-3">
                <Scan className="w-12 h-12 text-slate-600 mx-auto" />
                <h3 className="text-base font-bold text-white">Awaiting QR Scan</h3>
                <p className="text-xs text-slate-400 max-w-xs mx-auto">
                  Scan a commuter's boarding pass or digital ticket to inspect authenticity and update occupancy.
                </p>
              </div>
            ) : validationResult.isValid ? (
              <div className="space-y-5">
                <div className="flex items-center space-x-3">
                  <div className="w-12 h-12 rounded-2xl bg-emerald-500/20 text-emerald-400 flex items-center justify-center border border-emerald-500/40 shrink-0">
                    <CheckCircle2 className="w-7 h-7" />
                  </div>
                  <div>
                    <span className="text-[10px] font-black uppercase tracking-widest text-emerald-400 font-mono">
                      VALIDATION ACCEPTED
                    </span>
                    <h3 className="text-xl font-black text-white">Welcome Aboard!</h3>
                  </div>
                </div>

                <div className="p-4 rounded-xl bg-slate-950/80 border border-slate-800 space-y-2 text-xs">
                  <div className="flex items-center justify-between">
                    <span className="text-slate-400">Passenger:</span>
                    <strong className="text-white text-sm">{validationResult.passengerName}</strong>
                  </div>
                  {validationResult.ticketNumber && (
                    <div className="flex items-center justify-between">
                      <span className="text-slate-400">Ticket Serial:</span>
                      <span className="font-mono text-emerald-400 font-semibold">{validationResult.ticketNumber}</span>
                    </div>
                  )}
                  {validationResult.fareDeducted !== null && validationResult.fareDeducted !== undefined && (
                    <div className="flex items-center justify-between">
                      <span className="text-slate-400">Fare:</span>
                      <span className="font-mono font-bold text-white">
                        LKR {validationResult.fareDeducted.toFixed(2)}
                      </span>
                    </div>
                  )}
                  {validationResult.remainingBalance !== null && validationResult.remainingBalance !== undefined && (
                    <div className="flex items-center justify-between">
                      <span className="text-slate-400">Wallet Balance:</span>
                      <span className="font-mono text-emerald-300 font-semibold">
                        LKR {validationResult.remainingBalance.toFixed(2)}
                      </span>
                    </div>
                  )}
                  <div className="flex items-center justify-between pt-1 border-t border-slate-800/80">
                    <span className="text-slate-400">Passenger Count Now:</span>
                    <span className="font-mono font-extrabold text-emerald-400">
                      {validationResult.passengerCountNow} Passengers
                    </span>
                  </div>
                </div>

                <div className="text-[11px] text-emerald-300 bg-emerald-500/10 p-2.5 rounded-lg border border-emerald-500/20">
                  {validationResult.message}
                </div>
              </div>
            ) : (
              <div className="space-y-5">
                <div className="flex items-center space-x-3">
                  <div className="w-12 h-12 rounded-2xl bg-rose-500/20 text-rose-400 flex items-center justify-center border border-rose-500/40 shrink-0">
                    <XCircle className="w-7 h-7" />
                  </div>
                  <div>
                    <span className="text-[10px] font-black uppercase tracking-widest text-rose-400 font-mono">
                      VALIDATION REJECTED
                    </span>
                    <h3 className="text-xl font-black text-white">{validationResult.code}</h3>
                  </div>
                </div>

                <div className="p-4 rounded-xl bg-slate-950/80 border border-slate-800 space-y-2 text-xs">
                  <p className="text-rose-300 leading-relaxed font-semibold">
                    {validationResult.message}
                  </p>
                  {validationResult.passengerName && (
                    <div className="flex items-center justify-between pt-2 border-t border-slate-800/80">
                      <span className="text-slate-400">Passenger:</span>
                      <strong className="text-white">{validationResult.passengerName}</strong>
                    </div>
                  )}
                  {validationResult.ticketNumber && (
                    <div className="flex items-center justify-between">
                      <span className="text-slate-400">Ticket Serial:</span>
                      <span className="font-mono text-rose-400">{validationResult.ticketNumber}</span>
                    </div>
                  )}
                </div>

                <div className="text-[11px] text-slate-400 bg-slate-950 p-2.5 rounded-lg border border-slate-800">
                  Please instruct the commuter to present an active pass or top up their digital wallet.
                </div>
              </div>
            )}
          </div>
        </div>
      </div>

      {/* 3. Chronological Shift Boarding Stream */}
      <div className="rounded-2xl bg-slate-900/90 border border-slate-800 overflow-hidden shadow-xl">
        <div className="px-6 py-4 border-b border-slate-800 flex items-center justify-between">
          <div>
            <h3 className="text-sm font-bold text-white uppercase tracking-wider flex items-center space-x-2">
              <Clock className="w-4 h-4 text-emerald-400" />
              <span>Shift Validation Audit Log</span>
            </h3>
            <span className="text-xs text-slate-400">
              Live chronological record of passengers validated aboard this vehicle today.
            </span>
          </div>

          <button
            onClick={loadShiftHistory}
            className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 transition-colors cursor-pointer"
          >
            <RefreshCw className="w-4 h-4" />
          </button>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse text-xs">
            <thead>
              <tr className="border-b border-slate-800 bg-slate-950/50 text-slate-400 uppercase text-[10px] tracking-wider font-bold">
                <th className="py-3 px-6">Timestamp</th>
                <th className="py-3 px-6">Ticket Serial</th>
                <th className="py-3 px-6">Passenger Name</th>
                <th className="py-3 px-6">Scan Type</th>
                <th className="py-3 px-6">Fare Amount</th>
                <th className="py-3 px-6 text-right">Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800/60 font-medium">
              {!shiftData || shiftData.recentScans.length === 0 ? (
                <tr>
                  <td colSpan={6} className="py-12 text-center text-slate-500">
                    No boarding scans recorded yet during this shift.
                  </td>
                </tr>
              ) : (
                shiftData.recentScans.map((scan) => (
                  <tr key={scan.id} className="hover:bg-slate-800/40 transition-colors">
                    <td className="py-4 px-6 text-slate-400 font-mono">
                      {new Date(scan.validatedAtUtc).toLocaleTimeString([], {
                        hour: '2-digit',
                        minute: '2-digit',
                        second: '2-digit',
                      })}
                    </td>
                    <td className="py-4 px-6 font-mono text-emerald-400 font-semibold">
                      {scan.ticketNumber}
                    </td>
                    <td className="py-4 px-6 text-white font-bold">{scan.passengerName}</td>
                    <td className="py-4 px-6">
                      <span className="px-2 py-0.5 rounded-md bg-slate-800 text-slate-300 font-semibold text-[10px]">
                        {scan.scanType === 'TapPay' ? 'Pass Scan' : 'QR Ticket'}
                      </span>
                    </td>
                    <td className="py-4 px-6 font-mono font-bold text-white">
                      LKR {scan.fareAmount.toFixed(2)}
                    </td>
                    <td className="py-4 px-6 text-right">
                      <span className="inline-flex items-center space-x-1 px-2.5 py-0.5 rounded-full text-[10px] font-bold bg-emerald-500/20 text-emerald-300 border border-emerald-500/30">
                        <Check className="w-3 h-3" />
                        <span>VALIDATED</span>
                      </span>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}

