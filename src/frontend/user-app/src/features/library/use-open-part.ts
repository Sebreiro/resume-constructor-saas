import { useState } from "react";
import type { LibraryPlace } from "./use-library-focus";

/**
 * What is open on the library page: the form of a new item, the form of a stored one, or the question before a delete.
 * It has the name of the button that opened it, so focus finds its way back.
 */
export type OpenPart = LibraryPlace & { readonly spot: "add" | "edit" | "delete" };

/**
 * What {@link useOpenPart} gives the page.
 */
export interface OpenPartState {
  /** What is open; nothing when no form and no question is. */
  readonly part: OpenPart | undefined;

  /** Whether a request of the page runs, so every button under the title waits. */
  readonly isWaiting: boolean;

  /** Says that a request of the page starts or has ended. */
  readonly setIsWaiting: (isWaiting: boolean) => void;

  /** Opens a form or a question. A button of the page calls it through `press`. */
  readonly open: (part: OpenPart) => void;

  /** Closes what is open. */
  readonly close: () => void;

  /** Answers the press of a button of the page outside the open part: does nothing while a request runs. */
  readonly press: (action: () => void) => void;
}

/**
 * Keeps the one thing that is open on the library page.
 *
 * @returns What is open, whether the page waits, and the functions that change both.
 */
export const useOpenPart = (): OpenPartState => {
  const [part, setPart] = useState<OpenPart>();
  const [isWaiting, setIsWaiting] = useState(false);

  const close = (): void => {
    setPart(undefined);
  };

  const press = (action: () => void): void => {
    if (isWaiting) {
      return;
    }
    close();
    action();
  };

  return { part, isWaiting, setIsWaiting, open: setPart, close, press };
};
