import type { ReactNode } from "react";
import type { LibraryChange } from "@/api";
import type { FieldError } from "@/shared/forms";
import type { useTranslation } from "@/shared/i18n";
import type { KindPlace } from "./library-kinds";
import type { ItemSave, ItemSaveOptions, SavedItem } from "./use-item-save";

/**
 * The ways to call the translation function of the library.
 */
type TextArguments = Parameters<ReturnType<typeof useTranslation<"library">>["t"]>;

/**
 * Picks the first argument of the one way to call a function with that argument alone.
 */
type OnlyArgument<Arguments extends readonly unknown[]> = Arguments extends unknown
  ? 1 extends Arguments["length"]
    ? Arguments[0]
    : never
  : never;

/**
 * The key of a text of the library. A key that is in no file fails the type check.
 */
export type LibraryTextKey = Extract<OnlyArgument<TextArguments>, string>;

/**
 * A stored item of a kind that has lists.
 */
export interface StoredItem extends SavedItem {
  /** Its id. */
  readonly id: string;
}

/**
 * The fields of an open form: their elements, which are the same objects at each drawing, what `useItemSave` asks of
 * them beside that, and how they are drawn.
 *
 * @typeParam Values - What the fields hold, as the user typed it.
 * @typeParam Field - The fields, by the names of the members of the request body.
 */
export interface ItemFields<Values, Field extends string> extends Pick<
  ItemSaveOptions<unknown, Values, Field>,
  "inputs" | "settle" | "enter"
> {
  /**
   * Draws the group of fields with what they hold, their error lines and their change handler. `save` does what "Save"
   * does, for a field in which Enter does not submit the form by itself.
   */
  readonly draw: (state: Omit<ItemSave<Values, Field>, "form">, save: () => void) => ReactNode;
}

/**
 * The requests of a form.
 *
 * @typeParam Item - A stored item, and what the server answers to its save.
 * @typeParam Values - What the fields hold.
 */
export interface ItemCalls<Item, Values> {
  /**
   * Sends the checked values as a new item of what has the id: the item the new one stands under, or the library for a
   * kind with one list on the page. A kind whose new item has a form of its own leaves it out.
   */
  readonly add?: (values: Values, ownerId: string) => Promise<LibraryChange<Item>>;

  /** Sends the checked values with the version of the stored item the user was shown. */
  readonly edit: (values: Values, shown: Item) => Promise<LibraryChange<Item>>;
}

/**
 * Everything the form of a kind of item has of its own. `KindForm` draws it and has the rest: the save and its
 * endings, the buttons, the message and the focus after the save. So a kind knows neither the page, nor what is open on
 * it, nor how its form stands. Its three hooks run at each drawing of the form, in the order they stand here.
 *
 * @typeParam Item - A stored item.
 * @typeParam Values - What the fields hold.
 * @typeParam Field - The fields.
 */
export interface ItemKind<Item extends StoredItem, Values, Field extends string> extends Pick<
  ItemSaveOptions<Item, Values, Field>,
  "fields" | "valuesOf" | "isSame" | "requestOf" | "check" | "savedText"
> {
  /** Where the items of the kind are in a library: its entry in `libraryKinds`. */
  readonly place: KindPlace<Item>;

  /** The title of the form of a new item. */
  readonly newTitle: LibraryTextKey;

  /** The title of the form of a stored item. */
  readonly editTitle: LibraryTextKey;

  /**
   * Whether the name of an item is a heading with a list of its own under it. After a new one focus goes to the name,
   * because the next step is under it. After a new item of another kind it goes back to the add button, because the
   * next step is often one more.
   */
  readonly isHeaded: boolean;

  /** Whether the form is as wide as a text that is read, for a field with a paragraph; left out for single lines. */
  readonly isWide?: boolean;

  /** Gives the function that gives the finished text of an error on a field, in the active language. */
  readonly useErrorText: () => (field: Field, error: FieldError, values: Values) => string;

  /** Gives the fields: their elements, and how they are drawn. */
  readonly useFields: () => ItemFields<Values, Field>;

  /** Gives the two requests. */
  readonly useCalls: () => ItemCalls<Item, Values>;
}
