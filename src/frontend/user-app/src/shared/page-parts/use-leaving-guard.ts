import { useQueryClient } from "@tanstack/react-query";
import { useBlocker } from "@tanstack/react-router";
import { sessionQueryOptions } from "@/api";
import type { OpenPartState } from "./use-open-part";

/**
 * Keeps a page open while its form is changed, also while the request of the form runs: a link of the app and the
 * browser's "Back" do nothing but what a press elsewhere on the page does, and the browser asks its own question
 * before a reload, a closed tab or another site. With an unchanged form and with none it holds nothing. A move to
 * another place of the same page is no way out, so it is never held: a link to a section, a link of the header to the
 * page that is open, and "Back" and "Forward" between places of the page. The form stays open there.
 *
 * It holds only while the session answer in the cache says signed in. So "Sign out" always works, and so does the move
 * of a guard after the session has ended: what was typed is lost then, because it must not wait for the next person.
 *
 * @typeParam Place - How the page names a place of it.
 * @param openPart - What is open on the page.
 */
export const useLeavingGuard = <Place extends object>(openPart: OpenPartState<Place>): void => {
  const queryClient = useQueryClient();
  const isSignedIn = (): boolean => queryClient.getQueryData(sessionQueryOptions().queryKey)?.state === "SignedIn";

  useBlocker({
    shouldBlockFn: ({ current, next }) => current.pathname !== next.pathname && isSignedIn() && openPart.hold(),
    enableBeforeUnload: () => isSignedIn() && openPart.isChanged(),
  });
};
