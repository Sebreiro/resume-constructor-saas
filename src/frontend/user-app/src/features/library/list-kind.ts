import type { ReactNode } from "react";
import type { LibraryChange } from "@/api";
import type { StoredItem } from "./item-kind";
import type { ListedKind } from "./library-kinds";
import type { LibraryPage } from "./library-page";

/**
 * The finished texts of a list, in the active language.
 *
 * @typeParam Item - A stored item.
 */
export interface ListTexts<Item> {
  /** The text of the add button. */
  readonly addText: string;

  /**
   * The text of an empty list in the card of an item, above its add button; left out for a list that is never empty and
   * for a list of the page, whose text stands in the part of the page around it.
   */
  readonly emptyText?: string;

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
  /** Deletes an item, and reads the library again. `params` holds the version the user was shown. */
  readonly remove: (id: string, params: { readonly version: number }) => Promise<LibraryChange>;

  /**
   * Sends the new order, and reads nothing. `data` holds the ids of the whole list; `ownerId` is the id of the item
   * the list stands in, or of the library for a list of the page.
   */
  readonly order: (data: { readonly ids: string[] }, ownerId: string) => Promise<unknown>;
}

/**
 * Everything the list of a kind of item has of its own. `ItemSection` draws it and has the rest: the order and its
 * moves, the action row, the question before a delete, the add button and the place of the forms. What the form of an
 * item has of its own is in the `ItemKind`. The two hooks run at each drawing of the list and of an open question.
 *
 * An item is drawn again only when it changes, so the kind is one constant object, and what an item shows comes from
 * the item alone. What can change by itself, such as a text in the active language, is read by a hook in a component.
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
   * - `group`: a group of its own, with its name as a heading. In a list of the page it is a card, in a card a part
   *   with a line above it.
   */
  readonly look: "plain" | "hiddenName" | "headed" | "group";

  /**
   * The classes of the list and of its items, when they are not those of a card with a line between two items; left
   * out for groups.
   */
  readonly listStyles?: Readonly<Record<"list" | "item", string | undefined>>;

  /** Draws what an item shows; for an item with a heading, what stands under it. */
  readonly textOf: (item: Item) => ReactNode;

  /**
   * Draws the list that stands in a group; left out for an item without one. It stays while its form is open. It hands
   * the page on and reads nothing of it itself, because a list in which nothing is open has the page at rest.
   */
  readonly listOf?: (page: LibraryPage, item: Item) => ReactNode;

  /** Tells whether an item of a list with so many items has a "Delete"; left out when every item has one. */
  readonly canDelete?: (count: number) => boolean;

  /** Gives the texts. */
  readonly useTexts: () => ListTexts<Item>;

  /** Gives the requests. */
  readonly useListCalls: () => ListCalls;
}
