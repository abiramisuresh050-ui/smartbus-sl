import React from 'react';

export default function App() {
  return (
    <div className="min-h-screen bg-slate-900 text-white flex flex-col items-center justify-center p-6">
      <header className="text-center max-w-xl">
        <div className="inline-flex items-center gap-2 px-3 py-1 bg-emerald-500/10 text-emerald-400 text-xs font-semibold rounded-full border border-emerald-500/20 mb-4">
          <span className="w-2 h-2 rounded-full bg-emerald-400 animate-pulse"></span>
          SmartBus SL Fleet System
        </div>
        <h1 className="text-4xl font-extrabold tracking-tight sm:text-5xl bg-gradient-to-r from-emerald-400 to-teal-300 bg-clip-text text-transparent">
          SmartBus SL
        </h1>
        <p className="mt-4 text-slate-400 leading-relaxed">
          Intelligent Transit Management Platform with Real-Time Occupancy Analysis, ByteTrack Line-Crossing Detection, and Dynamic ETA Forecasting.
        </p>
      </header>
    </div>
  );
}

