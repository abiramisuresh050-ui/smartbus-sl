import React from 'react';
import ReviewBubble from './ReviewBubble';
import { SAMPLE_LABEL, SAMPLE_REVIEWS } from '../../data/sampleReviews';

/** Invented example feedback, always labelled so it cannot be mistaken for a real passenger. */
export default function SampleReviews({ limit, className = '' }) {
  const items = SAMPLE_REVIEWS.slice(0, limit);
  return (
    <div className={className}>
      <p className="text-xs text-slate-400">
        Examples written for this demonstration. They are not from real passengers and are not counted in the rating.
      </p>
      <div className="mt-5 grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
        {items.map((review) => (
          <ReviewBubble key={review.name} {...review} badge={SAMPLE_LABEL} />
        ))}
      </div>
    </div>
  );
}
