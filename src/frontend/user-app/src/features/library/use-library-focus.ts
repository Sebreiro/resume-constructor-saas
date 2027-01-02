import { useEffect, useId, useMemo, useState } from "react";
import { focusPageTitle } from "@/shared/ui";

/**
 * The kinds of an item of the library. An own item stands in an own section, whose title the user made up.
 */
export type LibraryItemKind =
  | "profile"
  | "contact"
  | "job"
  | "role"
  | "bullet"
  | "summary"
  | "education"
  | "skillGroup"
  | "skill"
  | "language"
  | "project"
  | "certification"
  | "ownSection"
  | "ownItem";

/**
 * A place of the library page that can take keyboard focus: an add button, a button of the action row of an item, the
 * question before a delete, or a heading. Its three members are its name, which stays the same while the page is drawn
 * again.
 */
export interface LibraryPlace {
  /** What stands there. */
  readonly spot: "add" | "edit" | "moveUp" | "moveDown" | "delete" | "question" | "heading";

  /** The kind of the item. */
  readonly kind: LibraryItemKind;

  /**
   * The id of the item; for an add button the id of the item the new one belongs to, such as a job or a group of
   * skills. Left out for a place the page has once.
   */
  readonly id?: string | undefined;
}

/**
 * Tells whether two names are those of one place.
 *
 * @param one - A place, or nothing.
 * @param other - The other place.
 * @returns Whether both are the same place; nothing is no place.
 */
export const isSamePlace = (one: LibraryPlace | undefined, other: LibraryPlace): boolean =>
  one?.spot === other.spot && one.kind === other.kind && one.id === other.id;

/**
 * An item of the library by its kind and its id; the profile has no id.
 */
export type ItemPlace = Pick<LibraryPlace, "kind" | "id">;

/**
 * What {@link useLibraryFocus} gives the page.
 */
export interface LibraryFocus {
  /** Tells whether focus is on a button of the page that is unavailable, because it waits for a request. */
  readonly isOnWaitingButton: () => boolean;

  /** Gives the element id of a place. The element that stands there carries it, and a name can be joined from it. */
  readonly idOf: (place: LibraryPlace) => string;

  /**
   * Moves keyboard focus once the page was drawn again, so a place may come with that drawing. It goes to the first of
   * the places that is on the page.
   */
  readonly moveTo: (...places: readonly LibraryPlace[]) => void;

  /** Does what `moveTo` does, but only when focus is nowhere by then: for a part that left while it had focus. */
  readonly rescue: (places: readonly LibraryPlace[]) => void;

  /**
   * Remembers where keyboard focus is before a step that moves and removes parts of the page, and gives the function
   * that runs after the step. Focus on the button of the step stays there, and the button is scrolled into view. When
   * the element with focus is gone, or focus was lost with the button before, it goes to the first of the other places
   * that is on the page. In every other case focus stays as it is: React keeps it on an element it moves.
   */
  readonly keep: (button: LibraryPlace, near: readonly LibraryPlace[]) => () => void;
}

/**
 * Tells whether keyboard focus may be moved from where it is: it is inside one of the parts, or it is nowhere, as after
 * an element with focus left the page. Focus in any other place was put there by the user, and it stays.
 *
 * @param parts - The parts the user is asked about; one that is not on the page is `null`.
 * @returns Whether focus is in one of them or nowhere.
 */
export const isFocusWith = (...parts: readonly (Element | null)[]): boolean => {
  const focused = document.activeElement;
  return focused === null || focused === document.body || parts.some((part) => part?.contains(focused) === true);
};

/**
 * Where keyboard focus goes after the next drawing.
 */
interface FocusTarget {
  /** The ids of the places, the first choice first. */
  readonly ids: readonly string[];

  /** Whether it goes there only when it is nowhere. */
  readonly isRescue: boolean;
}

/**
 * Moves keyboard focus to the first of the places that is on the page, and scrolls it into view. WebKit scrolls to an
 * element that took focus only after the running step. When that step also made the page shorter, as the delete of an
 * item far down does, the browser moves the page to its new end first and drops the scroll. So it is asked for here.
 */
const focusFirst = (ids: readonly string[]): void => {
  const [element] = ids.flatMap((id) => document.getElementById(id) ?? []);
  if (element === undefined) {
    focusPageTitle();
  } else {
    element.focus();
    element.scrollIntoView({ block: "nearest" });
  }
};

/**
 * Builds what the page is given to work with focus.
 *
 * @param pageId - The id the ids of all places start with.
 * @param setTarget - Takes where focus goes after the next drawing.
 * @returns What the page is given.
 */
const focusOf = (pageId: string, setTarget: (target: FocusTarget) => void): LibraryFocus => {
  const idOf = ({ spot, kind, id }: LibraryPlace): string =>
    [pageId, spot, kind, id].filter((part) => part !== undefined).join("-");

  return {
    idOf,
    isOnWaitingButton: () => {
      const focused = document.activeElement;
      return focused?.getAttribute("aria-disabled") === "true" && focused.id.startsWith(`${pageId}-`);
    },
    moveTo: (...places) => {
      setTarget({ ids: places.map(idOf), isRescue: false });
    },
    rescue: (places) => {
      setTarget({ ids: places.map(idOf), isRescue: true });
    },
    keep: (button, near) => {
      const focused = document.activeElement;
      const pressed = document.getElementById(idOf(button));
      const wasLost = focused === document.body && pressed === null;

      return () => {
        if (wasLost || focused?.isConnected !== true) {
          focusFirst(near.map(idOf));
        } else if (focused === pressed) {
          pressed.focus();
        }
      };
    },
  };
};

/**
 * Names the places of the library page and moves keyboard focus between them, so a part of the page never holds an
 * element of another part. When no place is on the page, focus goes to the title of the page and is not lost.
 *
 * @returns The id of a place, the two moves, and the way to keep focus through a step. It is the same object at each
 * drawing.
 */
export const useLibraryFocus = (): LibraryFocus => {
  const pageId = useId();
  const [target, setTarget] = useState<FocusTarget>();

  useEffect(() => {
    if (target !== undefined && !(target.isRescue && document.activeElement !== document.body)) {
      focusFirst(target.ids);
    }
  }, [target]);

  return useMemo(() => focusOf(pageId, setTarget), [pageId]);
};
