import { useEffect, useState } from 'react';
import driverTripService from '../services/driverTripService';

const SEND_INTERVAL_MS = 5000;
const MOVE_THRESHOLD_M = 20;
// A parked bus may produce no new fixes. Re-send the last one so the server still sees
// the driver as live (the fleet simulator takes over after 60 s of silence).
const HEARTBEAT_MS = 15000;

const IDLE = { status: 'idle', lastSentAt: null, accuracy: null, error: null };

function haversineMeters(a, b) {
  const toRad = (deg) => (deg * Math.PI) / 180;
  const dLat = toRad(b.latitude - a.latitude);
  const dLng = toRad(b.longitude - a.longitude);
  const h =
    Math.sin(dLat / 2) ** 2 +
    Math.cos(toRad(a.latitude)) * Math.cos(toRad(b.latitude)) * Math.sin(dLng / 2) ** 2;
  return 2 * 6371000 * Math.asin(Math.sqrt(h));
}

function speedKmh(fix, previous) {
  if (Number.isFinite(fix.speed) && fix.speed >= 0) return fix.speed * 3.6;
  if (!previous) return 0;
  const seconds = (fix.timestamp - previous.timestamp) / 1000;
  return seconds >= 1 ? (haversineMeters(previous, fix) / seconds) * 3.6 : 0;
}

/**
 * Streams the driver's phone position to the backend while a trip is active.
 * status: 'idle' | 'acquiring' | 'live' | 'denied' | 'error'
 */
export default function useDriverGpsBroadcast(scheduleId) {
  const [state, setState] = useState(IDLE);

  useEffect(() => {
    if (!scheduleId) {
      setState(IDLE);
      return undefined;
    }

    // Browsers only expose location on HTTPS or localhost.
    if (!window.isSecureContext || !navigator.geolocation) {
      setState({ ...IDLE, status: 'error', error: 'Location needs HTTPS (or localhost)' });
      return undefined;
    }

    let stopped = false;
    let sending = false;
    let latest = null; // newest fix from the device
    let sent = null; // last fix accepted by the server
    let lastAttemptAt = 0;
    let failed = false; // while true, retry on the normal interval only

    const update = (patch) => {
      if (!stopped) setState((prev) => ({ ...prev, ...patch }));
    };

    const maybeSend = async () => {
      if (stopped || sending || !latest) return;

      const elapsed = Date.now() - lastAttemptAt;
      const isNew = latest !== sent;
      const movedFar = !failed && isNew && sent && haversineMeters(sent, latest) > MOVE_THRESHOLD_M;
      const due = isNew ? elapsed >= SEND_INTERVAL_MS : elapsed >= HEARTBEAT_MS;
      if (!due && !movedFar) return;

      const fix = latest;
      sending = true;
      lastAttemptAt = Date.now();
      try {
        await driverTripService.updateGps(
          scheduleId,
          fix.latitude,
          fix.longitude,
          fix === sent ? 0 : fix.speedKmh
        );
        sent = fix;
        failed = false;
        update({ status: 'live', lastSentAt: new Date(), error: null });
      } catch (err) {
        failed = true;
        update({ status: 'error', error: err.response?.data?.message || 'Network problem, retrying' });
      } finally {
        sending = false;
      }
    };

    setState({ ...IDLE, status: 'acquiring' });

    const watchId = navigator.geolocation.watchPosition(
      ({ coords, timestamp }) => {
        const fix = {
          latitude: coords.latitude,
          longitude: coords.longitude,
          speed: coords.speed,
          timestamp,
        };
        fix.speedKmh = speedKmh(fix, latest);
        latest = fix;
        update({ accuracy: coords.accuracy });
        maybeSend();
      },
      (err) => {
        if (err.code === err.PERMISSION_DENIED) {
          latest = null;
          update({ status: 'denied', error: 'Allow location access for this site' });
        } else if (err.code === err.POSITION_UNAVAILABLE) {
          latest = null; // do not keep re-sending a stale position
          update({ status: 'error', error: 'GPS signal unavailable' });
        } else if (!latest) {
          update({ status: 'acquiring', error: null }); // timeout before the first fix
        }
      },
      { enableHighAccuracy: true, maximumAge: 5000, timeout: 15000 }
    );

    const timer = setInterval(maybeSend, 1000);

    return () => {
      stopped = true;
      clearInterval(timer);
      navigator.geolocation.clearWatch(watchId);
    };
  }, [scheduleId]);

  return state;
}
