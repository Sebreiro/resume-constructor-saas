import { createContext, use } from "react";
import type { ReactNode } from "react";
import type { LibraryPage, PagePartProps } from "./library-page";

/**
 * The props of {@link WaitingPart}.
 */
export interface WaitingPartProps extends PagePartProps {
  /** The part with its buttons. */
  readonly children: ReactNode;
}

const WaitingContext = createContext(false);

/**
 * Tells whether the buttons of the page wait, because a request of it runs: the page says so, or the
 * {@link WaitingPart} around does, for a button that was drawn with the page at rest.
 *
 * @param page - The page the button was drawn with.
 * @returns Whether the button waits.
 */
export const useIsWaiting = (page: LibraryPage): boolean => {
  const isPartWaiting = use(WaitingContext);
  return page.openPart.isWaiting || isPartWaiting;
};

/**
 * A part of the page whose items are drawn with `pageAt` or `pageAround`. At the start and at the end of a request it
 * lets every button in it know, so the buttons are drawn again and the items around them are not. A part in the list
 * of another item hears it from the part around that one.
 *
 * @param props - The page and the part.
 * @returns The part.
 */
export const WaitingPart = ({ page, children }: WaitingPartProps) => (
  <WaitingContext value={useIsWaiting(page)}>{children}</WaitingContext>
);
