import { useRouter } from "@tanstack/react-router";
import type { RegisteredRouter, RouterHistory } from "@tanstack/react-router";
import { useCallback, useEffect } from "react";
import { librarySections, showSection } from "./library-sections";
import type { LibrarySection } from "./library-sections";
import { isFocusWith } from "./use-library-focus";

/**
 * The path of the library page, for an event of the browser that may be about another page.
 */
const libraryPath = "/library";

/**
 * The histories whose library page has shown a library since it was opened. The mark is kept here and not in the page,
 * because the page is drawn anew when another account signs in, and that is no new visit.
 */
const openedPages = new WeakSet<RouterHistory>();

/**
 * Notes that the library page has shown a library, until the router moves to another path.
 */
const noteOpened = (router: RegisteredRouter): void => {
  openedPages.add(router.history);
  const endNote = router.subscribe("onBeforeLoad", ({ pathChanged }) => {
    if (pathChanged) {
      openedPages.delete(router.history);
      endNote();
    }
  });
};

/**
 * Finds the section an address names. The name can be any text, so it is only compared with the fixed ids.
 */
const sectionNamed = (name: string): LibrarySection | undefined => librarySections.find(({ id }) => id === name);

/**
 * Listens for focus that leaves an element while the address stands already at a place. The browsers take focus from an
 * element when "Back" or "Forward" changes what stands after `#`, some before they report the move and some after it.
 *
 * @returns The function to call when the move is reported. It gives focus back to the element that lost it in this
 * move. Focus that the user took away before the move, or put somewhere since, stays as it is.
 */
const listenForLostFocus = (signal: AbortSignal): ((address: string) => void) => {
  let lost: { readonly element: EventTarget | null; readonly address: string } | undefined;
  const onFocusOut = ({ target }: FocusEvent): void => {
    lost = { element: target, address: window.location.href };
  };
  const onFocusIn = (): void => {
    lost = undefined;
  };
  window.addEventListener("focusout", onFocusOut, { signal });
  window.addEventListener("focusin", onFocusIn, { signal });

  return (address) => {
    const element = lost?.address === address ? lost.element : undefined;
    lost = undefined;
    if (element instanceof HTMLElement && isFocusWith()) {
      element.focus({ preventScroll: true });
    }
  };
};

/**
 * Keeps the browser from scrolling to where the user was when "Back" or "Forward" shows a place of the page. The
 * browser does it after the router went to the place the address names, and so undoes that.
 *
 * @returns The function that lets the browser do it again for the pages that follow.
 */
const keepPlaceOfAddress = (): (() => void) => {
  const before = window.history.scrollRestoration;
  window.history.scrollRestoration = "manual";

  return () => {
    window.history.scrollRestoration = before;
  };
};

/**
 * Follows a section in the address of the library page where the router and the browser do not.
 *
 * - The page is opened at the section when its library is shown for the first time in a visit, also after "Try again".
 *   The router looks for the section when it draws the page, and then the library is still on its way. It happens once,
 *   so no later read and no other account moves the view or the focus again. A user who put focus into something else
 *   meanwhile, such as the header, is left alone.
 * - A section that is typed into the address while the library is shown counts as a press on its link. The browser
 *   reports it as it reports "Back", but gives the new entry of the history no state, and every entry of the router has
 *   one.
 * - "Back" and "Forward" between places of the page move the view, which the router does, and no focus.
 *
 * @returns The function to call when a library is shown. It answers whether the page was opened at a section, so no
 * other place takes focus.
 */
export const useSectionAddress = (): (() => boolean) => {
  const router = useRouter();

  useEffect(() => {
    const listening = new AbortController();
    const letBrowserScroll = keepPlaceOfAddress();
    const giveFocusBack = listenForLostFocus(listening.signal);
    const onPlaceChange = ({ newURL }: HashChangeEvent): void => {
      const { pathname, hash } = window.location;
      const section = sectionNamed(hash.slice(1));
      if (window.history.state === null && pathname === libraryPath && section !== undefined) {
        showSection(section);
      } else {
        giveFocusBack(newURL);
      }
    };

    window.addEventListener("hashchange", onPlaceChange, { signal: listening.signal });
    return () => {
      listening.abort();
      letBrowserScroll();
    };
  }, []);

  return useCallback(() => {
    if (openedPages.has(router.history)) {
      return false;
    }
    noteOpened(router);
    const section = sectionNamed(router.state.location.hash);
    if (section !== undefined && isFocusWith(document.querySelector("h1"))) {
      showSection(section);
    }
    return section !== undefined;
  }, [router]);
};
