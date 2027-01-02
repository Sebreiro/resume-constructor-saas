import type { QueryClient } from "@tanstack/react-query";
import { resumeChangesOf } from "@/api";

/**
 * Starts the rule that keeps a change of a resume from being lost with the page. The changes are sent one after
 * another while the user goes on, also to another page, so the rule belongs to the app and not to the page of the
 * resume. While a change is sent, waits or has failed, the browser asks before a reload, before the tab closes and
 * before another site opens. A change the server refused can never be stored, so it asks for none.
 *
 * At rest the window has no listener of this rule, because a page with one may be left out of the pages that "Back"
 * shows without loading them. A link of the app and "Back" inside the app are never held: the sending goes on.
 *
 * @param queryClient - The query client whose queue of changes the rule follows.
 * @returns A function that ends the rule.
 */
export const unsavedChanges = (queryClient: QueryClient): (() => void) => {
  const changes = resumeChangesOf(queryClient);
  const askFirst = (unload: BeforeUnloadEvent): void => {
    unload.preventDefault();
  };
  let isAsking = false;
  const ask = (isUnsaved: boolean): void => {
    if (isUnsaved !== isAsking) {
      isAsking = isUnsaved;
      window[isUnsaved ? "addEventListener" : "removeEventListener"]("beforeunload", askFirst);
    }
  };

  const unfollow = changes.subscribe(() => {
    ask(changes.hasUnsaved());
  });
  ask(changes.hasUnsaved());
  return () => {
    unfollow();
    ask(false);
  };
};
