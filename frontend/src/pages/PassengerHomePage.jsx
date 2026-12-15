import React, { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight,
  ArrowUpDown,
  Bus,
  Clock,
  QrCode,
  Radio,
  Search,
  Undo2,
} from 'lucide-react';
import ServiceAlertBanner from '../components/ServiceAlertBanner';
import SpotlightCard from '../components/public/SpotlightCard';
import SectionHeading from '../components/public/SectionHeading';
import FaqList from '../components/public/FaqList';
import Stars from '../components/public/Stars';
import RouteTicket from '../components/public/RouteTicket';
import SampleReviews from '../components/public/SampleReviews';
import TiltCard from '../components/public/TiltCard';
import PassCard from '../components/public/PassCard';
import ReviewBubble from '../components/public/ReviewBubble';
import { CROWD_LEVELS, crowdInfo } from '../components/public/crowd';
import usePublicRoutes from '../hooks/usePublicRoutes';
import useRouteLive from '../hooks/useRouteLive';
import reviewService from '../services/reviewService';
import { FAQS } from '../data/faqs';
import { HERO_ILLUSTRATION } from '../data/heroImages';

// An illustrative day, not a record of a real passenger
const DAY_STORY = [
  { time: 'Morning', icon: Search, title: 'Before you leave home', text: 'Pick your start and end stops. You see which buses are on a trip and how full each one is, so you can decide when to walk out.' },
  { time: 'At the stop', icon: Clock, title: 'Watch the countdown', text: 'Signed in, your stop shows the next buses with minutes to go, based on the stops left and the current speed.' },
  { time: 'Boarding', icon: QrCode, title: 'Show your QR', text: 'Open your ticket and show the code. The driver scans it and the bus checks it is valid for that route.' },
  { time: 'On the road', icon: Radio, title: 'Follow the trip', text: 'Your bus moves on the map with the stops still to come, so you know when to get ready to step off.' },
  { time: 'Plans change', icon: Undo2, title: 'Unused? Get it back', text: 'A ticket you did not use and that has not expired can be cancelled. The full fare returns to your wallet.' },
];

const TICKET_TYPES = [
  { featured: true, tag: 'Start here', name: 'Single ride', validity: '24 hours', price: 'From LKR 30', note: 'Fare depends on the distance between your stops.' },
  { name: 'Round trip', validity: '48 hours', price: '5% below two singles', note: 'Out and back, priced at 1.9 times the single fare.' },
  { name: 'Day pass', validity: '24 hours', price: 'From LKR 250', note: 'Priced at 2.8 times the single fare, with a minimum.' },
  { name: 'Weekly pass', validity: '7 days', price: 'From LKR 1,200', note: 'Priced at 10 times the single fare, with a minimum.' },
];

const selectClass =
  'w-full min-w-0 rounded-xl bg-navy-950 border border-navy-700 px-3 py-3 text-sm text-white focus:outline-none focus:border-emerald-500';

