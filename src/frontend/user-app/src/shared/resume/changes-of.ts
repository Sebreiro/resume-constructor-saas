import { choicesOf } from "./choices-of";
import type { IndexedItem, ItemRows, LibraryIndex, ResumeWords } from "./library-index";
import {
  hasWord,
  indexOfLibrary,
  isSectionShown,
  isShown,
  itemsInOrder,
  sectionsInOrder,
  wordsOf,
} from "./library-index";
import type { LibraryInput, ResumeChange, ResumeInput, ResumePress, SectionPlace } from "./resume-types";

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

type PressOf<Kind extends ResumePress["kind"]> = Extract<ResumePress, { readonly kind: Kind }>;

const changesOfTick = (
  index: LibraryIndex,
  { rows }: ResumeWords,
  { itemId, isShown: isPutIn }: PressOf<"tick">,
): readonly ResumeChange[] => {
  const indexed = index.get(itemId);
  if (indexed === undefined) {
    return [];
  }
  const items = isPutIn ? itemsOfTick(rows, indexed) : [indexed];
  return shownChanges(
    isPutIn,
    items.map(({ item }) => item.id),
  );
};

/**
 * Moves an entry past the next shown one in a direction, and past what is not shown between the two.
 *
 * @returns The whole list in its new order; undefined when the entry is not shown or no shown one is left to pass.
 */
const movedPast = <Entry>(
  entries: readonly Entry[],
  direction: "up" | "down",
  isPressed: (entry: Entry) => boolean,
  isEntryShown: (entry: Entry) => boolean,
): readonly Entry[] | undefined => {
  const line = direction === "down" ? entries : entries.toReversed();
  const from = line.findIndex(isPressed);
  const pressed = line[from];
  const past = line.findIndex((entry, at) => at > from && isEntryShown(entry));
  if (pressed === undefined || !isEntryShown(pressed) || past === -1) {
    return undefined;
  }
  const moved = line.toSpliced(past + 1, 0, pressed).toSpliced(from, 1);
  return direction === "down" ? moved : moved.toReversed();
};

const changesOfMove = (
  index: LibraryIndex,
  { rows }: ResumeWords,
  { itemId, direction }: PressOf<"move">,
): readonly ResumeChange[] => {
  const pressed = index.get(itemId);
  if (pressed === undefined || pressed.kind === "ownSection") {
    return [];
  }
  const moved = movedPast(
    itemsInOrder(rows, pressed.list),
    direction,
    (indexed) => indexed === pressed,
    (indexed) => isShown(rows, indexed),
  );
  return moved === undefined ? [] : [{ kind: "itemOrder", itemIds: moved.map(({ item }) => item.id) }];
};

const isSamePlace = (first: SectionPlace, second: SectionPlace): boolean =>
  "itemId" in first
    ? "itemId" in second && first.itemId === second.itemId
    : "section" in second && first.section === second.section;

const changesOfSectionMove = (
  index: LibraryIndex,
  words: ResumeWords,
  { section, direction }: PressOf<"moveSection">,
): readonly ResumeChange[] => {
  const moved = movedPast(
    sectionsInOrder(index, words),
    direction,
    ({ place }) => isSamePlace(place, section),
    (entry) => isSectionShown(words.rows, entry),
  );
  return moved === undefined ? [] : [{ kind: "sectionOrder", sections: moved.map(({ place }) => place) }];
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
  const words = wordsOf(resume);
  switch (press.kind) {
    case "tick":
      return changesOfTick(index, words, press);
    case "leaveOutNew":
      return shownChanges(false, choicesOf(library, resume).newItemIds);
    case "move":
      return changesOfMove(index, words, press);
    case "moveSection":
      return changesOfSectionMove(index, words, press);
  }
};
