import type { ReactNode } from "react";
import type { LibraryChange } from "@/api";
import type { StoredItem } from "./item-kind";
import type { ListedKind } from "./library-kinds";

/**
 * The finished texts of a list, in the active language.
 *
 * @typeParam Item - A stored item.
 */
export interface ListTexts<Item> {
  /** The text of the add button. */
  readonly addText: string;

  /**
   * Gives the name of an item, for a heading, a hidden name and the announcement of a move. `number` is the place of
   * the item in the list, counted from one, for an item that has no name of its own.
   */
  readonly nameOf: (item: Item, number: number) => string;

  /** Gives the text that says the new place of an item; left out when it is "name: now 2 of 3". */
  readonly movedText?: (item: Item, position: number, total: number) => string;

  /** Gives the question before the delete of an item, which says and counts what goes with it. */
  readonly questionOf: (item: Item) => string;

  /** The text of the red button. */
  readonly confirmText: string;
}

/**
 * The two requests of a list.
 */
export interface ListCalls {
  /** Deletes an item with the version the user was shown, and reads the library again. */
  readonly remove: (id: string, version: number) => Promise<LibraryChange>;

  /** Sends the ids of the whole list in the new order. It reads nothing. */
  readonly order: (ids: readonly string[]) => Promise<unknown>;
}

/**
 * Everything the list of a kind of item has of its own. `ItemSection` draws it and has the rest: the order and its
 * moves, the action row, the question before a delete, the add button and the place of the forms. What the form of an
 * item has of its own is in the `ItemKind`. The two hooks run at each drawing of the list and of an open question.
 *
 * @typeParam Item - A stored item.
 */
export interface ListKind<Item extends StoredItem> {
  /** The kind of the items, which names their places on the page. */
  readonly kind: ListedKind;

  /**
   * How an item stands in the list, and what names it for its buttons.
   *
   * - `plain`: a list item whose whole text is its name.
   * - `hiddenName`: a list item that does not show its name.
   * - `headed`: a list item with its name as a heading.
   */
  readonly look: "plain" | "hiddenName" | "headed";

  /** Draws what an item shows; for an item with a heading, what stands under it. */
  readonly textOf: (item: Item) => ReactNode;

  /** Gives the texts. */
  readonly useTexts: () => ListTexts<Item>;

  /** Gives the requests. */
  readonly useListCalls: () => ListCalls;
}
