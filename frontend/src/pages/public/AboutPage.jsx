import React from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, Bus, Compass, Gauge, ShieldCheck } from 'lucide-react';
import SectionHeading from '../../components/public/SectionHeading';
import SpotlightCard from '../../components/public/SpotlightCard';
import usePublicRoutes from '../../hooks/usePublicRoutes';
import useRouteLive from '../../hooks/useRouteLive';
import { ABOUT_BANNER } from '../../data/heroImages';
import { usePassengerAuth } from '../../contexts/PassengerAuthContext';

const VALUES = [
  { icon: Compass, title: 'Know before you board', text: 'Where the bus is, how full it is and when it should arrive, shown before you leave for the stop.' },
  { icon: Gauge, title: 'Honest estimates', text: 'Arrival times come from the stops left and the bus speed. They do not include live traffic, and we say so.' },
  { icon: ShieldCheck, title: 'Open routes, private accounts', text: 'Routes and stops are public for anyone to see. Live tracking, tickets and your wallet need an account.' },
];

function Stat({ value, label }) {
  return (
    <div className="rounded-3xl border border-navy-800 bg-navy-900 p-6">
      <p className="text-4xl sm:text-5xl font-black text-white">{value}</p>
      <p className="mt-1 text-xs font-semibold uppercase tracking-wider text-emerald-400">{label}</p>
    </div>
  );
}

