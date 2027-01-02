import type {
  FixedSectionName,
  ItemKind,
  KindedItem,
  LibraryInput,
  LibraryItems,
  ResumeInput,
  ResumeItemInput,
  SectionPlace,
} from "./resume-types";

/**
 * An item of the library with its kind and its surroundings.
 */
export type IndexedItem = KindedItem & {
  /** The item and its kind without its surroundings. */
  readonly kinded: KindedItem;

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

/**
 * Everything that a resume says, ready to be looked up.
 */
export interface ResumeWords {
  /** The moment at which the resume was made. */
  readonly createdAt: string;
  readonly rows: ItemRows;

  /** The places of the fixed sections, by their names. */
  readonly places: ReadonlyMap<string, number | null | undefined>;
}

/**
 * A section with its items. An own section is an item of the library as well.
 */
export type IndexedSection =
  | {
      readonly place: { readonly section: FixedSectionName };
      readonly own: undefined;
      readonly items: readonly IndexedItem[];
    }
  | { readonly place: { readonly itemId: string }; readonly own: IndexedItem; readonly items: readonly IndexedItem[] };

/**
 * Reads the rows of a resume once. Their order means nothing.
 *
 * @param resume - The stored resume.
 * @returns What it says.
 */
export const wordsOf = ({ createdAt, items, sections }: ResumeInput): ResumeWords => ({
  createdAt,
  rows: new Map(items.map((row) => [row.itemId, row])),
  places: new Map(sections.map(({ section, position }) => [section, position])),
});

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
      const indexed: IndexedItem = { ...kinded, kinded, parent, list, children };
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

/**
 * Tells whether a resume has a word on the tick of an item: the user put it in or left it out. A place is none.
 *
 * @param rows - What the resume says about the items.
 * @param indexed - The item.
 * @returns Whether there is a word.
 */
export const hasWord = (rows: ItemRows, { item }: IndexedItem): boolean =>
  typeof rows.get(item.id)?.isShown === "boolean";

/**
 * Tells whether an item itself is ticked, whatever it stands under.
 *
 * @param rows - What the resume says about the items.
 * @param indexed - The item.
 * @returns Whether the user put it in.
 */
export const isTicked = (rows: ItemRows, { item }: IndexedItem): boolean => rows.get(item.id)?.isShown === true;

const isTickedToTheTop = (rows: ItemRows, indexed: IndexedItem): boolean =>
  isTicked(rows, indexed) && (indexed.parent === undefined || isTickedToTheTop(rows, indexed.parent));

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
 * Tells whether a resume shows a section: something in it is shown.
 *
 * @param rows - What the resume says about the items.
 * @param section - The section.
 * @returns Whether the section is in the resume.
 */
export const isSectionShown = (rows: ItemRows, { items }: IndexedSection): boolean =>
  items.some((indexed) => isShown(rows, indexed));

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

/**
 * Puts items of one list into the order of a resume.
 *
 * @param rows - What the resume says about the items.
 * @param items - The items, in the order of the library.
 * @returns The items in the order of the resume, also the ones it does not show.
 */
export const itemsInOrder = (rows: ItemRows, items: readonly IndexedItem[]): readonly IndexedItem[] =>
  inOrder(items, ({ item }) => rows.get(item.id)?.position);

/**
 * Gives the place of a section among all sections. Fixed and own sections count in one sequence.
 *
 * @param words - What the resume says.
 * @param section - The section.
 * @returns Its place, when it has one.
 */
export const placeOfSection = ({ rows, places }: ResumeWords, section: SectionPlace): number | null | undefined =>
  "itemId" in section ? rows.get(section.itemId)?.position : places.get(section.section);

/**
 * The fixed sections in the order of the library page, each with the kind of its items.
 */
const fixedSections: readonly { readonly section: FixedSectionName; readonly kind: ItemKind }[] = [
  { section: "Summaries", kind: "summary" },
  { section: "WorkExperience", kind: "job" },
  { section: "Education", kind: "education" },
  { section: "Skills", kind: "skillGroup" },
  { section: "Languages", kind: "language" },
  { section: "Projects", kind: "project" },
  { section: "Certifications", kind: "certification" },
];

/**
 * Gives the items of a kind that stands under no other.
 *
 * @param index - The library.
 * @param kind - The kind.
 * @returns The items, in the order of the library.
 */
export const topItems = (index: LibraryIndex, kind: ItemKind): readonly IndexedItem[] =>
  [...index.values()].filter((indexed) => indexed.kind === kind && indexed.parent === undefined);

/**
 * Gives every section in the order of a resume: the seven fixed ones, also without an item, and every own one.
 *
 * @param index - The library.
 * @param words - What the resume says.
 * @returns The sections with their items, which are in the order of the library.
 */
export const sectionsInOrder = (index: LibraryIndex, words: ResumeWords): readonly IndexedSection[] => {
  const fixed = fixedSections.map(({ section, kind }) => ({
    place: { section },
    own: undefined,
    items: topItems(index, kind),
  }));
  const own = topItems(index, "ownSection").map((indexed) => ({
    place: { itemId: indexed.item.id },
    own: indexed,
    items: indexed.children,
  }));
  return inOrder<IndexedSection>([...fixed, ...own], ({ place }) => placeOfSection(words, place));
};
