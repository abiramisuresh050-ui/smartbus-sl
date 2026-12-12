import React from 'react';

/** Card that tilts toward the mouse with a moving glare. Static for touch and reduced-motion users. */
export default function TiltCard({ children, className = '', max = 7 }) {
  const handleMove = (event) => {
    if (event.pointerType !== 'mouse') return;
    const el = event.currentTarget;
    const box = el.getBoundingClientRect();
    const px = (event.clientX - box.left) / box.width;
    const py = (event.clientY - box.top) / box.height;
    el.style.setProperty('--rx', `${(0.5 - py) * max * 2}deg`);
    el.style.setProperty('--ry', `${(px - 0.5) * max * 2}deg`);
    el.style.setProperty('--gx', `${px * 100}%`);
    el.style.setProperty('--gy', `${py * 100}%`);
  };
  const handleLeave = (event) => {
    const el = event.currentTarget;
    ['--rx', '--ry'].forEach((name) => el.style.setProperty(name, '0deg'));
  };

  return (
    <div onPointerMove={handleMove} onPointerLeave={handleLeave} className={`tilt-card-3d relative ${className}`}>
      {children}
      <div aria-hidden="true" className="tilt-glare pointer-events-none absolute inset-0 rounded-[inherit]" />
    </div>
  );
}
