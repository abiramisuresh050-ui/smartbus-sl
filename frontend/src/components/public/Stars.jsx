import React from 'react';
import { Star } from 'lucide-react';

export default function Stars({ rating, size = 'w-4 h-4' }) {
  return (
    <span className="inline-flex gap-0.5" role="img" aria-label={`${rating} out of 5 stars`}>
      {[1, 2, 3, 4, 5].map((n) => (
        <Star key={n} className={`${size} ${n <= Math.round(rating) ? 'text-emerald-400 fill-emerald-400' : 'text-navy-700'}`} />
      ))}
    </span>
  );
}
