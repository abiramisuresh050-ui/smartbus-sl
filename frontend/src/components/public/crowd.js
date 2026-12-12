// The three crowd levels the API reports.
export const CROWD_LEVELS = [
  { key: 'Low', label: 'Low', dot: 'bg-emerald-400', text: 'text-emerald-300', meaning: 'Under half the seats are taken. Easy to get on and find a seat.' },
  { key: 'Moderate', label: 'Moderate', dot: 'bg-amber-400', text: 'text-amber-300', meaning: 'At least half the seats are taken and the bus is filling up.' },
  { key: 'Crowded', label: 'Crowded', dot: 'bg-red-500', text: 'text-red-300', meaning: 'Very few seats or none are left. Expect to stand, or wait for the next bus.' },
];

export function crowdInfo(level) {
  return CROWD_LEVELS.find((c) => c.key === level) || CROWD_LEVELS[0];
}
