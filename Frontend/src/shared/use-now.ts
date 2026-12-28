import { useEffect, useState } from 'react';

const halfMinute = 30_000;

/** The present moment in milliseconds. It moves on while the page is open, so that what has started counts as started. */
export function useNow(): number {
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), halfMinute);
    return () => clearInterval(timer);
  }, []);
  return now;
}
