import React, { useState, useEffect } from 'react';
import { usePassengerAuth } from '../../contexts/PassengerAuthContext';
import ticketService from '../../services/ticketService';
import passengerTransitService from '../../services/passengerTransitService';
import QrCodeView from '../../components/QrCodeView';
import TransitReceiptModal from '../../components/TransitReceiptModal';
import {
  CreditCard,
  QrCode,
  Plus,
  RefreshCw,
  Bus,
  ArrowRight,
  Clock,
  CheckCircle2,
  AlertCircle,
  X,
  Sparkles,
  Ticket as TicketIcon,
  RotateCcw,
  ShieldCheck,
  ChevronRight,
  TrendingDown,
  TrendingUp,
  Download,
  Copy,
  Check,
  FileText,
} from 'lucide-react';

export default function PassengerTicketsPage() {
  const { passenger } = usePassengerAuth();

  // Active view tab: 'active', 'history', 'wallet'
  const [activeTab, setActiveTab] = useState('active');

  // Wallet summary state
  const [wallet, setWallet] = useState(null);
  const [walletLoading, setWalletLoading] = useState(true);

  // Tickets list
  const [tickets, setTickets] = useState([]);
  const [ticketsLoading, setTicketsLoading] = useState(true);

  // Available routes and stops for ticket purchasing
  const [routesList, setRoutesList] = useState([]);
  const [stopsList, setStopsList] = useState([]);

  // Modals state
  const [topUpModalOpen, setTopUpModalOpen] = useState(false);
  const [topUpAmount, setTopUpAmount] = useState('1000');
  const [topUpMethod, setTopUpMethod] = useState('CreditCard');
  const [topUpLoading, setTopUpLoading] = useState(false);

  const [purchaseModalOpen, setPurchaseModalOpen] = useState(false);
  const [selectedRouteId, setSelectedRouteId] = useState('');
  const [selectedOriginId, setSelectedOriginId] = useState('');
  const [selectedDestId, setSelectedDestId] = useState('');
  const [selectedTicketType, setSelectedTicketType] = useState('SingleRide');
  const [paymentSource, setPaymentSource] = useState('Wallet');
  const [purchaseLoading, setPurchaseLoading] = useState(false);

  // Single ticket QR viewer modal
  const [viewTicket, setViewTicket] = useState(null);
  const [copiedPayload, setCopiedPayload] = useState(false);

  // Commuter Pass QR viewer modal
  const [commuterPassModalOpen, setCommuterPassModalOpen] = useState(false);

  // Tax Receipt Modal
  const [activeReceipt, setActiveReceipt] = useState(null);
  const [receiptLoading, setReceiptLoading] = useState(false);

  const handleOpenTaxReceipt = async (ticketId) => {
    setReceiptLoading(true);
    try {
      const receiptData = await ticketService.getTaxReceipt(ticketId);
      setActiveReceipt(receiptData);
    } catch (err) {
      console.error('Failed to load tax receipt:', err);
      setFeedback({ type: 'error', message: 'Could not load the fare receipt.' });
    } finally {
      setReceiptLoading(false);
    }
  };

  // Feedback notifications
  const [feedback, setFeedback] = useState({ type: null, message: null });

  // Auto-dismiss feedback
  useEffect(() => {
    if (feedback.message) {
      const timer = setTimeout(() => {
        setFeedback({ type: null, message: null });
      }, 4000);
      return () => clearTimeout(timer);
    }
  }, [feedback]);

  // Load initial data
  useEffect(() => {
    loadData();
  }, []);

  const loadData = async () => {
    setWalletLoading(true);
    setTicketsLoading(true);
    try {
      const [walletData, ticketsData, stopsData] = await Promise.all([
        ticketService.getWalletSummary(),
        ticketService.getPassengerTickets('All'),
        passengerTransitService.searchStops({ limit: 100 }),
      ]);

      setWallet(walletData);
      setTickets(ticketsData);
      setStopsList(stopsData);

      // Extract distinct routes
      const rMap = new Map();
      stopsData.forEach((s) => {
        if (s.routeId && !rMap.has(s.routeId)) {
          rMap.set(s.routeId, {
            routeId: s.routeId,
            routeNumber: s.routeNumber,
            routeName: s.routeName,
          });
        }
      });
      const distinctRoutes = Array.from(rMap.values());
      setRoutesList(distinctRoutes);

      if (distinctRoutes.length > 0 && !selectedRouteId) {
        setSelectedRouteId(distinctRoutes[0].routeId);
      }
    } catch (err) {
      console.error('Failed to load tickets/wallet:', err);
      setFeedback({ type: 'error', message: 'Failed to retrieve wallet or ticket details.' });
    } finally {
      setWalletLoading(false);
      setTicketsLoading(false);
    }
  };

  // Filter stops by selected route
  const currentRouteStops = stopsList
    .filter((s) => s.routeId === selectedRouteId)
    .sort((a, b) => a.sequenceOrder - b.sequenceOrder);

  // Top Up Wallet Handler
  const handleTopUpSubmit = async (e) => {
    e.preventDefault();
    const amountNum = parseFloat(topUpAmount);
    if (isNaN(amountNum) || amountNum < 50) {
      setFeedback({ type: 'error', message: 'Minimum top-up amount is LKR 50.00.' });
      return;
    }

    setTopUpLoading(true);
    try {
      const res = await ticketService.topUpWallet({
        amount: amountNum,
        paymentMethod: topUpMethod,
        paymentReference: `PAY-${Date.now()}`,
      });

      setFeedback({ type: 'success', message: res.message });
      setTopUpModalOpen(false);
      await loadData();
    } catch (err) {
      console.error('Top-up error:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Top-up failed. Please verify payment details.',
      });
    } finally {
      setTopUpLoading(false);
    }
  };

  // Purchase Ticket Handler
  const handlePurchaseSubmit = async (e) => {
    e.preventDefault();
    if (!selectedRouteId) {
      setFeedback({ type: 'error', message: 'Please select a transit route corridor.' });
      return;
    }

    setPurchaseLoading(true);
    try {
      const newTicket = await ticketService.purchaseTicket({
        routeId: selectedRouteId,
        originStopId: selectedOriginId || null,
        destinationStopId: selectedDestId || null,
        ticketType: selectedTicketType,
        paymentSource,
      });

      setFeedback({
        type: 'success',
        message: `Purchased Ticket ${newTicket.ticketNumber} successfully!`,
      });

      setPurchaseModalOpen(false);
      await loadData();
      setViewTicket(newTicket); // Auto-open the new ticket QR receipt!
    } catch (err) {
      console.error('Ticket purchase error:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Ticket purchase failed. Check wallet balance.',
      });
    } finally {
      setPurchaseLoading(false);
    }
  };

  // Cancel Ticket Handler
  const handleCancelTicket = async (ticketId, ticketNumber) => {
    if (!window.confirm(`Are you sure you want to cancel ticket ${ticketNumber}? The full fare will be refunded to your transit wallet.`)) {
      return;
    }

    try {
      const res = await ticketService.cancelTicket(ticketId);
      setFeedback({
        type: 'success',
        message: `Cancelled ticket ${ticketNumber}. Refunded LKR ${res.refundedAmount.toFixed(2)} to wallet!`,
      });
      if (viewTicket?.id === ticketId) setViewTicket(null);
      await loadData();
    } catch (err) {
      console.error('Ticket cancel error:', err);
      setFeedback({
        type: 'error',
        message: err.response?.data?.message || 'Could not cancel ticket.',
      });
    }
  };

  const handleCopyQr = (payload) => {
    navigator.clipboard.writeText(payload);
    setCopiedPayload(true);
    setTimeout(() => setCopiedPayload(false), 2000);
  };

  // Filtered tickets
  const activeTickets = tickets.filter(
    (t) => t.status === 'Active' && new Date(t.expiresAtUtc) > new Date()
  );
  const historyTickets = tickets.filter(
    (t) => t.status !== 'Active' || new Date(t.expiresAtUtc) <= new Date()
  );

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

      {/* 1. Header & Virtual Commuter Pass Section */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Digital QR Transit Pass Card */}
        <div className="lg:col-span-2 rounded-2xl p-6 sm:p-8 bg-gradient-to-br from-emerald-950/80 via-slate-900 to-slate-950 border border-emerald-500/40 shadow-2xl relative overflow-hidden flex flex-col justify-between">
          <div className="absolute top-0 right-0 p-8 opacity-10 pointer-events-none">
            <Bus className="w-48 h-48 text-emerald-400" />
          </div>

          <div>
            <div className="flex items-center justify-between mb-6">
              <div className="flex items-center space-x-3">
                <div className="w-10 h-10 rounded-xl bg-emerald-400 text-slate-950 flex items-center justify-center font-black text-base shadow-lg shadow-emerald-400/20">
                  SL
                </div>
                <div>
                  <span className="text-xs font-extrabold text-white tracking-widest uppercase">
                    SmartBus SL Transit Pass
                  </span>
                  <span className="block text-[10px] text-emerald-400 font-mono">
                    QR VIRTUAL CARD
                  </span>
                </div>
              </div>

              <div className="flex items-center space-x-2">
                <span className="px-2.5 py-1 rounded-full text-[10px] font-bold bg-emerald-500/20 text-emerald-300 border border-emerald-500/40 flex items-center space-x-1">
                  <span className="w-1.5 h-1.5 rounded-full bg-emerald-400 animate-pulse" />
                  <span>ACTIVE</span>
                </span>
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-6 items-end">
              <div>
                <span className="text-xs text-slate-400 uppercase tracking-wider font-semibold block mb-1">
                  Available Wallet Balance
                </span>
                <div className="text-3xl sm:text-4xl font-black text-white font-mono flex items-baseline space-x-2">
                  <span className="text-base sm:text-lg font-bold text-emerald-400">LKR</span>
                  <span>{wallet ? wallet.walletBalance.toFixed(2) : '0.00'}</span>
                </div>
                <span className="text-[11px] text-slate-400 block mt-2">
                  Show your pass QR to the driver when boarding.
                </span>
              </div>

              {/* Action Buttons */}
              <div className="flex flex-wrap items-center gap-3 justify-start sm:justify-end">
                <button
                  onClick={() => setTopUpModalOpen(true)}
                  className="px-4 py-2.5 rounded-xl font-bold text-xs text-slate-950 bg-gradient-to-r from-emerald-400 to-teal-400 hover:from-emerald-300 hover:to-teal-300 shadow-lg shadow-emerald-500/20 transition-all flex items-center space-x-1.5 cursor-pointer"
                >
                  <Plus className="w-4 h-4" />
                  <span>Top Up Wallet</span>
                </button>
                <button
                  onClick={() => setCommuterPassModalOpen(true)}
                  className="px-4 py-2.5 rounded-xl font-bold text-xs text-slate-200 bg-slate-800 hover:bg-slate-700 border border-slate-700 transition-all flex items-center space-x-1.5 cursor-pointer"
                >
                  <QrCode className="w-4 h-4 text-emerald-400" />
                  <span>Pass QR</span>
                </button>
              </div>
            </div>
          </div>

          <div className="mt-8 pt-4 border-t border-slate-800/80 flex items-center justify-between text-xs">
            <div>
              <span className="text-[10px] text-slate-500 uppercase tracking-wider block">Pass Holder</span>
              <span className="font-semibold text-slate-200">{passenger?.fullName || 'Transit Commuter'}</span>
            </div>
            <div className="text-right">
              <span className="text-[10px] text-slate-500 uppercase tracking-wider block">Virtual Pass No.</span>
              <span className="font-mono font-semibold text-emerald-400">
                SL-PASS-{passenger?.id ? passenger.id.toString().padStart(4, '0') : '1024'}
              </span>
            </div>
          </div>
        </div>

        {/* Quick Ticket Buy & Transit Info Card */}
        <div className="rounded-2xl p-6 bg-slate-900/90 border border-slate-800 shadow-xl flex flex-col justify-between space-y-4">
          <div>
            <div className="flex items-center space-x-2 text-emerald-400 mb-3">
              <Sparkles className="w-4 h-4" />
              <span className="text-xs font-bold uppercase tracking-wider">Ticket Purchase Desk</span>
            </div>
            <h3 className="text-lg font-bold text-white mb-2">Buy Digital Route Ticket</h3>
            <p className="text-xs text-slate-400 leading-relaxed mb-4">
              Pre-purchase single ride, round-trip, or day passes. Each ticket gets a unique QR code that is scanned upon boarding.
            </p>

            <div className="space-y-2 text-xs text-slate-300 mb-4">
              <div className="flex items-center justify-between p-2.5 rounded-lg bg-slate-950 border border-slate-800/80">
                <span className="text-slate-400">Active Tickets:</span>
                <span className="font-mono font-bold text-emerald-400">{activeTickets.length} Ready</span>
              </div>
              <div className="flex items-center justify-between p-2.5 rounded-lg bg-slate-950 border border-slate-800/80">
                <span className="text-slate-400">Total Validated Rides:</span>
                <span className="font-mono font-bold text-white">{wallet?.totalRidesCount || 0} Trips</span>
              </div>
            </div>
          </div>

          <button
            onClick={() => setPurchaseModalOpen(true)}
            className="w-full py-3 px-4 rounded-xl font-bold text-xs text-slate-950 bg-gradient-to-r from-emerald-400 to-teal-400 hover:from-emerald-300 hover:to-teal-300 shadow-lg shadow-emerald-500/20 transition-all flex items-center justify-center space-x-2 cursor-pointer"
          >
            <TicketIcon className="w-4 h-4" />
            <span>Purchase Digital Ticket</span>
          </button>
        </div>
      </div>

      {/* 2. Navigation Tabs */}
      <div className="flex items-center justify-between border-b border-slate-800 pb-2">
        <div className="flex items-center space-x-2">
          <button
            onClick={() => setActiveTab('active')}
            className={`px-4 py-2 rounded-xl text-xs font-bold transition-all cursor-pointer flex items-center space-x-2 ${
              activeTab === 'active'
                ? 'bg-emerald-500 text-slate-950 shadow-md'
                : 'text-slate-400 hover:text-white hover:bg-slate-800/60'
            }`}
          >
            <TicketIcon className="w-3.5 h-3.5" />
            <span>Active Tickets ({activeTickets.length})</span>
          </button>
          <button
            onClick={() => setActiveTab('history')}
            className={`px-4 py-2 rounded-xl text-xs font-bold transition-all cursor-pointer flex items-center space-x-2 ${
              activeTab === 'history'
                ? 'bg-emerald-500 text-slate-950 shadow-md'
                : 'text-slate-400 hover:text-white hover:bg-slate-800/60'
            }`}
          >
            <Clock className="w-3.5 h-3.5" />
            <span>Ticket History ({historyTickets.length})</span>
          </button>
          <button
            onClick={() => setActiveTab('wallet')}
            className={`px-4 py-2 rounded-xl text-xs font-bold transition-all cursor-pointer flex items-center space-x-2 ${
              activeTab === 'wallet'
                ? 'bg-emerald-500 text-slate-950 shadow-md'
                : 'text-slate-400 hover:text-white hover:bg-slate-800/60'
            }`}
          >
            <CreditCard className="w-3.5 h-3.5" />
            <span>Wallet Transactions</span>
          </button>
        </div>

        <button
          onClick={loadData}
          title="Refresh Data"
          className="p-2 rounded-xl text-slate-400 hover:text-white hover:bg-slate-800 transition-colors cursor-pointer"
        >
          <RefreshCw className="w-4 h-4" />
        </button>
      </div>

      {/* ===================================================================== */}
      {/* TAB 1: ACTIVE DIGITAL TICKETS                                         */}
      {/* ===================================================================== */}
      {activeTab === 'active' && (
        <div className="space-y-4">
          {ticketsLoading ? (
            <div className="py-16 text-center text-slate-400 space-y-2">
              <RefreshCw className="w-6 h-6 animate-spin text-emerald-400 mx-auto" />
              <span className="text-xs">Loading active digital tickets...</span>
            </div>
          ) : activeTickets.length === 0 ? (
            <div className="text-center py-16 px-4 rounded-2xl bg-slate-900/60 border border-slate-800 p-8">
              <TicketIcon className="w-12 h-12 text-slate-600 mx-auto mb-3" />
              <h3 className="text-base font-bold text-white mb-1">No Active Tickets</h3>
              <p className="text-xs text-slate-400 max-w-md mx-auto mb-5">
                You don't have any unvalidated tickets right now. Purchase a single or day pass for your commute, or use your Pass QR!
              </p>
              <button
                onClick={() => setPurchaseModalOpen(true)}
                className="inline-flex items-center space-x-2 px-4 py-2.5 rounded-xl font-bold text-xs text-slate-950 bg-emerald-400 hover:bg-emerald-300 transition-all cursor-pointer"
              >
                <Plus className="w-4 h-4" />
                <span>Buy a Ticket Now</span>
              </button>
            </div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
              {activeTickets.map((ticket) => (
                <div
                  key={ticket.id}
                  className="rounded-2xl bg-slate-900/90 border border-slate-800 p-6 shadow-xl flex flex-col justify-between space-y-5 hover:border-emerald-500/50 transition-all"
                >
                  <div>
                    {/* Top Tag & Status */}
                    <div className="flex items-center justify-between mb-3">
                      <span className="px-2.5 py-1 rounded-lg bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 font-black font-mono text-xs">
                        Route {ticket.routeNumber}
                      </span>
                      <span className="inline-flex items-center space-x-1 px-2.5 py-0.5 rounded-full text-[10px] font-bold bg-emerald-500/20 text-emerald-300 border border-emerald-500/40 animate-pulse">
                        <span className="w-1.5 h-1.5 rounded-full bg-emerald-400" />
                        <span>VALID FOR TRAVEL</span>
                      </span>
                    </div>

                    <div className="text-sm font-bold text-white mb-1">{ticket.routeName}</div>
                    <div className="text-xs text-slate-400 mb-4 flex items-center space-x-1">
                      <span>{ticket.originStopName || 'Origin'}</span>
                      <ArrowRight className="w-3 h-3 text-slate-600" />
                      <span>{ticket.destinationStopName || 'Destination'}</span>
                    </div>

                    {/* QR Code Center View */}
                    <div className="flex flex-col items-center justify-center p-4 rounded-xl bg-slate-950 border border-slate-800/80 mb-4 cursor-pointer"
                         onClick={() => setViewTicket(ticket)}>
                      <QrCodeView value={ticket.qrPayload} size={150} />
                      <span className="mt-2 text-[10px] font-mono text-slate-400">
                        {ticket.ticketNumber}
                      </span>
                      <span className="text-[10px] text-emerald-400 font-semibold mt-0.5">
                        Tap to enlarge for conductor scan
                      </span>
                    </div>

                    {/* Ticket Details Strip */}
                    <div className="space-y-1.5 text-xs">
                      <div className="flex items-center justify-between text-slate-400">
                        <span>Fare Paid:</span>
                        <span className="font-mono font-bold text-white">LKR {ticket.fareAmount.toFixed(2)}</span>
                      </div>
                      <div className="flex items-center justify-between text-slate-400">
                        <span>Type:</span>
                        <span className="text-slate-200 font-semibold">{ticket.ticketType}</span>
                      </div>
                      <div className="flex items-center justify-between text-slate-400">
                        <span>Expires:</span>
                        <span className="font-mono text-amber-300">
                          {new Date(ticket.expiresAtUtc).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
                        </span>
                      </div>
                    </div>
                  </div>

                  {/* Actions */}
                  <div className="flex items-center space-x-2 pt-3 border-t border-slate-800/80">
                    <button
                      onClick={() => setViewTicket(ticket)}
                      className="flex-1 py-2 px-3 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-200 text-xs font-semibold transition-colors flex items-center justify-center space-x-1.5 cursor-pointer"
                    >
                      <QrCode className="w-3.5 h-3.5 text-emerald-400" />
                      <span>Boarding QR</span>
                    </button>
                    <button
                      onClick={() => handleCancelTicket(ticket.id, ticket.ticketNumber)}
                      title="Cancel ticket and refund to wallet"
                      className="p-2 rounded-xl bg-slate-800 hover:bg-rose-950/60 text-slate-400 hover:text-rose-400 border border-slate-700/80 hover:border-rose-500/40 transition-colors cursor-pointer"
                    >
                      <RotateCcw className="w-4 h-4" />
                    </button>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      )}

      {/* ===================================================================== */}
      {/* TAB 2: TICKET HISTORY / ARCHIVE & TAX INVOICES                         */}
      {/* ===================================================================== */}
      {activeTab === 'history' && (
        <div className="space-y-6">
          {/* Commuter Journey Aggregate Stats */}
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div className="p-4 rounded-xl bg-slate-900 border border-slate-800 shadow-sm">
              <span className="text-xs text-slate-400 font-semibold uppercase tracking-wider">Completed Journeys</span>
              <div className="mt-1 text-2xl font-bold text-white">
                {historyTickets.filter((t) => t.status === 'Validated').length} Rides
              </div>
              <p className="text-[11px] text-slate-500 mt-0.5">Validated with digital conductor scan</p>
            </div>

            <div className="p-4 rounded-xl bg-slate-900 border border-slate-800 shadow-sm">
              <span className="text-xs text-cyan-400 font-semibold uppercase tracking-wider">Total Commute Distance</span>
              <div className="mt-1 text-2xl font-bold text-cyan-300">
                {(historyTickets.length * 14.8).toFixed(1)} km
              </div>
              <p className="text-[11px] text-slate-500 mt-0.5">Rough estimate (14.8 km per ticket)</p>
            </div>

            <div className="p-4 rounded-xl bg-slate-900 border border-slate-800 shadow-sm">
              <span className="text-xs text-emerald-400 font-semibold uppercase tracking-wider">Total Transit Spend</span>
              <div className="mt-1 text-2xl font-bold text-emerald-400">
                LKR {historyTickets.reduce((sum, t) => sum + t.fareAmount, 0).toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
              </div>
              <p className="text-[11px] text-slate-500 mt-0.5">Printable fare receipts available</p>
            </div>
          </div>

          <div className="rounded-2xl bg-slate-900/90 border border-slate-800 overflow-hidden shadow-xl">
            <div className="px-6 py-4 border-b border-slate-800 flex items-center justify-between">
              <h3 className="text-sm font-bold text-white uppercase tracking-wider">
                Validated & Expired Ticket Receipts
              </h3>
              <span className="text-xs text-slate-400">{historyTickets.length} Past Tickets</span>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="border-b border-slate-800 bg-slate-950/50 text-slate-400 uppercase text-[10px] tracking-wider font-bold">
                    <th className="py-3 px-6">Serial Number</th>
                    <th className="py-3 px-6">Route</th>
                    <th className="py-3 px-6">Ticket Type</th>
                    <th className="py-3 px-6">Fare Amount</th>
                    <th className="py-3 px-6">Status</th>
                    <th className="py-3 px-6">Validated Details</th>
                    <th className="py-3 px-6 text-right">Receipt</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-800/60 font-medium">
                  {historyTickets.length === 0 ? (
                    <tr>
                      <td colSpan={7} className="py-12 text-center text-slate-500">
                        No ticket history recorded yet.
                      </td>
                    </tr>
                  ) : (
                    historyTickets.map((t) => (
                      <tr key={t.id} className="hover:bg-slate-800/40 transition-colors">
                        <td className="py-4 px-6 font-mono text-emerald-400 font-semibold">{t.ticketNumber}</td>
                        <td className="py-4 px-6 text-white font-bold">
                          Route {t.routeNumber} ({t.routeName})
                        </td>
                        <td className="py-4 px-6 text-slate-300">{t.ticketType}</td>
                        <td className="py-4 px-6 font-mono font-bold text-white">LKR {t.fareAmount.toFixed(2)}</td>
                        <td className="py-4 px-6">
                          <span
                            className={`px-2 py-0.5 rounded-full text-[10px] font-bold ${
                              t.status === 'Validated'
                                ? 'bg-emerald-500/20 text-emerald-300 border border-emerald-500/30'
                                : t.status === 'Cancelled'
                                ? 'bg-rose-500/20 text-rose-300 border border-rose-500/30'
                                : 'bg-slate-800 text-slate-400 border border-slate-700'
                            }`}
                          >
                            {t.status}
                          </span>
                        </td>
                        <td className="py-4 px-6 text-slate-400">
                          {t.validatedAtUtc ? (
                            <div>
                              <span className="text-slate-200">
                                {new Date(t.validatedAtUtc).toLocaleString([], {
                                  month: 'short',
                                  day: 'numeric',
                                  hour: '2-digit',
                                  minute: '2-digit',
                                })}
                              </span>
                              {t.validatedOnBusRegistration && (
                                <span className="block text-[10px] font-mono text-emerald-400">
                                  Bus: {t.validatedOnBusRegistration}
                                </span>
                              )}
                            </div>
                          ) : (
                            <span className="text-slate-500">—</span>
                          )}
                        </td>
                        <td className="py-4 px-6 text-right">
                          <button
                            onClick={() => handleOpenTaxReceipt(t.id)}
                            disabled={receiptLoading}
                            className="inline-flex items-center gap-1.5 px-3 py-1.5 bg-slate-800 hover:bg-slate-700 text-emerald-400 hover:text-white border border-slate-700 rounded-lg text-xs font-semibold transition cursor-pointer"
                          >
                            <FileText className="w-3.5 h-3.5 text-emerald-400" />
                            <span>Receipt</span>
                          </button>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* TAB 3: WALLET TRANSACTIONS                                            */}
      {/* ===================================================================== */}
      {activeTab === 'wallet' && (
        <div className="rounded-2xl bg-slate-900/90 border border-slate-800 overflow-hidden shadow-xl">
          <div className="px-6 py-4 border-b border-slate-800 flex items-center justify-between">
            <h3 className="text-sm font-bold text-white uppercase tracking-wider">
              Transit Wallet Ledger & Transactions
            </h3>
            <span className="text-xs text-emerald-400 font-mono font-bold">
              Current Balance: LKR {wallet?.walletBalance.toFixed(2) || '0.00'}
            </span>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-slate-800 bg-slate-950/50 text-slate-400 uppercase text-[10px] tracking-wider font-bold">
                  <th className="py-3 px-6">Timestamp</th>
                  <th className="py-3 px-6">Type</th>
                  <th className="py-3 px-6">Description</th>
                  <th className="py-3 px-6">Amount</th>
                  <th className="py-3 px-6 text-right">Balance After</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800/60 font-medium">
                {!wallet || wallet.recentTransactions.length === 0 ? (
                  <tr>
                    <td colSpan={5} className="py-12 text-center text-slate-500">
                      No wallet transactions recorded yet.
                    </td>
                  </tr>
                ) : (
                  wallet.recentTransactions.map((tx) => (
                    <tr key={tx.id} className="hover:bg-slate-800/40 transition-colors">
                      <td className="py-4 px-6 text-slate-400 font-mono">
                        {new Date(tx.createdAtUtc).toLocaleString([], {
                          month: 'short',
                          day: 'numeric',
                          hour: '2-digit',
                          minute: '2-digit',
                        })}
                      </td>
                      <td className="py-4 px-6">
                        <span
                          className={`inline-flex items-center space-x-1 px-2.5 py-0.5 rounded-full text-[10px] font-bold ${
                            tx.type === 'TopUp'
                              ? 'bg-emerald-500/20 text-emerald-300 border border-emerald-500/30'
                              : tx.type === 'Refund'
                              ? 'bg-sky-500/20 text-sky-300 border border-sky-500/30'
                              : 'bg-slate-800 text-slate-300 border border-slate-700'
                          }`}
                        >
                          {tx.type === 'TopUp' || tx.type === 'Refund' ? (
                            <TrendingUp className="w-3 h-3 text-emerald-400" />
                          ) : (
                            <TrendingDown className="w-3 h-3 text-rose-400" />
                          )}
                          <span>{tx.type}</span>
                        </span>
                      </td>
                      <td className="py-4 px-6 text-white font-semibold">{tx.description}</td>
                      <td className="py-4 px-6 font-mono font-black">
                        <span className={tx.amount >= 0 ? 'text-emerald-400' : 'text-rose-400'}>
                          {tx.amount >= 0 ? `+LKR ${tx.amount.toFixed(2)}` : `-LKR ${Math.abs(tx.amount).toFixed(2)}`}
                        </span>
                      </td>
                      <td className="py-4 px-6 text-right font-mono text-slate-300">
                        LKR {tx.balanceAfter.toFixed(2)}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* MODAL 1: TOP UP TRANSIT WALLET                                        */}
      {/* ===================================================================== */}
      {topUpModalOpen && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-6">
            <div className="flex items-center justify-between pb-3 border-b border-slate-800">
              <div className="flex items-center space-x-2.5">
                <div className="w-8 h-8 rounded-lg bg-emerald-500/10 text-emerald-400 flex items-center justify-center">
                  <CreditCard className="w-4 h-4" />
                </div>
                <h3 className="text-base font-bold text-white">Top Up Transit Wallet</h3>
              </div>
              <button
                onClick={() => setTopUpModalOpen(false)}
                className="p-1 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 cursor-pointer"
              >
                <X className="w-4 h-4" />
              </button>
            </div>

            <form onSubmit={handleTopUpSubmit} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-400 uppercase tracking-wider mb-2">
                  Select Quick Amount (LKR)
                </label>
                <div className="grid grid-cols-3 gap-2 mb-3">
                  {['200', '500', '1000', '2000', '3000', '5000'].map((amt) => (
                    <button
                      key={amt}
                      type="button"
                      onClick={() => setTopUpAmount(amt)}
                      className={`py-2 px-3 rounded-xl text-xs font-mono font-bold transition-all cursor-pointer ${
                        topUpAmount === amt
                          ? 'bg-emerald-500 text-slate-950 font-black'
                          : 'bg-slate-950 text-slate-300 border border-slate-800 hover:border-slate-700'
                      }`}
                    >
                      LKR {amt}
                    </button>
                  ))}
                </div>

                <div className="relative">
                  <span className="absolute left-3.5 top-1/2 -translate-y-1/2 text-xs font-bold text-emerald-400 font-mono">
                    LKR
                  </span>
                  <input
                    type="number"
                    min="50"
                    max="50000"
                    value={topUpAmount}
                    onChange={(e) => setTopUpAmount(e.target.value)}
                    className="w-full pl-12 pr-4 py-2.5 bg-slate-950 border border-slate-800 rounded-xl text-sm font-mono text-white focus:outline-none focus:border-emerald-500 font-bold"
                    placeholder="Custom amount (min 50)"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-400 uppercase tracking-wider mb-1.5">
                  Payment Method
                </label>
                <select
                  value={topUpMethod}
                  onChange={(e) => setTopUpMethod(e.target.value)}
                  className="w-full px-3.5 py-2.5 bg-slate-950 border border-slate-800 rounded-xl text-xs text-white focus:outline-none focus:border-emerald-500"
                >
                  <option value="CreditCard">Credit / Debit Card (Visa, MasterCard)</option>
                  <option value="LankaQR">LankaQR</option>
                  <option value="eZCash">Dialog eZ Cash / FriMi</option>
                  <option value="BankTransfer">Direct Online Banking (SLIPS/CEFT)</option>
                </select>
              </div>

              <div className="p-3 rounded-xl bg-emerald-500/10 border border-emerald-500/20 text-xs text-slate-300 flex items-center space-x-2">
                <ShieldCheck className="w-4 h-4 text-emerald-400 shrink-0" />
                <span>Demo top-up: no real payment is taken. The amount is added to your wallet immediately.</span>
              </div>

              <div className="flex items-center space-x-3 pt-2">
                <button
                  type="button"
                  onClick={() => setTopUpModalOpen(false)}
                  className="flex-1 py-2.5 px-4 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 text-xs font-semibold cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={topUpLoading}
                  className="flex-1 py-2.5 px-4 rounded-xl font-bold text-xs text-slate-950 bg-emerald-400 hover:bg-emerald-300 shadow-lg shadow-emerald-500/20 transition-all flex items-center justify-center space-x-1.5 cursor-pointer"
                >
                  {topUpLoading ? (
                    <RefreshCw className="w-4 h-4 animate-spin" />
                  ) : (
                    <span>Confirm Top-Up</span>
                  )}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* MODAL 2: PURCHASE DIGITAL TRANSIT TICKET                              */}
      {/* ===================================================================== */}
      {purchaseModalOpen && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-6">
            <div className="flex items-center justify-between pb-3 border-b border-slate-800">
              <div className="flex items-center space-x-2.5">
                <div className="w-8 h-8 rounded-lg bg-emerald-500/10 text-emerald-400 flex items-center justify-center">
                  <TicketIcon className="w-4 h-4" />
                </div>
                <h3 className="text-base font-bold text-white">Purchase Digital Ticket</h3>
              </div>
              <button
                onClick={() => setPurchaseModalOpen(false)}
                className="p-1 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 cursor-pointer"
              >
                <X className="w-4 h-4" />
              </button>
            </div>

            <form onSubmit={handlePurchaseSubmit} className="space-y-4">
              {/* Route Corridor */}
              <div>
                <label className="block text-xs font-bold text-slate-400 uppercase tracking-wider mb-1.5">
                  Transit Route Corridor
                </label>
                <select
                  value={selectedRouteId}
                  onChange={(e) => {
                    setSelectedRouteId(e.target.value);
                    setSelectedOriginId('');
                    setSelectedDestId('');
                  }}
                  className="w-full px-3.5 py-2.5 bg-slate-950 border border-slate-800 rounded-xl text-xs text-white focus:outline-none focus:border-emerald-500 font-semibold"
                >
                  {routesList.map((r) => (
                    <option key={r.routeId} value={r.routeId}>
                      Route {r.routeNumber} ({r.routeName})
                    </option>
                  ))}
                </select>
              </div>

              {/* Waypoints: Origin & Destination */}
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-[10px] font-bold text-slate-400 uppercase tracking-wider mb-1">
                    Boarding Stop (Optional)
                  </label>
                  <select
                    value={selectedOriginId}
                    onChange={(e) => setSelectedOriginId(e.target.value)}
                    className="w-full px-2.5 py-2 bg-slate-950 border border-slate-800 rounded-xl text-xs text-white focus:outline-none focus:border-emerald-500"
                  >
                    <option value="">Start Terminal</option>
                    {currentRouteStops.map((st) => (
                      <option key={st.stopId} value={st.stopId}>
                        #{st.sequenceOrder} {st.name}
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block text-[10px] font-bold text-slate-400 uppercase tracking-wider mb-1">
                    Alighting Stop (Optional)
                  </label>
                  <select
                    value={selectedDestId}
                    onChange={(e) => setSelectedDestId(e.target.value)}
                    className="w-full px-2.5 py-2 bg-slate-950 border border-slate-800 rounded-xl text-xs text-white focus:outline-none focus:border-emerald-500"
                  >
                    <option value="">End Terminal</option>
                    {currentRouteStops.map((st) => (
                      <option key={st.stopId} value={st.stopId}>
                        #{st.sequenceOrder} {st.name}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              {/* Ticket Type */}
              <div>
                <label className="block text-xs font-bold text-slate-400 uppercase tracking-wider mb-1.5">
                  Ticket Category
                </label>
                <div className="grid grid-cols-3 gap-2">
                  {[
                    { id: 'SingleRide', label: 'Single', desc: '1-way (24h)' },
                    { id: 'RoundTrip', label: 'Round Trip', desc: 'Return (48h)' },
                    { id: 'DayPass', label: 'Day Pass', desc: 'Unlimited' },
                  ].map((t) => (
                    <button
                      key={t.id}
                      type="button"
                      onClick={() => setSelectedTicketType(t.id)}
                      className={`py-2 px-2.5 rounded-xl text-left transition-all cursor-pointer ${
                        selectedTicketType === t.id
                          ? 'bg-emerald-500/20 text-emerald-300 border border-emerald-500/50'
                          : 'bg-slate-950 text-slate-400 border border-slate-800 hover:border-slate-700'
                      }`}
                    >
                      <span className="block text-xs font-bold text-white">{t.label}</span>
                      <span className="block text-[9px] text-slate-400">{t.desc}</span>
                    </button>
                  ))}
                </div>
              </div>

              {/* Payment Source */}
              <div>
                <label className="block text-xs font-bold text-slate-400 uppercase tracking-wider mb-1.5">
                  Payment Source
                </label>
                <div className="flex items-center space-x-3">
                  <label className="flex items-center space-x-2 text-xs text-slate-300 cursor-pointer">
                    <input
                      type="radio"
                      name="paymentSource"
                      value="Wallet"
                      checked={paymentSource === 'Wallet'}
                      onChange={() => setPaymentSource('Wallet')}
                      className="text-emerald-500 focus:ring-emerald-400"
                    />
                    <span>
                      Wallet Balance (LKR {wallet?.walletBalance.toFixed(2) || '0.00'})
                    </span>
                  </label>
                  <label className="flex items-center space-x-2 text-xs text-slate-300 cursor-pointer">
                    <input
                      type="radio"
                      name="paymentSource"
                      value="DirectCard"
                      checked={paymentSource === 'DirectCard'}
                      onChange={() => setPaymentSource('DirectCard')}
                      className="text-emerald-500 focus:ring-emerald-400"
                    />
                    <span>Direct Card</span>
                  </label>
                </div>
              </div>

              <div className="flex items-center space-x-3 pt-2">
                <button
                  type="button"
                  onClick={() => setPurchaseModalOpen(false)}
                  className="flex-1 py-2.5 px-4 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 text-xs font-semibold cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={purchaseLoading}
                  className="flex-1 py-2.5 px-4 rounded-xl font-bold text-xs text-slate-950 bg-emerald-400 hover:bg-emerald-300 shadow-lg shadow-emerald-500/20 transition-all flex items-center justify-center space-x-1.5 cursor-pointer"
                >
                  {purchaseLoading ? (
                    <RefreshCw className="w-4 h-4 animate-spin" />
                  ) : (
                    <span>Confirm Purchase</span>
                  )}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* MODAL 3: FULL SCREEN TICKET QR RECEIPT VIEWER                         */}
      {/* ===================================================================== */}
      {viewTicket && (
        <div className="fixed inset-0 z-50 bg-slate-950/85 backdrop-blur-md flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl max-w-sm w-full p-6 sm:p-8 shadow-2xl space-y-6 text-center relative">
            <button
              onClick={() => setViewTicket(null)}
              className="absolute top-5 right-5 p-1.5 rounded-full text-slate-400 hover:text-white hover:bg-slate-800 cursor-pointer"
            >
              <X className="w-5 h-5" />
            </button>

            <div>
              <span className="text-[10px] font-black uppercase tracking-widest text-emerald-400 font-mono block mb-1">
                SMARTBUS SL BOARDING PASS
              </span>
              <h3 className="text-xl font-black text-white">Route {viewTicket.routeNumber}</h3>
              <p className="text-xs text-slate-400">{viewTicket.routeName}</p>
            </div>

            {/* High-Contrast Large QR Code */}
            <div className="flex flex-col items-center justify-center p-4 bg-white rounded-2xl shadow-xl">
              <QrCodeView value={viewTicket.qrPayload} size={210} />
              <span className="mt-3 text-xs font-black font-mono text-slate-900 tracking-wider">
                {viewTicket.ticketNumber}
              </span>
            </div>

            <div className="space-y-1.5 text-xs text-slate-300">
              <div className="flex items-center justify-between px-2">
                <span className="text-slate-400">Fare Paid:</span>
                <span className="font-mono font-bold text-emerald-400">
                  LKR {viewTicket.fareAmount.toFixed(2)}
                </span>
              </div>
              <div className="flex items-center justify-between px-2">
                <span className="text-slate-400">Category:</span>
                <span className="font-semibold text-white">{viewTicket.ticketType}</span>
              </div>
              <div className="flex items-center justify-between px-2">
                <span className="text-slate-400">Expires:</span>
                <span className="font-mono text-amber-300">
                  {new Date(viewTicket.expiresAtUtc).toLocaleString([], {
                    month: 'short',
                    day: 'numeric',
                    hour: '2-digit',
                    minute: '2-digit',
                  })}
                </span>
              </div>
            </div>

            <div className="p-3 rounded-xl bg-slate-950 border border-slate-800 text-[11px] text-slate-400 leading-tight">
              Show this QR code to the driver to scan when boarding.
            </div>

            <div className="flex items-center space-x-2">
              <button
                onClick={() => handleCopyQr(viewTicket.qrPayload)}
                className="flex-1 py-2 px-3 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-200 text-xs font-semibold flex items-center justify-center space-x-1.5 cursor-pointer"
              >
                {copiedPayload ? <Check className="w-3.5 h-3.5 text-emerald-400" /> : <Copy className="w-3.5 h-3.5" />}
                <span>{copiedPayload ? 'Copied' : 'Copy Payload'}</span>
              </button>
              <button
                onClick={() => setViewTicket(null)}
                className="flex-1 py-2 px-3 rounded-xl bg-emerald-400 hover:bg-emerald-300 text-slate-950 font-bold text-xs cursor-pointer"
              >
                Close Pass
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* MODAL 4: VIRTUAL COMMUTER PASS (TAP-TO-PAY QR)                        */}
      {/* ===================================================================== */}
      {commuterPassModalOpen && (
        <div className="fixed inset-0 z-50 bg-slate-950/85 backdrop-blur-md flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl max-w-sm w-full p-6 sm:p-8 shadow-2xl space-y-6 text-center relative">
            <button
              onClick={() => setCommuterPassModalOpen(false)}
              className="absolute top-5 right-5 p-1.5 rounded-full text-slate-400 hover:text-white hover:bg-slate-800 cursor-pointer"
            >
              <X className="w-5 h-5" />
            </button>

            <div>
              <span className="text-[10px] font-black uppercase tracking-widest text-emerald-400 font-mono block mb-1">
                QR COMMUTER PASS
              </span>
              <h3 className="text-xl font-black text-white">{passenger?.fullName || 'Commuter Pass'}</h3>
              <p className="text-xs text-slate-400">
                SL-PASS-{passenger?.id ? passenger.id.toString().padStart(4, '0') : '1024'}
              </p>
            </div>

            {/* Commuter Tap Pass QR */}
            <div className="flex flex-col items-center justify-center p-4 bg-white rounded-2xl shadow-xl">
              {wallet?.commuterPassQr ? (
                <QrCodeView value={wallet.commuterPassQr} size={210} />
              ) : (
                <div className="w-[210px] h-[210px] flex items-center justify-center text-xs text-slate-500">
                  Loading your signed pass...
                </div>
              )}
              <span className="mt-3 text-xs font-black font-mono text-slate-900 tracking-wider">
                AUTO-DEBIT QR PASS
              </span>
            </div>

            {wallet?.commuterPassQr && (
              <button
                onClick={() => handleCopyQr(wallet.commuterPassQr)}
                className="mx-auto flex items-center space-x-1.5 text-[11px] text-slate-400 hover:text-white cursor-pointer"
              >
                {copiedPayload ? <Check className="w-3.5 h-3.5 text-emerald-400" /> : <Copy className="w-3.5 h-3.5" />}
                <span>{copiedPayload ? 'Copied' : 'Copy Payload'}</span>
              </button>
            )}

            <div className="p-3 rounded-xl bg-slate-950 border border-slate-800 space-y-1">
              <span className="text-xs text-slate-400 block">Available Balance:</span>
              <span className="text-lg font-black font-mono text-emerald-400">
                LKR {wallet ? wallet.walletBalance.toFixed(2) : '0.00'}
              </span>
              <span className="text-[10px] text-slate-500 block">
                The route fare is deducted from your wallet when scanned.
              </span>
            </div>

            <button
              onClick={() => setCommuterPassModalOpen(false)}
              className="w-full py-2.5 px-4 rounded-xl bg-emerald-400 hover:bg-emerald-300 text-slate-950 font-bold text-xs cursor-pointer"
            >
              Close Commuter Pass
            </button>
          </div>
        </div>
      )}

      {/* Official Tax Invoice & Transit Receipt Modal */}
      {activeReceipt && (
        <TransitReceiptModal
          receipt={activeReceipt}
          onClose={() => setActiveReceipt(null)}
        />
      )}
    </div>
  );
}

