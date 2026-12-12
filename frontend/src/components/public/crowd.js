// Crowd levels as the API reports them (older code also uses "Moderate" for Medium).
export const CROWD_LEVELS = [
  { key: 'Low', label: 'Low', dot: 'bg-emerald-400', text: 'text-emerald-300', meaning: 'Plenty of seats free. Easy to get on and find a seat.' },
  { key: 'Medium', label: 'Medium', dot: 'bg-amber-400', text: 'text-amber-300', meaning: 'Seats are filling up. You may need to stand for part of the trip.' },
  { key: 'High', label: 'High', dot: 'bg-orange-500', text: 'text-orange-300', meaning: 'Most seats are taken and people are standing. Consider the next bus if you can wait.' },
  { key: 'Full', label: 'Full', dot: 'bg-red-500', text: 'text-red-300', meaning: 'At capacity. The driver may not be able to take more passengers.' },
];

export function crowdInfo(level) {
  const key = level === 'Moderate' ? 'Medium' : level;
  return CROWD_LEVELS.find((c) => c.key === key) || CROWD_LEVELS[0];
}
