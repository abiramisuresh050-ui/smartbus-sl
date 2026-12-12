import React, { useState } from 'react';
import {
  AlertTriangle,
  BarChart3,
  Building2,
  Bus,
  CalendarClock,
  Map,
  PlayCircle,
  QrCode,
  Radio,
  Search,
  Ticket,
  User,
  UserPlus,
  Users,
} from 'lucide-react';
import SectionHeading from '../../components/public/SectionHeading';
import SpotlightCard from '../../components/public/SpotlightCard';

const AUDIENCES = [
  {
    id: 'passenger',
    label: 'Passengers',
    icon: User,
    steps: [
      [UserPlus, 'Create an account', 'Register with your email and mobile number.'],
      [Search, 'Find your bus', 'Search between two stops, then check its position, crowd level and estimated arrival.'],
      [Ticket, 'Buy a ticket', 'Top up your wallet and choose a single ride, round trip or pass.'],
      [QrCode, 'Board with a QR code', 'Show the code to the driver, who scans it on board.'],
    ],
  },
  {
    id: 'driver',
    label: 'Drivers',
    icon: Bus,
    steps: [
      [PlayCircle, 'Start the shift', 'Sign in, clock in and start a scheduled trip.'],
      [Radio, 'Share the position', 'The phone sends its GPS position while the trip is running.'],
      [Users, 'Count and validate', 'Record boarding and alighting, and scan passenger tickets.'],
      [AlertTriangle, 'Report problems', 'Send an SOS or report a delay to the control centre.'],
    ],
  },
  {
    id: 'operator',
    label: 'Operators',
    icon: Building2,
    steps: [
      [CalendarClock, 'Plan the service', 'Manage routes, stops, buses, drivers, trips and rosters.'],
      [Map, 'Watch the fleet', 'Follow every bus and its crowd level on one live map.'],
      [AlertTriangle, 'Handle incidents', 'Log disruptions and publish alerts to passengers.'],
      [BarChart3, 'Review performance', 'See ridership, revenue and driver attendance.'],
    ],
  },
];

export default function HowItWorksPage() {
  const [activeId, setActiveId] = useState('passenger');
  const active = AUDIENCES.find((a) => a.id === activeId);

  return (
    <div className="max-w-5xl mx-auto px-4 sm:px-6 py-10 sm:py-14">
      <SectionHeading
        as="h1"
        eyebrow="How it works"
        title="One live view, three journeys"
        text="Choose who you are to follow the steps."
      />

      <div role="tablist" className="mt-8 mx-auto flex max-w-md rounded-2xl bg-navy-900 border border-navy-800 p-1">
        {AUDIENCES.map(({ id, label, icon: Icon }) => (
          <button
            key={id}
            type="button"
            role="tab"
            aria-selected={id === activeId}
            onClick={() => setActiveId(id)}
            className={`flex-1 flex flex-col sm:flex-row items-center justify-center gap-1 sm:gap-2 rounded-xl py-2.5 text-xs sm:text-sm font-bold transition-colors cursor-pointer ${
              id === activeId ? 'bg-emerald-400 hover:bg-emerald-300 text-navy-950' : 'text-slate-400 hover:text-white'
            }`}
          >
            <Icon className="w-4 h-4" />
            {label}
          </button>
        ))}
      </div>

      {/* Zig-zag timeline: one column on phones, alternating around the line on wider screens */}
      <ol className="relative mt-12 space-y-8 md:space-y-4">
        <div
          aria-hidden="true"
          className="absolute left-5 md:left-1/2 top-0 bottom-0 w-0.5 md:-translate-x-px bg-navy-700"
        />
        {active.steps.map(([Icon, title, text], index) => (
          <li
            key={title}
            className={`relative pl-14 md:pl-0 md:w-1/2 ${index % 2 ? 'md:ml-auto md:pl-12' : 'md:pr-12'}`}
          >
            <span
              className={`absolute top-6 left-0 z-10 flex w-10 h-10 items-center justify-center rounded-full bg-navy-950 border-2 border-emerald-400 text-sm font-black text-emerald-300 ${
                index % 2 ? 'md:-left-5' : 'md:left-auto md:-right-5'
              }`}
            >
              {index + 1}
            </span>
            <SpotlightCard>
              <span
                aria-hidden="true"
                className="absolute -top-4 right-0 text-8xl font-black text-white/[0.04] select-none"
              >
                {index + 1}
              </span>
              <span className="inline-flex w-12 h-12 rounded-2xl bg-emerald-400 text-navy-950 items-center justify-center">
                <Icon className="w-6 h-6" />
              </span>
              <h3 className="mt-4 text-lg font-bold">{title}</h3>
              <p className="mt-2 text-sm text-slate-400 leading-relaxed">{text}</p>
            </SpotlightCard>
          </li>
        ))}
      </ol>

      <p className="mt-10 text-center text-xs text-slate-500">
        This is a demonstration system: wallet top-ups are simulated and no real money is charged.
      </p>
    </div>
  );
}
