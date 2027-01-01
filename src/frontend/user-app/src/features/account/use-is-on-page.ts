import { useEffect, useRef } from "react";

/**
 * Tells whether the part that uses it is still on the page. A request goes on after its part was left, so an answer
 * that arrives late asks this before it moves the browser or keyboard focus: the page the user reads by then is
 * another one.
 *
 * @returns A function that answers `true` from the time the part is on the page until it has left.
 */
export const useIsOnPage = (): (() => boolean) => {
  const isOnPageRef = useRef(false);

  useEffect(() => {
    isOnPageRef.current = true;
    return () => {
      isOnPageRef.current = false;
    };
  }, []);

  return () => isOnPageRef.current;
};
