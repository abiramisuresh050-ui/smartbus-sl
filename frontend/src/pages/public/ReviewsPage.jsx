import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Star } from 'lucide-react';
import SectionHeading from '../../components/public/SectionHeading';
import Stars from '../../components/public/Stars';
import SampleReviews from '../../components/public/SampleReviews';
import ReviewBubble from '../../components/public/ReviewBubble';
import reviewService from '../../services/reviewService';
import { usePassengerAuth } from '../../contexts/PassengerAuthContext';

function ReviewForm({ onSaved }) {
  const [rating, setRating] = useState(0);
  const [comment, setComment] = useState('');
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState('');

  const handleSubmit = async (event) => {
    event.preventDefault();
    setSaving(true);
    try {
      const result = await reviewService.submit(rating, comment);
      setMessage(result.message);
      setComment('');
      setRating(0);
      onSaved();
    } catch (err) {
      setMessage(
        err.response?.status === 401
          ? 'Your session has ended. Please sign in again.'
          : err.response?.data?.message || 'Could not save your review.'
      );
    } finally {
      setSaving(false);
    }
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      <p className="font-bold">Write a review</p>
      <div className="flex gap-1">
        {[1, 2, 3, 4, 5].map((n) => (
          <button
            key={n}
            type="button"
            onClick={() => setRating(n)}
            aria-label={`${n} stars`}
            aria-pressed={rating === n}
            className="p-1 cursor-pointer"
          >
            <Star className={`w-7 h-7 ${n <= rating ? 'text-emerald-400 fill-emerald-400' : 'text-navy-700'}`} />
          </button>
        ))}
      </div>
      <textarea
        value={comment}
        onChange={(e) => setComment(e.target.value)}
        maxLength={500}
        rows={4}
        required
        placeholder="How was your experience?"
        aria-label="Your review"
        className="w-full rounded-xl bg-navy-950 border border-navy-700 p-3 text-sm focus:outline-none focus:border-emerald-500"
      />
      <p className="text-xs text-slate-500">
        Shown publicly with your first name and last initial. Sending again replaces your earlier review.
      </p>
      <button
        type="submit"
        disabled={saving || rating === 0 || !comment.trim()}
        className="px-5 py-2.5 rounded-xl bg-emerald-400 text-navy-950 text-sm font-bold disabled:opacity-40 cursor-pointer"
      >
        {saving ? 'Sending…' : 'Send review'}
      </button>
      {message && <p role="status" className="text-sm text-emerald-300">{message}</p>}
    </form>
  );
}

export default function ReviewsPage() {
  const { isAuthenticated } = usePassengerAuth();
  const [data, setData] = useState(null);
  const [error, setError] = useState('');

  const load = () =>
    reviewService
      .getReviews()
      .then(setData)
      .catch(() => setError('Could not load reviews. Please try again later.'));

  useEffect(() => {
    load();
  }, []);

  const hasReviews = data?.totalReviews > 0;

  return (
    <div className="max-w-6xl mx-auto px-4 sm:px-6 py-10 sm:py-14">
      <SectionHeading as="h1" eyebrow="Reviews" title="What passengers say" text="From signed-in SmartBus SL passengers." />

      <div className="mt-10 grid lg:grid-cols-3 gap-6 items-start">
        <div className="space-y-6">
          <div className="rounded-3xl border border-navy-800 bg-navy-900 p-8 text-center">
            <p className="text-xs font-bold uppercase tracking-widest text-emerald-400">Average rating</p>
            <p className="mt-3 text-6xl font-black text-white">{hasReviews ? data.averageRating.toFixed(1) : '–'}</p>
            <p className="mt-3 flex justify-center">
              <Stars rating={data?.averageRating || 0} size="w-6 h-6" />
            </p>
            <p className="mt-3 text-xs text-slate-400">
              {data?.totalReviews || 0} {data?.totalReviews === 1 ? 'review' : 'reviews'}
            </p>
          </div>
          {(isAuthenticated || hasReviews) && (
            <div className="rounded-3xl bg-navy-900 border border-navy-800 p-6">
            {isAuthenticated ? (
              <ReviewForm onSaved={load} />
            ) : (
              <p className="text-sm text-slate-300">
                <Link to="/passenger/login" className="text-emerald-400 font-bold">
                  Sign in
                </Link>{' '}
                to write a review.
              </p>
            )}
          </div>
          )}
        </div>

        <div className="lg:col-span-2">
          {error && <p className="text-sm text-slate-300">{error}</p>}
          {data && !hasReviews && (
            <div className="rounded-3xl border border-dashed border-navy-700 bg-navy-900/50 p-8 sm:p-10">
              <p className="text-xl font-black">No passenger reviews yet</p>
              <p className="mt-2 max-w-md text-sm text-slate-400">
                Reviews from signed-in passengers appear here. Ridden one of the pilot routes? Be the first to share how it went.
              </p>
              {!isAuthenticated && (
                <Link to="/passenger/login" className="mt-5 inline-block rounded-xl bg-emerald-400 px-5 py-2.5 text-sm font-bold text-navy-950 hover:bg-emerald-300">
                  Sign in to review
                </Link>
              )}
            </div>
          )}
          {hasReviews && (
            <div className="grid sm:grid-cols-2 gap-5">
              {data.reviews.map((review) => (
                <ReviewBubble
                  key={`${review.name}-${review.createdAtUtc}`}
                  name={review.name}
                  rating={review.rating}
                  comment={review.comment}
                  meta={new Date(review.createdAtUtc).toLocaleDateString()}
                />
              ))}
            </div>
          )}
        </div>
      </div>

      {data && !hasReviews && (
        <div className="mt-16">
          <h2 className="text-xl sm:text-2xl font-black">Example feedback</h2>
          <p className="mt-1 text-sm text-slate-400">What passenger feedback could look like once reviews come in.</p>
          <SampleReviews className="mt-4" />
        </div>
      )}
    </div>
  );
}
