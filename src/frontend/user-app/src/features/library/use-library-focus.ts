import { useEffect, useId, useState } from "react";
import { focusPageTitle } from "@/shared/ui";

/**
 * The kinds of an item of the library.
 */
export type LibraryItemKind = "profile" | "contact" | "job" | "role" | "bullet";

/**
 * A place of the library page that can take keyboard focus: an add button, the "Edit" or the "Delete" of an item, or
 * a heading. Its three members are its name, which stays the same while the page is drawn again.
 */
export interface LibraryPlace {
  /** What stands there. */
  readonly spot: "add" | "edit" | "delete" | "heading";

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
}

/**
 * Names the places of the library page and moves keyboard focus between them, so a part of the page never holds an
 * element of another part. When the place is not on the page, focus goes to the title of the page and is not lost.
 *
 * @returns The id of a place, and the move.
 */
export const useLibraryFocus = (): LibraryFocus => {
  const pageId = useId();
  const [target, setTarget] = useState<{ readonly id: string }>();

  const idOf = ({ spot, kind, id }: LibraryPlace): string =>
    [pageId, spot, kind, id].filter((part) => part !== undefined).join("-");

  useEffect(() => {
    if (target === undefined) {
      return;
    }
    const element = document.getElementById(target.id);
    if (element === null) {
      focusPageTitle();
    } else {
      element.focus();
    }
  }, [target]);

  return {
    idOf,
    moveTo: (place) => {
      setTarget({ id: idOf(place) });
    },
  };
};
