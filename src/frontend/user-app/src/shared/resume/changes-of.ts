import type { IndexedItem, ItemRows } from "./library-index";
import { hasWord, indexOfLibrary, wordsOf } from "./library-index";
import type { LibraryInput, ResumeChange, ResumeInput, ResumePress } from "./resume-types";

/**
 * The most ids that the server takes in one change of ticks.
 */
const maxIdsInChange = 500;

/**
 * Makes the changes that put items in or leave them out, none for no item.
 */
const shownChanges = (isShown: boolean, itemIds: readonly string[]): readonly ResumeChange[] =>
  Array.from({ length: Math.ceil(itemIds.length / maxIdsInChange) }, (_, at) => ({
    kind: "shown",
    isShown,
    itemIds: itemIds.slice(at * maxIdsInChange, (at + 1) * maxIdsInChange),
  }));

const itemsAbove = ({ parent }: IndexedItem): readonly IndexedItem[] =>
  parent === undefined ? [] : [...itemsAbove(parent), parent];

/**
 * Gives everything under an item, level by level, so that no item stands before the one above it.
 */
const itemsBelow = ({ children }: IndexedItem): readonly IndexedItem[] => [
  ...children,
  ...children.flatMap(itemsBelow),
];

/**
 * Gives the items that a tick puts in: every item above the pressed one, also a ticked one, so the press holds when
 * an earlier removal of it fails; the item; and everything under it while the resume has no word on any of it.
 */
const itemsOfTick = (rows: ItemRows, indexed: IndexedItem): readonly IndexedItem[] => {
  const below = itemsBelow(indexed);
  const isFirstTick = !below.some((item) => hasWord(rows, item));
  return [...itemsAbove(indexed), indexed, ...(isFirstTick ? below : [])];
};

/**
 * Turns a press in the choices into what it changes. Everything that a press does stands here.
 *
 * @param library - The library of this moment.
 * @param resume - The stored resume, with the changes that are still on their way applied to it.
 * @param press - What the user pressed.
 * @returns The changes, to be sent one after another in this order; none when the press changes nothing.
 */
export const changesOf = (library: LibraryInput, resume: ResumeInput, press: ResumePress): readonly ResumeChange[] => {
  const index = indexOfLibrary(library);
  const { rows } = wordsOf(resume);
  if (press.kind !== "tick") {
    return [];
  }
  const indexed = index.get(press.itemId);
  if (indexed === undefined) {
    return [];
  }
  const items = press.isShown ? itemsOfTick(rows, indexed) : [indexed];
  return shownChanges(
    press.isShown,
    items.map(({ item }) => item.id),
  );
};
