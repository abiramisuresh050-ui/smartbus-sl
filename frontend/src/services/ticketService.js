import api from './api';

const ticketService = {
  // ---------------------------------------------------------------------------
  // PASSENGER WALLET & TICKETING
  // ---------------------------------------------------------------------------

  /**
   * Get commuter wallet balance, ride statistics, and recent transactions
   */
  getWalletSummary: async () => {
    const res = await api.get('/passenger/wallet');
    return res.data;
  },

  /**
   * Top up transit wallet balance
   */
  topUpWallet: async ({ amount, paymentMethod = 'CreditCard', paymentReference = null }) => {
    const res = await api.post('/passenger/wallet/topup', {
      amount: parseFloat(amount),
      paymentMethod,
      paymentReference,
    });
    return res.data;
  },

  /**
   * Purchase a digital transit ticket
   */
  purchaseTicket: async ({
    routeId,
    originStopId = null,
    destinationStopId = null,
    ticketType = 'SingleRide',
    paymentSource = 'Wallet',
  }) => {
    const res = await api.post('/passenger/tickets/purchase', {
      routeId,
      originStopId,
      destinationStopId,
      ticketType,
      paymentSource,
    });
    return res.data;
  },

  /**
   * Retrieve passenger tickets (active, validated, expired)
   */
  getPassengerTickets: async (status = null) => {
    const params = new URLSearchParams();
    if (status) params.append('status', status);
    const res = await api.get(`/passenger/tickets?${params.toString()}`);
    return res.data;
  },

  /**
   * Get single ticket receipt by ID
   */
  getTicketDetails: async (id) => {
    const res = await api.get(`/passenger/tickets/${id}`);
    return res.data;
  },

  /**
   * Cancel an unused ticket and refund to wallet
   */
  cancelTicket: async (id) => {
    const res = await api.post(`/passenger/tickets/${id}/cancel`);
    return res.data;
  },

  /**
   * Get commuter's full ride history and aggregate distance/spend statistics
   */
  getTripHistory: async () => {
    const res = await api.get('/passenger/tickets/history');
    return res.data;
  },

  /**
   * Get official verifiable tax receipt for a specific completed ride
   */
  getTaxReceipt: async (ticketId) => {
    const res = await api.get(`/passenger/tickets/${ticketId}/receipt`);
    return res.data;
  },

  // ---------------------------------------------------------------------------
  // DRIVER / CONDUCTOR CONTACTLESS VALIDATOR
  // ---------------------------------------------------------------------------

  /**
   * Validate a scanned QR code or commuter pass
   */
  validateQrScan: async ({ qrPayload, busId = null, stopId = null }) => {
    const res = await api.post('/driver/validator/scan', {
      qrPayload,
      busId,
      stopId,
    });
    return res.data;
  },

  /**
   * Retrieve driver shift validator history & revenue summary
   */
  getValidatorShiftHistory: async () => {
    const res = await api.get('/driver/validator/history');
    return res.data;
  },
};

export default ticketService;

