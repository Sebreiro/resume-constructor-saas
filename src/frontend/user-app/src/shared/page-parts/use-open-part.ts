import { useRef, useState } from "react";
import type { RefObject } from "react";

/**
 * What is open on a page: the form of a new item, the form of a stored one, or the question before a delete. It has the
 * name of the button that opened it, so focus finds its way back.
 *
 * @typeParam Place - How the page names a place of it, as an object.
 */
export type OpenPart<Place extends object> = Place & { readonly spot: "add" | "edit" | "delete" };

/**
 * What the open form or question tells the page, so a press elsewhere can be answered. A question is never changed.
 */
export interface OpenForm {
  /** Tells whether a field holds something else than when the form opened, or something that is not stored for sure. */
  readonly isChanged: () => boolean;

  /** Says in the message of the form that the text is not saved yet, as a new alert for each call. */
  readonly sayFinishFirst: () => void;

  /** Gives the button of the form that takes focus then: "Save", or another one while that cannot be used. */
  readonly focusTarget: () => HTMLElement | null;

  /** Gives the element of the form or the question, for what has to stay where it is on the screen. */
  readonly element: () => HTMLElement | null;
}

/**
 * What {@link useOpenPart} gives the page.
 *
 * @typeParam Place - How the page names a place of it.
 */
export interface OpenPartState<Place extends object> {
  /** What is open; nothing when no form and no question is. */
  readonly part: OpenPart<Place> | undefined;

  /** What was open at first: the form of a new item keeps it when it becomes the form of the item that was made. */
  readonly opened: OpenPart<Place> | undefined;

  /** A number that is another one each time something opens, so no form gets what the last one held. */
  readonly openings: number;

  /** The element the open form is drawn in. It is the same one wherever on the page the form stands. */
  readonly formHost: HTMLElement;

  /** Whether a request of the page runs, so every button under the title waits. */
  readonly isWaiting: boolean;

  /** Says that a request of the page starts or has ended. */
  readonly setIsWaiting: (isWaiting: boolean) => void;

  /** Opens a form or a question. A button of the page calls it through `press`. */
  readonly open: (part: OpenPart<Place>) => void;

  /** Says that the open form is the one of another item from now on. It stays the same form with what it holds. */
  readonly become: (part: OpenPart<Place>) => void;

  /** Closes what is open. */
  readonly close: () => void;

  /** Where the open form or question puts what it tells the page; empty while none is open. */
  readonly formRef: RefObject<OpenForm | null>;

  /** Tells whether the open form is changed. */
  readonly isChanged: () => boolean;

  /**
   * Keeps a changed form from being lost: the form says that its text is not saved, and focus goes to its button.
   * Answers whether the form is changed, so the caller does nothing else. An unchanged form and no form say nothing.
   */
  readonly hold: () => boolean;

  /**
   * Answers the press of a button of the page outside the open part. It does nothing while a request runs, and a
   * changed form is held. Else it closes what is open and runs the action.
   */
  readonly press: (action: () => void) => void;
}

/**
 * What is open and how it came.
 */
type Opening<Place extends object> = Pick<OpenPartState<Place>, "part" | "opened" | "openings">;

/**
 * Keeps the one thing that is open on a page. The function that answers a press elsewhere is here only, and
 * every button of the page goes through it, so no press can cost a typed text.
 *
 * @typeParam Place - How the page names a place of it.
 * @returns What is open, whether the page waits, and the functions that change both.
 */
export const useOpenPart = <Place extends object>(): OpenPartState<Place> => {
  const [opening, setOpening] = useState<Opening<Place>>({ part: undefined, opened: undefined, openings: 0 });
  const [isWaiting, setIsWaiting] = useState(false);
  const [formHost] = useState(() => document.createElement("div"));
  const formRef = useRef<OpenForm>(null);

  const isChanged = (): boolean => formRef.current?.isChanged() === true;

  const hold = (): boolean => {
    if (!isChanged()) {
      return false;
    }
    formRef.current?.sayFinishFirst();
    formRef.current?.focusTarget()?.focus();
    return true;
  };

  const open = (part: OpenPart<Place>): void => {
    setOpening(({ openings }) => ({ part, opened: part, openings: openings + 1 }));
  };

  const become = (part: OpenPart<Place>): void => {
    setOpening((last) => ({ ...last, part }));
  };

  const close = (): void => {
    setOpening((last) => ({ ...last, part: undefined, opened: undefined }));
  };

  const press = (action: () => void): void => {
    if (isWaiting || hold()) {
      return;
    }
    close();
    action();
  };

  return { ...opening, formHost, isWaiting, setIsWaiting, open, become, close, formRef, isChanged, hold, press };
};
