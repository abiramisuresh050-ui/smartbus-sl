import React, { useState } from 'react';
import { Search } from 'lucide-react';
import SectionHeading from '../../components/public/SectionHeading';
import FaqList from '../../components/public/FaqList';
import { FAQS } from '../../data/faqs';

const CATEGORIES = ['All', ...new Set(FAQS.map((f) => f.category))];

export default function FaqPage() {
  const [category, setCategory] = useState('All');
  const [query, setQuery] = useState('');
  const text = query.trim().toLowerCase();
  const items = FAQS.filter(
    (f) =>
      (category === 'All' || f.category === category) &&
      `${f.question} ${f.answer}`.toLowerCase().includes(text)
  );

  return (
    <div className="max-w-3xl mx-auto px-4 sm:px-6 py-10 sm:py-14">
      <SectionHeading as="h1" eyebrow="Help centre" title="Frequently asked questions" />

      <label className="mt-8 flex items-center gap-3 rounded-2xl bg-navy-900 border border-navy-800 px-4 focus-within:border-emerald-500">
        <Search className="w-4 h-4 text-emerald-400" />
        <input
          type="search"
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          placeholder="Search questions"
          aria-label="Search questions"
          className="w-full min-w-0 bg-transparent py-3 text-sm focus:outline-none"
        />
      </label>

      <div className="mt-4 flex flex-wrap gap-2">
        {CATEGORIES.map((name) => (
          <button
            key={name}
            type="button"
            onClick={() => setCategory(name)}
            className={`px-3.5 py-1.5 rounded-full text-xs font-semibold border cursor-pointer ${
              name === category ? 'bg-emerald-400 text-navy-950 border-emerald-400' : 'border-navy-700 text-slate-300'
            }`}
          >
            {name}
          </button>
        ))}
      </div>

      <div className="mt-6">
        {items.length > 0 ? <FaqList items={items} /> : <p className="text-sm text-slate-400">No questions match.</p>}
      </div>
    </div>
  );
}
