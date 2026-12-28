import { useEffect, useRef } from 'react';
import { useNavigate } from 'react-router';

/**
 * Leads to another page after the server has answered. Somebody who has gone back or elsewhere in the meantime stays where they are, so say
 * with a message that it worked.
 */
export function useNavigateFromHere(): (to: string) => Promise<void> {
  const navigate = useNavigate();
  const isHere = useRef(false);
  useEffect(() => {
    isHere.current = true;
    return () => {
      isHere.current = false;
    };
  }, []);
  return async (to) => {
    if (isHere.current) await navigate(to);
  };
}
