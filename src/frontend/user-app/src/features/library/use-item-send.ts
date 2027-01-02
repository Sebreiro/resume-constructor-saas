import { useQueryClient } from "@tanstack/react-query";
import { ApiHttpError, markSessionStale, readStoredLibrary, sessionQueryOptions } from "@/api";
import type { LibraryChange } from "@/api";
import type { LibraryOpenPart } from "./library-page";
import type { ItemSaveOptions, TypedValues } from "./use-item-save";

/**
 * How a save ended that got an answer about its item:
 *
 * - `stored`: the server stored it. `isTypedOn` tells whether the fields hold something else by then than what was
 *   sent.
 * - `same`: it was refused, and the stored item says what the form says, so nothing is left to choose.
 * - `changed`: it was refused, and the stored item says something else.
 * - `gone`: it was refused, because the item, or the item a new one belongs to, is there no longer.
 * - `dropped`: the browser is signed in to another account or to none, so the page drops the form with everything else.
 */
export type SaveEnding<Item> =
  | { readonly name: "stored"; readonly change: LibraryChange<Item>; readonly isTypedOn: boolean }
  | { readonly name: "same"; readonly saved: Item }
  | { readonly name: "changed"; readonly saved: Item }
  | { readonly name: "gone" }
  | { readonly name: "dropped" };

/**
 * Names the text that says what is gone for a form. The profile, a new contact and a new job belong to nothing that can
 * be deleted, so there is none for them.
 */
export const goneKeyOf = ({ spot, kind, id }: LibraryOpenPart): "gone.parent" | "gone.item" | undefined => {
  if (spot === "add") {
    return id === undefined ? undefined : "gone.parent";
  }
  return kind === "profile" ? undefined : "gone.item";
};

/**
 * Gives the one request a form can send. A form at the place of an add makes a new item until there is a stored one
 * for it: the one it made, or the profile another tab made. A form at the place of an edit never adds, so it has a
 * stored item, or it is a fault of the page.
 *
 * @param options - What the form tells of its kind of item.
 * @param shown - The stored item the user was shown; nothing when there is none.
 * @returns The function that sends the values, and hands over what was stored before the whole form is.
 */
export const senderOf = <Item, Values, Field extends string>(
  { part, add, edit }: ItemSaveOptions<Item, Values, Field>,
  shown: Item | undefined,
): ((values: Values, onStored: (item: Item) => void) => Promise<LibraryChange<Item>>) => {
  if (shown !== undefined) {
    return (values, onStored) => edit(values, shown, onStored);
  }
  if (part.spot !== "add" || add === undefined) {
    throw new Error("An edit needs the stored item and its version.");
  }
  return add;
};

/**
 * Gives the function that sends a form and finds out what a refusal means before anything is said about the item. While
 * it asks, the form still runs.
 *
 * - The item was changed: the library is read aside, so a read that fails takes nothing from the page, and an answer is
 *   put on the page. An answer with the library of another account goes to the page too, which then drops everything.
 * - Something was not found: that is so as well when the browser is signed in to another account, so the session is
 *   asked first. Only for the same account the item is gone. A session that cannot be read counts as the same account.
 *
 * A form that can name nothing that is gone, every other refusal, every failure and a failed read reject with their
 * error, which the message of the form shows.
 *
 * @param options - What the form tells of its kind of item.
 * @param typed - What the fields hold.
 * @returns The function; it takes the stored item the user was shown, which a new item has none of, and what to do with
 * an item that was stored before the whole form is.
 */
export const useSend = <Item, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
  { opened, latest }: TypedValues<Item, Values, Field>,
) => {
  const { libraryId } = options.page.library;
  const queryClient = useQueryClient();

  const goneOr = (error: unknown): SaveEnding<Item> => {
    if (goneKeyOf(options.part) === undefined) {
      throw error;
    }
    return { name: "gone" };
  };
  const textOf = (values: Values): string => JSON.stringify(options.requestOf(values));
  const accountNow = () => queryClient.getQueryData(sessionQueryOptions().queryKey)?.email;

  const changedEnding = async (error: unknown): Promise<SaveEnding<Item>> => {
    const library = await readStoredLibrary(queryClient);
    if (library.libraryId !== libraryId) {
      return { name: "dropped" };
    }
    const saved = options.find(library, opened);
    return saved === undefined
      ? goneOr(error)
      : { name: textOf(latest()) === textOf(options.valuesOf(saved)) ? "same" : "changed", saved };
  };
  const missingEnding = async (error: unknown): Promise<SaveEnding<Item>> => {
    const account = accountNow();
    await markSessionStale(queryClient);
    return accountNow() === account ? goneOr(error) : { name: "dropped" };
  };

  return (shown: Item | undefined, onStored: (item: Item) => void): Promise<SaveEnding<Item>> => {
    const sent = latest();
    const request = senderOf(options, shown);
    return request(sent, onStored)
      .then((change): SaveEnding<Item> => {
        return { name: "stored", change, isTypedOn: textOf(latest()) !== textOf(sent) };
      })
      .catch((error: unknown) => {
        const code = error instanceof ApiHttpError ? error.code : undefined;
        if (code === "ItemChanged") {
          return changedEnding(error);
        }
        if (code === "NotFound") {
          return missingEnding(error);
        }
        throw error;
      });
  };
};
