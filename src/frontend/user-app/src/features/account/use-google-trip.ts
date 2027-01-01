import { useEffect, useRef } from "react";
import { useGoogleStart } from "@/api";
import type { GoogleStartRequestDto, LeaveForProvider } from "@/api";
import { useIsOnPage } from "./use-is-on-page";

/**
 * Gives a wait that ends when the browser shows the page again from its history, without loading it, as "Back" from
 * the provider's page does. The browser says so with a `pageshow` event whose `persisted` is true; a `pageshow` of a
 * page that was loaded ends no wait. Only the newest wait is ended, and a wait nobody ends stays open, which is what
 * a page that was left needs.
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
    };
  }, []);

  return () =>
    new Promise((resolve) => {
      endWaitRef.current = resolve;
    });
};

/**
 * Gives the one trip to the sign-in provider, which "Continue with Google" and "Connect Google" both start. The
 * trip sends the start request with what it is given, hands the address the server answered to the given function,
 * which a part reads from `useLeaveForProvider`, and to nothing else, and then waits until the browser shows the
 * page again from its history. So its promise stays open while the page is being left, and the part that started
 * it keeps its waiting look. A start request that fails rejects the trip with the error of the api module, and the
 * function is not called. Neither is it when the part has left the page before the answer came: the trip ends
 * there, so nobody is pulled away from the page they went to in the meantime.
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
