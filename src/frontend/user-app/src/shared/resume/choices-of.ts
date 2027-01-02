import type { IndexedItem, ItemRows } from "./library-index";
import { indexOfLibrary, isShown, isTicked, itemsInOrder, sectionsInOrder, topItems, wordsOf } from "./library-index";
import type {
  ItemChoice,
  ItemKind,
  LibraryInput,
  NotShownReason,
  ResumeChoices,
  ResumeInput,
  SectionChoice,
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

const noMoves = { hasMoves: false, canMoveUp: false, canMoveDown: false };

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

const choiceOf = (rows: ItemRows, indexed: IndexedItem): ItemChoice => ({
  ...indexed.kinded,
  id: indexed.item.id,
  isTicked: isTicked(rows, indexed),
  isShown: isShown(rows, indexed),
  isNew: false,
  ...noMoves,
  notShown: reasonOf(rows, indexed),
  children: choicesIn(rows, indexed.children),
});

const choicesIn = (rows: ItemRows, list: readonly IndexedItem[]): readonly ItemChoice[] =>
  itemsInOrder(rows, list).map((indexed) => choiceOf(rows, indexed));

const withEverythingUnder = (choices: readonly ItemChoice[]): readonly ItemChoice[] =>
  choices.flatMap((choice) => [choice, ...withEverythingUnder(choice.children)]);

/**
 * Gives every item of the choices in the order of the page: the contacts, then section by section, and each item
 * before the items under it.
 *
 * @param choices - The choices, without what is counted from them.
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
  const contacts = choicesIn(words.rows, topItems(index, "contact"));
  const sections = sectionsInOrder(index, words)
    .filter(({ own, items }) => own !== undefined || items.length > 0)
    .map(({ place, own, items }): SectionChoice => {
      if (own === undefined) {
        return { kind: place.section, place, ...noMoves, items: choicesIn(words.rows, items) };
      }
      const choice = choiceOf(words.rows, own);
      return { kind: "Own", place, ...noMoves, own: choice, items: choice.children };
    });
  return { contacts, sections, newItemIds: [], isEmpty: index.size === 0 };
};
