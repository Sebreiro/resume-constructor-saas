import { useEffect, useRef } from "react";
import { useGoogleStart } from "@/api";
import type { GoogleStartRequestDto, LeaveForProvider } from "@/api";
import { useIsOnPage } from "./use-is-on-page";

/**
 * How long a page waits at most for the move to the provider, in milliseconds. A move that is given up, by Escape or
 * by the stop button of the browser, leaves the page where it was, and not every browser tells the page so.
 */
const longestWaitMs = 15_000;

/**
 * Gives a wait that ends when the browser shows the page again from its history, without loading it, as "Back" from
 * the provider's page does. The browser says so with a `pageshow` event whose `persisted` is true; a `pageshow` of a
 * page that was loaded ends no wait. A wait also ends after {@link longestWaitMs}, for a page that is still there
 * because the move did not happen, and when the part leaves the page. Only the newest wait is ended by an event.
 *
 * @returns A function that starts such a wait.
 */
const useShownAgain = (): (() => Promise<void>) => {
  const endWaitRef = useRef<() => void>(undefined);

  useEffect(() => {
    const endWait = (event: PageTransitionEvent): void => {
      if (event.persisted) {
        endWaitRef.current?.();
      }
    };
    window.addEventListener("pageshow", endWait);
    return () => {
      window.removeEventListener("pageshow", endWait);
      endWaitRef.current?.();
    };
  }, []);

  return () =>
    new Promise((resolve) => {
      const timer = setTimeout(resolve, longestWaitMs);
      endWaitRef.current = () => {
        clearTimeout(timer);
        resolve();
      };
    });
};

/**
 * Gives the one trip to the sign-in provider, which "Continue with Google" and "Connect Google" both start. The
 * trip sends the start request with what it is given, hands the address the server answered to the given function,
 * which a part reads from `useLeaveForProvider`, and to nothing else, and then waits until the browser shows the
 * page again from its history, or for fifteen seconds when the move does not happen. So its promise stays open while
 * the page is being left, and the part that started it keeps its waiting look and is at rest again after a move that
 * was given up. A start request that fails rejects the trip with the error of the api module, and the function is
 * not called. Neither is it when the part has left the page before the answer came: the trip ends there, so nobody
 * is pulled away from the page they went to in the meantime.
 *
 * @returns A function that makes the trip with the body of the start request and the function that leaves.
 */
export const useGoogleTrip = (): ((
  data: GoogleStartRequestDto,
  leaveForProvider: LeaveForProvider,
) => Promise<void>) => {
  const start = useGoogleStart();
  const untilShownAgain = useShownAgain();
  const isOnPage = useIsOnPage();

  return async (data, leaveForProvider) => {
    const { address } = await start.mutateAsync({ data });
    if (!isOnPage()) {
      return;
    }
    leaveForProvider(address);
    await untilShownAgain();
  };
};
