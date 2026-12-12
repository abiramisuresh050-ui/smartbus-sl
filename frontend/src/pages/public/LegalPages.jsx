import React from 'react';
import SectionHeading from '../../components/public/SectionHeading';

function LegalPage({ title, sections }) {
  return (
    <div className="max-w-3xl mx-auto px-4 sm:px-6 py-10 sm:py-14">
      <SectionHeading as="h1" eyebrow="Legal" title={title} text="SmartBus SL is an academic demonstration project." />
      <div className="mt-10 space-y-4">
        {sections.map(([heading, body]) => (
          <section key={heading} className="rounded-2xl bg-navy-900 border border-navy-800 p-5 sm:p-6">
            <h2 className="font-bold">{heading}</h2>
            <p className="mt-2 text-sm text-slate-400 leading-relaxed">{body}</p>
          </section>
        ))}
      </div>
    </div>
  );
}

const TERMS = [
  ['Demonstration service', 'This system is for study and demonstration. Do not rely on it to plan essential travel.'],
  ['Accounts', 'Give accurate details, keep your password private and use only your own account.'],
  ['Tickets and wallet', 'Wallet top-ups are simulated and no real money is charged. Tickets have no value outside this system.'],
  ['Cancellations', 'An unused, unexpired ticket can be cancelled and its fare returned to the wallet.'],
  ['Information accuracy', 'Positions, crowd levels, arrival times and route lines are estimates and may be wrong.'],
  ['Reviews', 'Keep reviews honest and respectful. Offensive or misleading reviews may be removed.'],
];

const PRIVACY = [
  ['What we store', 'Your name, email, mobile number, optional national ID number, a hashed password, wallet history, tickets, saved favourites and any review you write.'],
  ['Location', 'Driver positions are recorded while a trip is running. If you use “my location” to find stops, your position is sent to the server for that search.'],
  ['Passenger counting', 'The database keeps passenger numbers for each bus, not camera images.'],
  ['What others see', 'Reviews show your first name and last initial. Operators can see passenger account details to manage the service.'],
  ['Other services', 'Maps load from OpenStreetMap servers, which see your network address. Road paths are calculated by OSRM from bus stop positions only.'],
  ['In your browser', 'Your sign-in token and basic profile are kept in local storage until you sign out.'],
];

export function TermsPage() {
  return <LegalPage title="Terms of use" sections={TERMS} />;
}

export function PrivacyPage() {
  return <LegalPage title="Privacy policy" sections={PRIVACY} />;
}
