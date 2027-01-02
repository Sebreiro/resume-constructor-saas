import type { IndexedItem, IndexedSection, ItemRows, ResumeWords } from "./library-index";
import {
  hasWord,
  indexOfLibrary,
  isSectionShown,
  isShown,
  isTicked,
  itemsInOrder,
  sectionsInOrder,
  topItems,
  wordsOf,
} from "./library-index";
import type {
  ItemChoice,
  ItemKind,
  LibraryInput,
  NotShownReason,
  ResumeChoices,
  ResumeInput,
  SectionChoice,
  SectionMoves,
} from "./resume-types";

/**
 * What a ticked item has to say when the nearest item above it that is not ticked is of a kind.
 */
const reasonsAbove: ReadonlyMap<ItemKind, NotShownReason> = new Map([
  ["job", "job"],
  ["role", "role"],
  ["skillGroup", "group"],
  ["ownSection", "section"],
]);

/**
 * What a ticked heading of a kind has to say when nothing under it is shown.
 */
const reasonsUnder: ReadonlyMap<ItemKind, NotShownReason> = new Map([
  ["job", "needsRole"],
  ["skillGroup", "needsSkill"],
  ["ownSection", "needsItem"],
]);

type Moves = Omit<SectionMoves, "items">;

/**
 * An own section is moved as a section, so the choice of its own tick has no moves.
 */
const noMoves: Moves = { hasMoves: false, canMoveUp: false, canMoveDown: false };

/**
 * Gives each entry of a list, which is in the order of the resume, the moves it has. A move passes a shown entry, so an
 * entry that is not shown has none, and so has the only shown one.
 */
const withMoves = <Entry>(
  entries: readonly Entry[],
  isEntryShown: (entry: Entry) => boolean,
): readonly { readonly entry: Entry; readonly moves: Moves }[] => {
  const shown = entries.map(isEntryShown);
  const first = shown.indexOf(true);
  const last = shown.lastIndexOf(true);
  return entries.map((entry, at) => {
    const canMoveUp = shown[at] === true && at > first;
    const canMoveDown = shown[at] === true && at < last;
    return { entry, moves: { hasMoves: canMoveUp || canMoveDown, canMoveUp, canMoveDown } };
  });
};

const nearestNotTicked = (rows: ItemRows, { parent }: IndexedItem): IndexedItem | undefined =>
  parent === undefined || !isTicked(rows, parent) ? parent : nearestNotTicked(rows, parent);

const reasonOf = (rows: ItemRows, indexed: IndexedItem): NotShownReason | undefined => {
  if (!isTicked(rows, indexed) || isShown(rows, indexed)) {
    return undefined;
  }
  const above = nearestNotTicked(rows, indexed);
  if (above !== undefined) {
    return reasonsAbove.get(above.kind);
  }
  return indexed.children.length === 0 ? "empty" : reasonsUnder.get(indexed.kind);
};

const isNew = ({ createdAt, rows }: ResumeWords, indexed: IndexedItem): boolean =>
  !hasWord(rows, indexed) && indexed.item.createdAt > createdAt;

const choiceOf = (words: ResumeWords, indexed: IndexedItem, moves: Moves): ItemChoice => ({
  ...indexed.kinded,
  id: indexed.item.id,
  isTicked: isTicked(words.rows, indexed),
  isShown: isShown(words.rows, indexed),
  isNew: isNew(words, indexed),
  ...moves,
  notShown: reasonOf(words.rows, indexed),
  children: choicesIn(words, indexed.children),
});

const choicesIn = (words: ResumeWords, list: readonly IndexedItem[]): readonly ItemChoice[] =>
  withMoves(itemsInOrder(words.rows, list), (indexed) => isShown(words.rows, indexed)).map(({ entry, moves }) =>
    choiceOf(words, entry, moves),
  );

const sectionChoiceOf = (words: ResumeWords, { place, own, items }: IndexedSection, moves: Moves): SectionChoice => {
  if (own === undefined) {
    return { kind: place.section, place, ...moves, items: choicesIn(words, items) };
  }
  const choice = choiceOf(words, own, noMoves);
  return { kind: "Own", place, ...moves, own: choice, items: choice.children };
};

const withEverythingUnder = (choices: readonly ItemChoice[]): readonly ItemChoice[] =>
  choices.flatMap((choice) => [choice, ...withEverythingUnder(choice.children)]);

/**
 * Gives every item of the choices in the order of the page: the contacts, then section by section, and each item
 * before the items under it.
 *
 * @param choices - The choices, or the two lists of them.
 * @returns The items in one list.
 */
export const everyChoice = ({
  contacts,
  sections,
}: Pick<ResumeChoices, "contacts" | "sections">): readonly ItemChoice[] =>
  withEverythingUnder([
    ...contacts,
    ...sections.flatMap((section) => ("own" in section ? section.own : section.items)),
  ]);

/**
 * Gives every item of the library as a choice for a resume, in the order of the resume. What the resume does not show
 * stands at its place in the whole list. A fixed section without an item in the library is left out.
 *
 * @param library - The library of this moment.
 * @param resume - The stored resume, with the changes that are still on their way applied to it.
 * @returns The choices. Neither input is changed.
 */
export const choicesOf = (library: LibraryInput, resume: ResumeInput): ResumeChoices => {
  const index = indexOfLibrary(library);
  const words = wordsOf(resume);
  const contacts = choicesIn(words, topItems(index, "contact"));
  const offered = sectionsInOrder(index, words).filter(({ own, items }) => own !== undefined || items.length > 0);
  const sections = withMoves(offered, (section) => isSectionShown(words.rows, section)).map(({ entry, moves }) =>
    sectionChoiceOf(words, entry, moves),
  );
  const newItems = everyChoice({ contacts, sections }).filter((choice) => choice.isNew);
  return { contacts, sections, newItemIds: newItems.map(({ id }) => id), isEmpty: index.size === 0 };
};
