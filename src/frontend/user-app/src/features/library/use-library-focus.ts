import { useEffect, useId, useState } from "react";
import { focusPageTitle } from "@/shared/ui";

/**
 * The kinds of an item of the library.
 */
export type LibraryItemKind = "profile" | "contact" | "job" | "role" | "bullet";

/**
 * A place of the library page that can take keyboard focus: an add button, a button of the action row of an item, or a
 * heading. Its three members are its name, which stays the same while the page is drawn again.
 */
export interface LibraryPlace {
  /** What stands there. */
  readonly spot: "add" | "edit" | "moveUp" | "moveDown" | "delete" | "heading";

  /** The kind of the item. */
  readonly kind: LibraryItemKind;

  /**
   * The id of the item; for an add button the id of the job or the role the new item belongs to. Left out for a place
   * the page has once.
   */
  readonly id?: string | undefined;
}

/**
 * An item of the library by its kind and its id; the profile has no id.
 */
export type ItemPlace = Pick<LibraryPlace, "kind" | "id">;

/**
 * What {@link useLibraryFocus} gives the page.
 */
export interface LibraryFocus {
  /** Gives the element id of a place. The element that stands there carries it, and a name can be joined from it. */
  readonly idOf: (place: LibraryPlace) => string;

  /** Moves keyboard focus to a place once the page was drawn again, so the place may come with that drawing. */
  readonly moveTo: (place: LibraryPlace) => void;

  /**
   * Remembers where keyboard focus is before a step that moves and removes parts of the page, and gives the function
   * that runs after the step. Focus on the button of the step stays there, and the button is scrolled into view. When
   * the element with focus is gone, or focus was lost with the button before, it goes to the first of the other places
   * that is on the page. In every other case focus stays as it is: React keeps it on an element it moves.
   */
  readonly keep: (button: LibraryPlace, near: readonly LibraryPlace[]) => () => void;
}

const focusFirst = (ids: readonly string[]): void => {
  const [element] = ids.flatMap((id) => document.getElementById(id) ?? []);
  if (element === undefined) {
    focusPageTitle();
  } else {
    element.focus();
  }
};

/**
 * Names the places of the library page and moves keyboard focus between them, so a part of the page never holds an
 * element of another part. When the place is not on the page, focus goes to the title of the page and is not lost.
 *
 * @returns The id of a place, the move, and the way to keep focus through a step.
 */
export const useLibraryFocus = (): LibraryFocus => {
  const pageId = useId();
  const [target, setTarget] = useState<{ readonly id: string }>();

  const idOf = ({ spot, kind, id }: LibraryPlace): string =>
    [pageId, spot, kind, id].filter((part) => part !== undefined).join("-");

  useEffect(() => {
    if (target !== undefined) {
      focusFirst([target.id]);
    }
  }, [target]);

  return {
    idOf,
    moveTo: (place) => {
      setTarget({ id: idOf(place) });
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