/** Booking-style From/To card over the published stops; lists the routes serving both. */
function RouteSearch({ routes }) {
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [submitted, setSubmitted] = useState(false);
  const stopNames = useMemo(() => [...new Set(routes.flatMap((r) => r.stops.map((s) => s.name)))].sort(), [routes]);
  const ready = from && to && from !== to;
  const matches = submitted && ready ? routes.filter((r) => [from, to].every((n) => r.stops.some((s) => s.name === n))) : [];

  const update = (setter) => (event) => {
    setter(event.target.value);
    setSubmitted(false);
  };
  const swap = () => {
    setFrom(to);
    setTo(from);
    setSubmitted(false);
  };

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
        setSubmitted(true);
      }}
      className="rounded-3xl bg-navy-900 border border-navy-700 p-4 sm:p-6 shadow-2xl shadow-black/50 text-left"
    >
      <p className="flex items-center gap-2 text-sm font-bold mb-4">
        <Search className="w-4 h-4 text-emerald-400" aria-hidden="true" />
        Which bus goes there?
      </p>
      <div className="grid gap-3 md:grid-cols-[1fr_auto_1fr_auto] items-end">
        <label className="text-xs text-slate-400 min-w-0">
          From
          <select value={from} onChange={update(setFrom)} className={`${selectClass} mt-1`}>
            <option value="">Choose a stop</option>
            {stopNames.map((name) => (
              <option key={name} value={name}>
                {name}
              </option>
            ))}
          </select>
        </label>
        <button
          type="button"
          onClick={swap}
          aria-label="Swap start and end stops"
          className="mx-auto md:mx-0 flex h-11 w-11 items-center justify-center rounded-full border border-navy-700 bg-navy-950 text-emerald-400 hover:border-emerald-400 cursor-pointer"
        >
          <ArrowUpDown className="w-4 h-4 md:rotate-90" />
        </button>
        <label className="text-xs text-slate-400 min-w-0">
          To
          <select value={to} onChange={update(setTo)} className={`${selectClass} mt-1`}>
            <option value="">Choose a stop</option>
            {stopNames.map((name) => (
              <option key={name} value={name}>
                {name}
              </option>
            ))}
          </select>
        </label>
        <button
          type="submit"
          className="inline-flex items-center justify-center gap-2 rounded-xl bg-emerald-400 hover:bg-emerald-300 px-6 py-3 text-sm font-bold text-navy-950 cursor-pointer"
        >
          Find buses
          <ArrowRight className="w-4 h-4" />
        </button>
      </div>

      <div aria-live="polite">
        {submitted && !ready && <p className="mt-3 text-sm text-amber-400">Choose two different stops.</p>}
        {submitted && ready && matches.length === 0 && (
          <p className="mt-3 text-sm text-amber-400">No direct route between these stops.</p>
        )}
        {matches.map((route) => (
          <Link
            key={route.routeId}
            to={`/routes?route=${route.routeId}`}
            className="mt-3 flex items-center justify-between gap-3 rounded-xl border border-emerald-500/40 bg-emerald-500/10 p-3 text-sm"
          >
            <span className="min-w-0">
              <strong className="text-emerald-400">Route {route.routeNumber}</strong> · {route.routeName}
            </span>
            <ArrowRight className="w-4 h-4 shrink-0 text-emerald-400" />
          </Link>
        ))}
      </div>
    </form>
  );
}

function Stat({ value, label }) {
  return (
    <div className="min-w-0">
      <p className="text-2xl sm:text-3xl font-black text-white">{value}</p>
      <p className="text-xs text-slate-300">{label}</p>
    </div>
  );
}

