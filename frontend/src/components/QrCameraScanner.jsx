import { useEffect, useRef, useState } from 'react';
import { Html5Qrcode } from 'html5-qrcode';

// The same code is accepted again only after it has been out of view for this long.
const REPEAT_BLOCK_MS = 3000;

function describeCameraError(err) {
  const text = `${err?.name || ''} ${err?.message || err}`;
  if (/NotAllowedError|Permission/i.test(text)) {
    return 'Camera permission denied. Allow camera access for this site, then start the camera again.';
  }
  if (/NotFoundError|OverconstrainedError|Requested device not found/i.test(text)) {
    return 'No camera found on this device. Use the manual input below.';
  }
  if (/NotReadableError/i.test(text)) {
    return 'The camera is in use by another app. Close it and try again.';
  }
  return 'Could not start the camera. Use the manual input below.';
}

/**
 * Live QR scanning with the device camera.
 * onDecode(text) may return a promise; further codes are ignored until it settles.
 */
export default function QrCameraScanner({ onDecode, active, paused = false }) {
  const containerRef = useRef(null);
  const stopping = useRef(Promise.resolve()); // previous camera must be released first
  const [error, setError] = useState(null);

  // The camera callback outlives renders, so read the latest props through refs.
  const onDecodeRef = useRef(onDecode);
  const pausedRef = useRef(paused);
  onDecodeRef.current = onDecode;
  pausedRef.current = paused;

  useEffect(() => {
    if (!active) return undefined;
    setError(null);

    if (!window.isSecureContext || !navigator.mediaDevices?.getUserMedia) {
      setError('The camera needs a secure page. Run "npm run dev:https" and open the https:// address.');
      return undefined;
    }

    let cancelled = false;
    let busy = false;
    let lastText = null;
    let lastSeenAt = 0;

    const region = document.createElement('div');
    region.id = `qr-region-${Date.now()}`;
    containerRef.current.appendChild(region);
    let scanner = null;

    const handleDecoded = async (text) => {
      if (cancelled || busy || pausedRef.current) return;

      const repeat = text === lastText && Date.now() - lastSeenAt < REPEAT_BLOCK_MS;
      lastText = text;
      lastSeenAt = Date.now();
      if (repeat) return;

      busy = true;
      try {
        await onDecodeRef.current(text);
      } finally {
        busy = false;
        lastSeenAt = Date.now();
      }
    };

    const started = stopping.current.then(async () => {
      if (cancelled) return;
      scanner = new Html5Qrcode(region.id, { verbose: false });
      await scanner.start(
        { facingMode: 'environment' },
        {
          fps: 10,
          qrbox: (width, height) => {
            // The library throws below 50 px.
            const side = Math.max(50, Math.floor(Math.min(250, width * 0.8, height * 0.8)));
            return { width: side, height: side };
          },
        },
        handleDecoded,
        () => {} // called for every frame without a code
      );
    });

    started.catch((err) => {
      console.error('Camera start failed:', err);
      if (!cancelled) setError(describeCameraError(err));
    });

    return () => {
      cancelled = true;
      // Wait for a pending start before stopping, otherwise the camera could stay on.
      stopping.current = started
        .then(() => scanner?.isScanning && scanner.stop())
        .catch(() => {})
        .then(() => region.remove());
    };
  }, [active]);

  return (
    // Never display:none: a camera that is still starting must be able to measure its video.
    <div className="w-full">
      {active && error && (
        <p role="alert" className="text-sm font-semibold text-rose-400 text-center p-6">
          {error}
        </p>
      )}
      <div ref={containerRef} className="w-full max-w-md mx-auto" />
    </div>
  );
}
