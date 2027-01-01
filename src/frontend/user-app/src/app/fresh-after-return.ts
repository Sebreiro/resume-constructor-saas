import type { QueryClient } from "@tanstack/react-query";

/**
 * Starts the rule that asks the server again when the browser shows a page it kept. A trip to the sign-in provider
 * leaves the app, and "Back" may show the page of before the trip without loading it: with the session and the ways
 * in of that time, which the trip may have changed, or of an account that signed out since.
 *
 * The browser says that it shows a kept page with a `pageshow` event whose `persisted` is true. The rule then marks
 * every answer of the query cache stale, so each one a screen reads is asked again at once, and the guards, the
 * header and the screens follow the new answers. A page that was loaded has asked by itself, and the rule asks
 * nothing for it.
 *
 * @param queryClient - The query client whose answers are asked again.
 * @returns A function that ends the rule.
 */
export const startFreshAfterReturn = (queryClient: QueryClient): (() => void) => {
  const askAgain = ({ persisted }: PageTransitionEvent): void => {
    if (persisted) {
      void queryClient.invalidateQueries();
    }
  };

  window.addEventListener("pageshow", askAgain);
  return () => {
    window.removeEventListener("pageshow", askAgain);
  };
};