export default function PassengerHomePage() {
  const { routes } = usePublicRoutes();
  const live = useRouteLive(routes);
  const [reviews, setReviews] = useState(null);

  useEffect(() => {
    reviewService.getReviews().then(setReviews).catch(() => setReviews(null));
  }, []);

  const liveBuses = Object.values(live).flatMap((entry) => entry.buses);
  const liveReady = routes.length > 0 && Object.keys(live).length > 0;
  const totalStops = routes.reduce((sum, route) => sum + route.stops.length, 0);
  const crowdCounts = CROWD_LEVELS.map((level) => ({
    ...level,
    count: liveBuses.filter((bus) => crowdInfo(bus.crowdLevel).key === level.key).length,
  }));
  const hasReal = reviews?.totalReviews > 0;

  return (
    <div className="space-y-20 sm:space-y-28">
      {/* Hero */}
      <section>
        <div className="relative isolate overflow-hidden bg-[#091426]">
          <div className="relative z-10 max-w-6xl mx-auto px-4 sm:px-6 pt-16 sm:pt-28 pb-6 sm:pb-56">
            <p className="inline-flex items-center gap-2 px-3.5 py-1.5 rounded-full bg-navy-900 border border-emerald-400/30 text-xs font-semibold text-emerald-300">
              <Bus className="w-3.5 h-3.5" aria-hidden="true" />
              Pilot routes in Colombo, Kandy and Jaffna
            </p>
            <h1 className="mt-5 max-w-2xl text-4xl sm:text-6xl font-black leading-[1.05] tracking-tight">
              Know your bus
              <br />
              <span className="text-emerald-400">before it arrives.</span>
            </h1>
            <p className="mt-5 max-w-md text-base sm:text-lg text-slate-300">
              See where the bus is, how full it is and when it should reach your stop.
            </p>
            <div className="mt-8 flex flex-wrap gap-x-10 gap-y-4">
              <Stat value={routes.length || '–'} label="routes" />
              <Stat value={totalStops || '–'} label="stops" />
              <Stat value={liveReady ? liveBuses.length : '–'} label="buses on a trip now" />
            </div>
          </div>

          {/* Phones: the photo sits under the text. Wider screens: it fills the banner behind a left-to-right dark gradient. */}
          <img
            src={HERO_ILLUSTRATION.src}
            srcSet={`${HERO_ILLUSTRATION.srcSmall} 960w, ${HERO_ILLUSTRATION.src} 1920w`}
            sizes="100vw"
            alt={HERO_ILLUSTRATION.alt}
            fetchpriority="high"
            className="mt-6 aspect-[4/3] w-full object-cover object-[72%_50%] sm:absolute sm:inset-0 sm:mt-0 sm:aspect-auto sm:h-full sm:object-[right_center]"
          />
          <div
            aria-hidden="true"
            className="hidden sm:block absolute inset-0 bg-gradient-to-r from-[#091426] via-[#091426]/80 to-[#091426]/20"
          />
          <div aria-hidden="true" className="absolute inset-x-0 bottom-0 h-32 bg-gradient-to-t from-navy-950 to-transparent" />
        </div>

        <div className="relative z-10 mt-6 sm:-mt-28 max-w-5xl mx-auto px-4 sm:px-6 space-y-4">
          <RouteSearch routes={routes} />
          <ServiceAlertBanner />
        </div>
      </section>

      {/* Route tickets */}
      <section className="max-w-6xl mx-auto px-4 sm:px-6">
        <SectionHeading eyebrow="Our routes" title="Pick your ride" text="Each ticket shows the journey and the buses on a trip right now." />
        <div className="mt-10 flex flex-wrap justify-center gap-5">
          {routes.map((route) => (
            <RouteTicket
              key={route.routeId}
              route={route}
              live={live[route.routeId]}
              className="w-full md:w-[calc(50%-10px)] lg:w-[calc(33.333%-14px)]"
            />
          ))}
        </div>
      </section>

      {/* A day on the route */}
      <section className="max-w-5xl mx-auto px-4 sm:px-6">
        <SectionHeading eyebrow="An example day" title="A day on the route" text="How the pieces fit together, from the front door to the refund." />
        <ol className="relative mt-12 space-y-8 before:absolute before:left-5 before:top-2 before:bottom-2 before:w-px before:bg-navy-700 lg:before:left-1/2">
          {DAY_STORY.map(({ time, icon: Icon, title, text }, index) => (
            <li key={title} className="relative pl-14 lg:pl-0 lg:grid lg:grid-cols-2 lg:gap-16">
              <span className="absolute left-0 top-0 flex h-10 w-10 items-center justify-center rounded-full border border-emerald-400/50 bg-navy-950 text-emerald-300 lg:left-1/2 lg:-translate-x-1/2">
                <Icon className="w-4 h-4" aria-hidden="true" />
              </span>
              <div className={index % 2 === 0 ? 'lg:text-right' : 'lg:col-start-2'}>
                <p className="text-xs font-bold uppercase tracking-widest text-emerald-400">{time}</p>
                <h3 className="mt-1 text-lg font-bold">{title}</h3>
                <p className="mt-1 text-sm text-slate-400">{text}</p>
              </div>
            </li>
          ))}
        </ol>
        <p className="mt-10 text-center">
          <Link to="/how-it-works" className="inline-flex items-center gap-2 text-sm font-semibold text-emerald-400">
            See how it works <ArrowRight className="w-4 h-4" />
          </Link>
        </p>
      </section>

      {/* Crowd levels */}
      <section className="max-w-6xl mx-auto px-4 sm:px-6">
        <div className="grid lg:grid-cols-5 gap-8 lg:gap-12 items-start">
          <div className="lg:col-span-3">
            <p className="text-xs font-bold uppercase tracking-[0.2em] text-emerald-400">Crowd levels</p>
            <h2 className="mt-2 text-2xl sm:text-4xl font-black">How full is it?</h2>
            <p className="mt-3 text-sm sm:text-base text-slate-400">
              Each bus shows a level based on the passengers counted on board compared with its seats.
            </p>
            <ul className="mt-6 space-y-3">
              {CROWD_LEVELS.map((level, index) => (
                <li key={level.key} className="flex items-start gap-4 rounded-2xl border border-navy-800 bg-navy-900/70 p-4">
                  <span className="mt-1 flex shrink-0 gap-0.5" aria-hidden="true">
                    {CROWD_LEVELS.map((_, bar) => (
                      <span key={bar} className={`h-5 w-1.5 rounded-sm ${bar <= index ? level.dot : 'bg-navy-700'}`} />
                    ))}
                  </span>
                  <div className="min-w-0">
                    <p className={`font-bold ${level.text}`}>{level.label}</p>
                    <p className="text-sm text-slate-400">{level.meaning}</p>
                  </div>
                </li>
              ))}
            </ul>
          </div>

          <div className="lg:col-span-2 lg:sticky lg:top-24">
            <TiltCard max={3} className="rounded-3xl">
            <div className="relative overflow-hidden rounded-3xl border border-navy-800 bg-navy-900 p-6">
              <div className="relative">
              <p className="flex items-center gap-2 text-xs font-bold uppercase tracking-widest text-slate-400">
                <span className="relative flex h-2 w-2">
                  <span className="absolute inline-flex h-full w-full rounded-full bg-emerald-400 opacity-60 motion-safe:animate-ping" />
                  <span className="relative inline-flex h-2 w-2 rounded-full bg-emerald-400" />
                </span>
                Right now
              </p>
              {liveReady ? (
                <>
                  <p className="mt-3 text-6xl font-black text-emerald-400">{liveBuses.length}</p>
                  <p className="text-sm text-slate-400">{liveBuses.length === 1 ? 'bus is' : 'buses are'} on a trip</p>
                  <ul className="mt-5 space-y-2">
                    {crowdCounts.map((level) => (
                      <li key={level.key} className="flex items-center gap-3 text-sm">
                        <span className={`w-2.5 h-2.5 rounded-full ${level.dot}`} aria-hidden="true" />
                        <span className="w-16 text-slate-300">{level.label}</span>
                        <span className="h-2 flex-1 overflow-hidden rounded-full bg-navy-800">
                          <span
                            className={`block h-full rounded-full ${level.dot}`}
                            style={{ width: liveBuses.length ? `${(level.count / liveBuses.length) * 100}%` : 0 }}
                          />
                        </span>
                        <span className="w-5 text-right font-bold">{level.count}</span>
                      </li>
                    ))}
                  </ul>
                  <p className="mt-4 text-xs text-slate-500">Refreshes every 30 seconds. Demonstration buses may be simulated.</p>
                </>
              ) : (
                <p className="mt-3 text-sm text-slate-400">Live figures are not available right now.</p>
              )}
              </div>
            </div>
          </TiltCard>
          </div>
        </div>
      </section>

      {/* Tickets */}
      <section className="max-w-6xl mx-auto px-4 sm:px-6">
        <SectionHeading
          eyebrow="Tickets"
          title="Four ways to pay"
          text="Buy from your wallet, show the QR code and board. Fares here are for the demonstration and no real money is charged."
        />
        <div className="mt-10 grid sm:grid-cols-2 lg:grid-cols-4 gap-5">
          {TICKET_TYPES.map((type) => (
            <PassCard key={type.name} {...type} />
          ))}
        </div>
        <p className="mt-6 text-center text-xs text-slate-500">
          A ticket is checked against the route it was bought for and is scanned once. Unused, unexpired tickets can be cancelled for a full refund to your wallet.
        </p>
      </section>

      {/* Reviews */}
      <section className="max-w-6xl mx-auto px-4 sm:px-6">
        <SectionHeading eyebrow="Reviews" title={hasReal ? 'What passengers say' : 'What feedback looks like'} />
        {hasReal && (
          <div className="mt-8">
            <p className="flex items-center justify-center gap-2 text-sm text-slate-300">
              <Stars rating={reviews.averageRating} />
              <strong>{reviews.averageRating.toFixed(1)}</strong> from {reviews.totalReviews}{' '}
              {reviews.totalReviews === 1 ? 'passenger' : 'passengers'}
            </p>
            <div className="mt-8 grid sm:grid-cols-2 lg:grid-cols-3 gap-6">
              {reviews.reviews.slice(0, 3).map((review) => (
                <ReviewBubble key={`${review.name}-${review.createdAtUtc}`} name={review.name} rating={review.rating} comment={review.comment} />
              ))}
            </div>
          </div>
        )}
        {!hasReal && (
          <div className="mt-8">
            <p className="text-center text-sm text-slate-400 mb-6">No passenger reviews yet. Here are some examples of what feedback could look like.</p>
            <SampleReviews limit={3} />
          </div>
        )}
        <p className="mt-6 text-center">
          <Link to="/reviews" className="inline-flex items-center gap-2 text-sm font-semibold text-emerald-400">
            Read or write a review <ArrowRight className="w-4 h-4" />
          </Link>
        </p>
      </section>

      {/* FAQ preview */}
      <section className="max-w-3xl mx-auto px-4 sm:px-6">
        <SectionHeading eyebrow="FAQ" title="Common questions" />
        <div className="mt-8">
          <FaqList items={[FAQS[2], FAQS[4], FAQS[6], FAQS[7]]} />
        </div>
        <p className="mt-6 text-center">
          <Link to="/faq" className="inline-flex items-center gap-2 text-sm font-semibold text-emerald-400">
            All questions <ArrowRight className="w-4 h-4" />
          </Link>
        </p>
      </section>
    </div>
  );
}
