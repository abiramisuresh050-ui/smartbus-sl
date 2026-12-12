import api from './api';

const reviewService = {
  getReviews: async () => (await api.get('/reviews')).data,
  submit: async (rating, comment) => (await api.post('/passenger/reviews', { rating, comment })).data,
};

export default reviewService;
