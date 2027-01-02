import { useMemo } from "react";
import { useNewest } from "@/shared/page-parts";
import type { LibraryPage } from "./library-page";
import type { ItemPlace } from "./use-library-focus";

/**
 * The page without the one at rest, which is made from it.
 */
type PageNow = Omit<LibraryPage, "atRest">;

/**
 * Makes the page at rest: nothing is open on it, no list of it moves and no text of a move stands on it. What it shows
 * never changes, and everything it does is done by the page of now.
 *
 * @param pageNow - Gives the page as it is when it is asked.
 * @param fixed - What is the same at each drawing of the page.
 * @returns The page at rest.
 */
const restOf = (
  pageNow: () => PageNow,
  { focus, formHost, formRef }: Pick<PageNow, "focus"> & Pick<PageNow["openPart"], "formHost" | "formRef">,
): LibraryPage => {
  const openPartNow = () => pageNow().openPart;
  const page: LibraryPage = {
    get library() {
      return pageNow().library;
    },
    isPartGone: false,
    openPart: {
      part: undefined,
      opened: undefined,
      openings: 0,
      formHost,
      isWaiting: false,
      setIsWaiting: (isWaiting) => {
        openPartNow().setIsWaiting(isWaiting);
      },
      open: (part) => {
        openPartNow().open(part);
      },
      become: (part) => {
        openPartNow().become(part);
      },
      close: () => {
        openPartNow().close();
      },
      formRef,
      isChanged: () => openPartNow().isChanged(),
      hold: () => openPartNow().hold(),
      press: (action) => {
        openPartNow().press(action);
      },
    },
    formAt: undefined,
    focus,
    moves: {
      heldOrder: () => undefined,
      isRunning: () => false,
      start: (move) => {
        pageNow().moves.start(move);
      },
      problem: undefined,
      lists: [],
    },
    itemsInUse: [],
    get atRest() {
      return page;
    },
    announce: (text) => {
      pageNow().announce(text);
    },
    onSavedNotRead: () => {
      pageNow().onSavedNotRead();
    },
  };
  return page;
};

/**
 * Keeps the page at rest for the items of the library page. It stays the same object as long as the page is open.
 *
 * @param page - The page of this drawing.
 * @returns The page at rest.
 */
export const usePageAtRest = (page: PageNow): LibraryPage => {
  const pageNow = useNewest(() => page);
  const { focus } = page;
  const { formHost, formRef } = page.openPart;

  return useMemo(() => restOf(pageNow, { focus, formHost, formRef }), [pageNow, focus, formHost, formRef]);
};

const pageWhenIn = (
  places: readonly (ItemPlace | undefined)[],
  { kind, id }: ItemPlace,
  page: LibraryPage,
): LibraryPage => (places.some((place) => place?.kind === kind && place.id === id) ? page : page.atRest);

/**
 * Gives the page for an item itself, without the list in it: the page of this drawing when its form or its question is
 * open or the text of a move stands at it, and else the page at rest. So the item is drawn again only when one of
 * these comes, changes or leaves. That every button of the page waits is no reason: see `WaitingPart`.
 *
 * @param page - The page.
 * @param item - The item.
 * @returns The page to draw the item with.
 */
export const pageAt = (page: LibraryPage, item: ItemPlace): LibraryPage =>
  pageWhenIn([page.formAt, page.openPart.part, page.moves.problem?.place], item, page);

/**
 * Gives the page for an item together with the list in it: the page of this drawing when something of {@link pageAt}
 * is so for the item or for one that stands in it, or when a list in it moves, and else the page at rest.
 *
 * @param page - The page.
 * @param item - The item.
 * @returns The page to draw the item and its list with.
 */
export const pageAround = (page: LibraryPage, item: ItemPlace): LibraryPage => pageWhenIn(page.itemsInUse, item, page);
