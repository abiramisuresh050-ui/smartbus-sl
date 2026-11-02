import React, { useRef } from 'react';
import {
  FileText,
  Printer,
  X,
  CheckCircle2,
  ShieldCheck,
  Bus,
  Calendar,
  Clock,
  MapPin,
  CreditCard,
  Hash,
} from 'lucide-react';

export default function TransitReceiptModal({ receipt, onClose }) {
  const receiptRef = useRef(null);

  if (!receipt) return null;

  const handlePrint = () => {
    window.print();
  };

  return (
    <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-md flex items-center justify-center p-4 overflow-y-auto">
      {/* Container with print-specific styling */}
      <div className="bg-slate-900 border border-slate-800 rounded-3xl max-w-lg w-full p-6 space-y-6 shadow-2xl animate-fade-in font-sans text-slate-100 my-8">
        {/* Modal Top Bar (Hidden during print) */}
        <div className="flex items-center justify-between border-b border-slate-800 pb-3 print:hidden">
          <div className="flex items-center gap-2 text-emerald-400">
            <FileText className="w-5 h-5" />
            <span className="text-xs font-bold uppercase tracking-wider text-white">
              Official Transit Tax Invoice
            </span>
          </div>

          <div className="flex items-center gap-2">
            <button
              onClick={handlePrint}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl bg-slate-800 hover:bg-slate-700 text-xs font-semibold text-slate-200 transition cursor-pointer"
            >
              <Printer className="w-3.5 h-3.5 text-emerald-400" />
              <span>Print / Save PDF</span>
            </button>
            <button
              onClick={onClose}
              className="p-1 rounded-xl text-slate-400 hover:text-white hover:bg-slate-800 transition"
            >
              <X className="w-5 h-5" />
            </button>
          </div>
        </div>

        {/* Printable Receipt Paper Container */}
        <div
          ref={receiptRef}
          className="p-6 rounded-2xl bg-slate-950 border border-slate-800 space-y-5 text-xs text-slate-300 print:bg-white print:text-black print:border-none print:p-0"
        >
          {/* Header */}
          <div className="text-center pb-4 border-b border-slate-800 print:border-gray-300">
            <div className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full bg-emerald-500/10 text-emerald-400 text-[10px] font-bold border border-emerald-500/20 mb-2 print:border-gray-400 print:text-black">
              <ShieldCheck className="w-3 h-3 text-emerald-400" />
              <span>National Transport Commission • Sri Lanka</span>
            </div>
            <h2 className="text-base font-extrabold text-white print:text-black tracking-tight">
              SMARTBUS SL DIGITAL METRO TRANSIT
            </h2>
            <p className="text-[11px] text-slate-400 print:text-gray-600 mt-0.5">
              Official Electronic Fare Receipt & Commuter Expense Tax Invoice
            </p>
            <span className="text-[10px] text-slate-500 font-mono mt-1 block">
              Permit: {receipt.ntcPermitCode || 'NTC-SL-2026-METRO-001'}
            </span>
          </div>

          {/* Receipt Meta & Ticket ID */}
          <div className="grid grid-cols-2 gap-3 text-[11px]">
            <div>
              <span className="text-slate-500 print:text-gray-500 block">Receipt No:</span>
              <strong className="text-white print:text-black font-mono">{receipt.receiptNumber}</strong>
            </div>
            <div className="text-right">
              <span className="text-slate-500 print:text-gray-500 block">Issue Date:</span>
              <span className="font-semibold text-slate-300 print:text-gray-800">
                {new Date(receipt.issuedAtUtc).toLocaleDateString()}
              </span>
            </div>
            <div>
              <span className="text-slate-500 print:text-gray-500 block">Passenger:</span>
              <strong className="text-white print:text-black">{receipt.passengerName}</strong>
              {receipt.passengerNic && (
                <span className="text-[10px] text-slate-400 print:text-gray-600 block font-mono">
                  NIC: {receipt.passengerNic}
                </span>
              )}
            </div>
            <div className="text-right">
              <span className="text-slate-500 print:text-gray-500 block">Ticket No:</span>
              <span className="font-mono text-emerald-400 print:text-black font-bold">
                {receipt.ticketNumber}
              </span>
            </div>
          </div>

          {/* Journey Details Box */}
          <div className="p-3.5 rounded-xl bg-slate-900/90 print:bg-gray-100 border border-slate-800 print:border-gray-200 space-y-2">
            <div className="flex items-center justify-between font-bold text-white print:text-black text-xs">
              <div className="flex items-center gap-1.5">
                <Bus className="w-3.5 h-3.5 text-emerald-400 print:text-black" />
                <span>Route {receipt.routeNumber} ({receipt.routeName})</span>
              </div>
            </div>

            <div className="text-[11px] grid grid-cols-2 gap-2 pt-1 border-t border-slate-800 print:border-gray-200">
              <div>
                <span className="text-slate-500 print:text-gray-500 block">Origin:</span>
                <span className="font-semibold text-slate-200 print:text-black">{receipt.originStation}</span>
              </div>
              <div className="text-right">
                <span className="text-slate-500 print:text-gray-500 block">Destination:</span>
                <span className="font-semibold text-slate-200 print:text-black">{receipt.destinationStation}</span>
              </div>
            </div>

            {(receipt.validatedOnBusRegistration || receipt.boardingTimestampUtc) && (
              <div className="text-[10px] text-slate-400 print:text-gray-600 pt-1.5 border-t border-slate-800 print:border-gray-200 flex justify-between">
                <span>
                  Bus: <strong className="font-mono text-slate-300 print:text-black">{receipt.validatedOnBusRegistration || 'Standard Shift'}</strong>
                  {receipt.driverName && ` (Driver: ${receipt.driverName})`}
                </span>
                {receipt.boardingTimestampUtc && (
                  <span>
                    Boarded: {new Date(receipt.boardingTimestampUtc).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
                  </span>
                )}
              </div>
            )}
          </div>

          {/* Fare Summary Breakdown */}
          <div className="space-y-1.5 pt-1 border-t border-slate-800 print:border-gray-300 text-xs">
            <div className="flex justify-between text-slate-400 print:text-gray-600">
              <span>Standard Transit Fare</span>
              <span>LKR {Number(receipt.baseFareLkr).toFixed(2)}</span>
            </div>
            <div className="flex justify-between text-slate-400 print:text-gray-600">
              <span>Value Added Tax (VAT 0% - Public Transit Exempt)</span>
              <span>LKR 0.00</span>
            </div>
            <div className="flex justify-between items-baseline pt-2 border-t border-slate-800 print:border-gray-400 font-bold text-white print:text-black text-sm">
              <span>Total Paid</span>
              <span className="text-emerald-400 print:text-black text-base">
                LKR {Number(receipt.totalPaidLkr).toFixed(2)}
              </span>
            </div>
            <div className="text-[10px] text-slate-500 print:text-gray-500 text-right pt-0.5">
              Payment Source: {receipt.paymentSource || 'SmartBus Transit Wallet'}
            </div>
          </div>

          {/* Security Seal & Official Verification Stamp */}
          <div className="p-3 rounded-xl bg-slate-900/60 print:bg-transparent border border-slate-800 print:border-gray-300 flex items-center justify-between text-[10px]">
            <div className="flex items-center gap-2">
              <CheckCircle2 className="w-4 h-4 text-emerald-400 print:text-black shrink-0" />
              <div>
                <span className="font-bold text-white print:text-black block">CRYPTO AUTHENTICATED</span>
                <span className="font-mono text-slate-500 print:text-gray-600">{receipt.securityValidationSeal}</span>
              </div>
            </div>

            <div className="text-right text-[9px] text-slate-500 print:text-gray-600">
              Approved by Ministry of Transport<br />Democratic Socialist Republic of Sri Lanka
            </div>
          </div>
        </div>

        {/* Modal Bottom Close */}
        <div className="pt-2 flex justify-end print:hidden">
          <button
            onClick={onClose}
            className="px-5 py-2.5 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 hover:text-white font-semibold text-xs transition cursor-pointer"
          >
            Close Receipt
          </button>
        </div>
      </div>
    </div>
  );
}

