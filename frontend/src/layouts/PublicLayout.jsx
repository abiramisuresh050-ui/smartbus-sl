import React, { useEffect, useState } from 'react';
import BrandMark from '../components/BrandMark';
import { Link, NavLink, Outlet, useLocation } from 'react-router-dom';
import { ArrowRight, LayoutDashboard, LogIn, Mail, Menu, Phone, UserPlus, X } from 'lucide-react';
import { usePassengerAuth } from '../contexts/PassengerAuthContext';

const LINKS = [
  { to: '/', label: 'Home' },
  { to: '/routes', label: 'Routes' },
  { to: '/how-it-works', label: 'How it works' },
  { to: '/about', label: 'About Us' },
  { to: '/faq', label: 'FAQ' },
];

const FOOTER_COLUMNS = [
  { title: 'Explore', links: [...LINKS, { to: '/reviews', label: 'Reviews' }] },
  {
    title: 'Passengers',
    links: [
      { to: '/register', label: 'Create account' },
      { to: '/passenger/login', label: 'Sign in' },
      { to: '/passenger/tickets', label: 'My tickets' },
    ],
  },
  {
    title: 'Staff & legal',
    links: [
      { to: '/driver/login', label: 'Driver portal' },
      { to: '/admin/login', label: 'Operator portal' },
      { to: '/terms', label: 'Terms of use' },
      { to: '/privacy', label: 'Privacy policy' },
    ],
  },
];

// Demo contact details (the seeded administrator), not a real helpline
const CONTACT = { email: 'admin@smartbus.lk', phone: '+94 70 000 0000' };

function Logo() {
  return (
    <Link to="/" className="flex items-center gap-3 shrink-0">
      <BrandMark className="w-10 h-10" />
      <span className="font-bold text-lg">
        SmartBus <span className="text-emerald-400">SL</span>
      </span>
    </Link>
  );
}

/** Header and footer shared by the public pages. */
export default function PublicLayout() {
  const { passenger, isAuthenticated } = usePassengerAuth();
  const [menuOpen, setMenuOpen] = useState(false);
  const { pathname } = useLocation();

  useEffect(() => {
    setMenuOpen(false);
    window.scrollTo(0, 0);
  }, [pathname]);

  const linkClass = ({ isActive }) =>
    `px-3 py-2 rounded-lg text-sm font-semibold transition-colors ${
      isActive ? 'text-emerald-400 bg-emerald-500/10' : 'text-slate-300 hover:text-white hover:bg-navy-800/70'
    }`;

  const accountLinks = isAuthenticated ? (
    <Link
      to="/passenger/dashboard"
      className="inline-flex items-center justify-center gap-2 px-4 py-2 rounded-xl text-xs font-bold text-navy-950 bg-emerald-400 hover:bg-emerald-300"
    >
      <LayoutDashboard className="w-3.5 h-3.5" />
      Dashboard ({passenger?.fullName?.split(' ')[0] || 'Commuter'})
    </Link>
  ) : (
    <>
      <Link
        to="/passenger/login"
        className="inline-flex items-center justify-center gap-1.5 px-3.5 py-2 rounded-xl text-xs font-semibold text-slate-200 bg-navy-800 border border-navy-700"
      >
        <LogIn className="w-3.5 h-3.5 text-emerald-400" />
        Sign In
      </Link>
      <Link
        to="/register"
        className="inline-flex items-center justify-center gap-1.5 px-3.5 py-2 rounded-xl text-xs font-bold text-navy-950 bg-emerald-400 hover:bg-emerald-300"
      >
        <UserPlus className="w-3.5 h-3.5" />
        Register
      </Link>
    </>
  );

  return (
    <div className="min-h-screen bg-navy-950 text-white flex flex-col">
      <header className="sticky top-0 z-40 border-b border-navy-800 bg-navy-950/85 backdrop-blur-md px-4 sm:px-6 py-3">
        <div className="max-w-6xl mx-auto flex items-center justify-between gap-4">
          <Logo />
          <nav className="hidden lg:flex items-center gap-1">
            {LINKS.map((link) => (
              <NavLink key={link.to} to={link.to} end className={linkClass}>
                {link.label}
              </NavLink>
            ))}
          </nav>
          <div className="hidden lg:flex items-center gap-3">{accountLinks}</div>
          <button
            type="button"
            onClick={() => setMenuOpen((open) => !open)}
            className="lg:hidden p-2 rounded-lg text-slate-300 hover:bg-navy-800"
            aria-label="Toggle menu"
            aria-expanded={menuOpen}
          >
            {menuOpen ? <X className="w-6 h-6" /> : <Menu className="w-6 h-6" />}
          </button>
        </div>

        {menuOpen && (
          <nav className="lg:hidden flex flex-col gap-2 pt-4 max-h-[80vh] overflow-y-auto">
            {LINKS.map((link) => (
              <NavLink key={link.to} to={link.to} end className={linkClass}>
                {link.label}
              </NavLink>
            ))}
            {accountLinks}
          </nav>
        )}
      </header>

      <main className="flex-1">
        <Outlet />
      </main>

      <footer className="relative mt-24 border-t border-navy-800 bg-navy-900">
        <div className="max-w-6xl mx-auto px-4 sm:px-6">
          {/* Call to action overlapping the footer edge */}
          <div className="-translate-y-1/2 rounded-3xl bg-emerald-400 p-6 sm:p-8 flex flex-col md:flex-row items-start md:items-center justify-between gap-5 text-navy-950 shadow-2xl shadow-emerald-500/20">
            <div>
              <p className="text-xl sm:text-2xl font-black">Know your bus before you leave</p>
              <p className="text-sm font-medium mt-1">See where it is and how full it is.</p>
            </div>
            <Link
              to={isAuthenticated ? '/passenger/dashboard' : '/register'}
              className="inline-flex items-center gap-2 px-6 py-3 rounded-xl bg-navy-950 text-white text-sm font-bold shrink-0"
            >
              {isAuthenticated ? 'Open dashboard' : 'Get started'}
              <ArrowRight className="w-4 h-4" />
            </Link>
          </div>

          <div className="grid grid-cols-2 md:grid-cols-5 gap-8 pb-10 text-sm">
            <div className="col-span-2 space-y-3">
              <Logo />
              <p className="text-slate-400 max-w-xs">Live bus tracking, crowd levels and QR tickets. An academic pilot project.</p>
              <p className="flex items-center gap-2 text-slate-300 break-all">
                <Mail className="w-4 h-4 shrink-0 text-emerald-400" />
                {CONTACT.email}
              </p>
              <p className="flex items-center gap-2 text-slate-300">
                <Phone className="w-4 h-4 shrink-0 text-emerald-400" />
                {CONTACT.phone}
              </p>
              <p className="text-xs text-slate-500">Demo contact details only.</p>
            </div>
            {FOOTER_COLUMNS.map((column) => (
              <nav key={column.title}>
                <p className="text-xs font-bold uppercase tracking-widest text-emerald-400 mb-3">{column.title}</p>
                <ul className="space-y-2">
                  {column.links.map((link) => (
                    <li key={link.to}>
                      <Link to={link.to} className="text-slate-400 hover:text-white transition-colors">
                        {link.label}
                      </Link>
                    </li>
                  ))}
                </ul>
              </nav>
            ))}
          </div>

          <div className="border-t border-navy-800 py-5 flex flex-col sm:flex-row justify-between gap-2 text-xs text-slate-500">
            <p>&copy; {new Date().getFullYear()} SmartBus SL</p>
            <p>Map data &copy; OpenStreetMap contributors</p>
          </div>
        </div>
      </footer>
    </div>
  );
}