export default function AboutPage() {
  const { isAuthenticated } = usePassengerAuth();
  const { routes } = usePublicRoutes();
  const live = useRouteLive(routes);

  const liveReady = Object.keys(live).length > 0;
  const liveBuses = Object.values(live).reduce((sum, entry) => sum + entry.buses.length, 0);
  const totalStops = routes.reduce((sum, route) => sum + route.stops.length, 0);

  return (
    <div className="space-y-20 sm:space-y-28 pb-10">
      {/* Banner */}
      <section className="relative isolate overflow-hidden bg-[#0B1424]">
        <img
          src={ABOUT_BANNER.src}
          srcSet={`${ABOUT_BANNER.srcSmall} 960w, ${ABOUT_BANNER.src} 1920w`}
          sizes="100vw"
          alt={ABOUT_BANNER.alt}
          className="absolute inset-0 -z-10 h-full w-full object-cover object-[center_42%]"
        />
        <div
          aria-hidden="true"
          className="absolute inset-0 -z-10 bg-gradient-to-r from-[#0B1424]/95 via-[#0B1424]/75 to-[#0B1424]/25"
        />
        <div className="max-w-6xl mx-auto px-4 sm:px-6 py-16 pb-24 sm:py-28">
          <p className="text-xs font-bold uppercase tracking-[0.2em] text-emerald-400">About Us</p>
          <h1 className="mt-3 max-w-2xl text-3xl sm:text-5xl font-black leading-tight">Built around the people who ride</h1>
          <p className="mt-4 max-w-md text-sm sm:text-lg text-slate-300">
            Who we are and what we are trying to fix for bus passengers.
          </p>
        </div>
        <div aria-hidden="true" className="absolute inset-x-0 bottom-0 -z-10 h-16 bg-gradient-to-t from-navy-950 to-transparent" />
      </section>

      {/* Who we are */}
      <section className="max-w-6xl mx-auto px-4 sm:px-6 grid lg:grid-cols-2 gap-10 lg:gap-16 items-center">
        <div>
          <p className="text-xs font-bold uppercase tracking-[0.2em] text-emerald-400">Who we are</p>
          <h2 className="mt-2 text-2xl sm:text-4xl font-black">A smarter wait for the bus</h2>
          <div className="mt-4 space-y-4 text-sm sm:text-base text-slate-400">
            <p>
              SmartBus SL is an academic pilot project for public buses in Sri Lanka. It puts live bus positions, crowd levels, arrival
              estimates and QR tickets in one place, so passengers spend less time guessing at the roadside.
            </p>
            <p>
              The pilot covers routes in Colombo, Kandy and Jaffna. It is a demonstration, not a commercial service, so wallet top-ups charge no
              real money.
            </p>
          </div>
        </div>
        <div className="grid grid-cols-2 gap-4">
          <Stat value={routes.length || '–'} label="pilot routes" />
          <Stat value={totalStops || '–'} label="stops" />
          <Stat value={liveReady ? liveBuses : '–'} label="buses on a trip now" />
          <Stat value="4" label="ticket types" />
        </div>
      </section>

      {/* What we stand for */}
      <section className="max-w-6xl mx-auto px-4 sm:px-6">
        <SectionHeading eyebrow="What we stand for" title="Three promises" />
        <div className="mt-10 grid gap-5 md:grid-cols-3 md:grid-rows-2">
          {/* Featured card: the one solid emerald surface on the page */}
          <div className="md:col-span-2 md:row-span-2 flex flex-col rounded-3xl bg-emerald-400 p-8 sm:p-10 text-navy-950">
            <span className="inline-flex h-12 w-12 items-center justify-center rounded-2xl bg-navy-950 text-emerald-400">
              <Compass className="h-6 w-6" aria-hidden="true" />
            </span>
            <p className="mt-5 text-xs font-bold uppercase tracking-widest text-navy-950/70">Promise 01</p>
            <h3 className="mt-1 text-2xl sm:text-3xl font-black">{VALUES[0].title}</h3>
            <p className="mt-2 max-w-md text-sm sm:text-base font-medium text-navy-950/80">{VALUES[0].text}</p>
            {/* Decorative route line */}
            <div aria-hidden="true" className="mt-auto pt-10">
              <div className="relative flex items-center justify-between">
                <span className="absolute inset-x-1 top-1/2 border-t-2 border-dashed border-navy-950/40" />
                {[0, 1, 2, 3, 4].map((n) => (
                  <span key={n} className={`relative h-3 w-3 rounded-full border-2 border-navy-950 ${n < 3 ? 'bg-navy-950' : 'bg-emerald-400'}`} />
                ))}
                <span className="absolute left-[50%] -top-7 flex h-8 w-8 -translate-x-1/2 items-center justify-center rounded-full bg-navy-950 text-emerald-400">
                  <Bus className="h-4 w-4" />
                </span>
              </div>
              <p className="mt-3 flex justify-between text-[11px] font-bold uppercase tracking-widest text-navy-950/70">
                <span>Your stop</span>
                <span>Arriving</span>
              </p>
            </div>
          </div>

          {VALUES.slice(1).map(({ icon: Icon, title, text }, index) => (
            <SpotlightCard key={title}>
              <span className="inline-flex h-11 w-11 items-center justify-center rounded-2xl bg-emerald-400/10 text-emerald-400">
                <Icon className="h-5 w-5" aria-hidden="true" />
              </span>
              <p className="mt-4 text-xs font-bold uppercase tracking-widest text-emerald-400">Promise 0{index + 2}</p>
              <h3 className="mt-1 font-bold text-lg">{title}</h3>
              <p className="mt-1 text-sm text-slate-400">{text}</p>
            </SpotlightCard>
          ))}
        </div>
      </section>

      {/* Call to action */}
      <section className="max-w-4xl mx-auto px-4 sm:px-6">
        <div className="rounded-3xl border border-navy-800 bg-navy-900 p-8 sm:p-10 text-center">
          <h2 className="text-xl sm:text-3xl font-black">Ready to ride smarter?</h2>
          <p className="mt-2 text-sm text-slate-400">See the routes, then create an account to track buses and buy tickets.</p>
          <div className="mt-6 flex flex-wrap justify-center gap-3">
            <Link
              to={isAuthenticated ? '/passenger/dashboard' : '/register'}
              className="inline-flex items-center gap-2 rounded-xl bg-emerald-400 hover:bg-emerald-300 px-6 py-3 text-sm font-bold text-navy-950"
            >
              {isAuthenticated ? 'Open dashboard' : 'Create an account'}
              <ArrowRight className="w-4 h-4" />
            </Link>
            <Link to="/routes" className="inline-flex items-center gap-2 rounded-xl border border-navy-700 px-6 py-3 text-sm font-bold text-slate-200">
              View routes
            </Link>
          </div>
        </div>
      </section>
    </div>
  );
}
