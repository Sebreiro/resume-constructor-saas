import type { AnyRouter } from "@tanstack/react-router";
import { focusPageTitle } from "@/shared/ui";

/**
 * The events of the window that count as a press of the user: a key and a pointer.
 */
const pressEvents = ["keydown", "pointerdown"] as const;

/**
 * Starts the rule that puts keyboard focus on the title of the screen after a move inside the app: a link, a
 * redirect of a guard, the move after sign-in.
 *
 * The rule follows the moves the router has resolved, which is after the new screen is on the page, and looks only
 * at a move whose path changed, so a change of the fragment or of a search value moves no focus. It moves focus only
 * when the user has pressed a key or a pointer since the rule was started. A first load has no such press, also one
 * that a guard redirects, so the app moves no focus on a first load. The rule listens for the first press on the
 * window, in the capture phase, so no screen can hide a press from it.
 *
 * @param router - The router whose moves the rule follows.
 * @returns A function that ends the rule: it stops listening for a press and for the moves of the router.
 */
export const startFocusAfterMove = (router: AnyRouter): (() => void) => {
  const presses = new AbortController();
  let hasPressed = false;
  const notePress = (): void => {
    hasPressed = true;
    presses.abort();
  };

  pressEvents.forEach((name) => {
    window.addEventListener(name, notePress, { capture: true, signal: presses.signal });
  });
  const endMoves = router.subscribe("onResolved", ({ pathChanged }) => {
    if (pathChanged && hasPressed) {
      focusPageTitle();
    }
  });

  return () => {
    presses.abort();
    endMoves();
  };
};
