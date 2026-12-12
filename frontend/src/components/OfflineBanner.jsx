import React, { useEffect, useState } from 'react';

export default function OfflineBanner() {
  const [online, setOnline] = useState(navigator.onLine);

  useEffect(() => {
    const update = () => setOnline(navigator.onLine);
    window.addEventListener('online', update);
    window.addEventListener('offline', update);
    return () => {
      window.removeEventListener('online', update);
      window.removeEventListener('offline', update);
    };
  }, []);

  if (online) return null;

  return (
    <div
      role="status"
      className="fixed bottom-0 inset-x-0 z-[2000] bg-amber-500 text-slate-950 text-center text-sm font-semibold px-4 py-2"
    >
      You are offline. Live bus data, tickets and wallet balance are unavailable until you reconnect.
    </div>
  );
}
