import React from 'react';

/** The SmartBus SL logo mark (public/logo-mark.svg). Size it with width/height classes. */
export default function BrandMark({ className = 'w-10 h-10' }) {
  return <img src="/logo-mark.svg" alt="" aria-hidden="true" draggable="false" className={`shrink-0 ${className}`} />;
}
