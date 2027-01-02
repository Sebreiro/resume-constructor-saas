import type { ItemKind, KindedItem, LibraryInput, LibraryItems, ResumeItemInput } from "./resume-types";

/**
 * An item of the library with its kind and its surroundings.
 */
export type IndexedItem = KindedItem & {
  /** The item it stands under; nothing for an item that stands under none. */
  readonly parent: IndexedItem | undefined;

  /** The items of its kind under the same parent, itself included, in the order of the library. */
  readonly list: readonly IndexedItem[];

  /** The items that stand under it, in the order of the library. */
  readonly children: readonly IndexedItem[];
};

/**
 * Every item of a library by its id.
 */
export type LibraryIndex = ReadonlyMap<string, IndexedItem>;

/**
 * What a resume says about the items, by their ids.
 */
export type ItemRows = ReadonlyMap<string, ResumeItemInput>;

const listOf = <Kind extends ItemKind>(kind: Kind, items: readonly LibraryItems[Kind][]): readonly KindedItem<Kind>[] =>
  items.map((item) => ({ kind, item }));

const nothing = (): readonly KindedItem[] => [];

/**
 * The table of the kinds: which items stand under an item of each kind. A kind without an entry does not compile.
 */
export const itemsUnder: { readonly [Kind in ItemKind]: (item: LibraryItems[Kind]) => readonly KindedItem[] } = {
  contact: nothing,
  summary: nothing,
  job: ({ roles }) => listOf("role", roles),
  role: ({ bullets }) => listOf("bullet", bullets),
  bullet: nothing,
  education: nothing,
  skillGroup: ({ skills }) => listOf("skill", skills),
  skill: nothing,
  language: nothing,
  project: nothing,
  certification: nothing,
  ownSection: ({ items }) => listOf("ownItem", items),
  ownItem: nothing,
};

const childrenOf = <Kind extends ItemKind>({ kind, item }: KindedItem<Kind>): readonly KindedItem[] =>
  itemsUnder[kind](item);

/**
 * The lists that stand under no item, in the order of the library page.
 */
const topLists = (library: LibraryInput): readonly (readonly KindedItem[])[] => [
  listOf("contact", library.contacts),
  listOf("summary", library.summaries),
  listOf("job", library.jobs),
  listOf("education", library.education),
  listOf("skillGroup", library.skillGroups),
  listOf("language", library.spokenLanguages),
  listOf("project", library.projects),
  listOf("certification", library.certifications),
  listOf("ownSection", library.customSections),
];

/**
 * Walks a library once and keeps every item with its kind, its parent, its list and its children. Everything in this
 * module that looks for an item reads it here.
 *
 * @param library - The library.
 * @returns The items by their ids.
 */
export const indexOfLibrary = (library: LibraryInput): LibraryIndex => {
  const index = new Map<string, IndexedItem>();
  const add = (items: readonly KindedItem[], parent: IndexedItem | undefined, list: IndexedItem[]): void => {
    for (const kinded of items) {
      const children: IndexedItem[] = [];
      const indexed: IndexedItem = { ...kinded, parent, list, children };
      list.push(indexed);
      index.set(kinded.item.id, indexed);
      add(childrenOf(kinded), indexed, children);
    }
  };
  for (const items of topLists(library)) {
    add(items, undefined, []);
  }
  return index;
};

/**
 * The kinds that are only a heading over the items under them.
 */
const headingKinds: ReadonlySet<ItemKind> = new Set<ItemKind>(["job", "skillGroup", "ownSection"]);

const isTickedToTheTop = (rows: ItemRows, { item, parent }: IndexedItem): boolean =>
  rows.get(item.id)?.isShown === true && (parent === undefined || isTickedToTheTop(rows, parent));

/**
 * Tells whether a resume shows an item: it is ticked, every item it stands under is ticked, and when it is a heading
 * over a list, an item of that list is shown. Nothing else decides it.
 *
 * @param rows - What the resume says about the items.
 * @param indexed - The item.
 * @returns Whether the item is in the resume.
 */
export const isShown = (rows: ItemRows, indexed: IndexedItem): boolean =>
  isTickedToTheTop(rows, indexed) &&
  (!headingKinds.has(indexed.kind) || indexed.children.some((child) => isShown(rows, child)));

/**
 * Puts a list into the order of a resume: the entries with a place stand first, by their place, and the others stand
 * after them in the order they have in the list. So a list without a place keeps its order.
 *
 * @param entries - The list, in the order of the library.
 * @param placeOf - Gives the place of an entry in the resume, when it has one.
 * @returns The list in the order of the resume.
 */
export const inOrder = <Entry>(
  entries: readonly Entry[],
  placeOf: (entry: Entry) => number | null | undefined,
): readonly Entry[] => {
  const placed = entries.map((entry) => ({ entry, place: placeOf(entry) ?? Number.MAX_VALUE }));
  return placed.toSorted((first, second) => first.place - second.place).map(({ entry }) => entry);
};
