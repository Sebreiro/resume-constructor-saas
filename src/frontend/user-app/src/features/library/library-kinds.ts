import type { LibraryResponseDto } from "@/api";
import type { LibraryItemKind } from "./use-library-focus";

/**
 * A kind whose items have an id. The profile has none, because a library has one at most.
 */
export type ListedKind = Exclude<LibraryItemKind, "profile">;

/**
 * One list of a library: the items of one kind that stand under the same item.
 *
 * @typeParam Item - A stored item of the kind.
 */
export interface ItemList<Item> {
  /** The id of the item the list stands under; nothing for the one list a kind has on the page. */
  readonly parentId: string | undefined;

  /** The items, in the order of the user. */
  readonly items: readonly Item[];
}

/**
 * Where the items of a kind stand in a library.
 *
 * @typeParam Item - A stored item of the kind.
 */
export interface KindPlace<Item extends { readonly id: string } = { readonly id: string }> {
  /** The kind of the item each list stands under; nothing for a kind with one list on the page. */
  readonly parent: ListedKind | undefined;

  /** Gives every list of the kind in a library. */
  readonly listsOf: (library: LibraryResponseDto) => readonly ItemList<Item>[];
}

/**
 * The table of the kinds: what each stands under and where its items are. Everything that looks for an item in a
 * library reads it here, so a kind without an entry does not compile.
 */
export const libraryKinds = {
  contact: {
    parent: undefined,
    listsOf: ({ contacts }) => [{ parentId: undefined, items: contacts }],
  },
  job: {
    parent: undefined,
    listsOf: ({ jobs }) => [{ parentId: undefined, items: jobs }],
  },
  role: {
    parent: "job",
    listsOf: ({ jobs }) => jobs.map(({ id, roles }) => ({ parentId: id, items: roles })),
  },
  bullet: {
    parent: "role",
    listsOf: ({ jobs }) =>
      jobs.flatMap(({ roles }) => roles.map(({ id, bullets }) => ({ parentId: id, items: bullets }))),
  },
  summary: {
    parent: undefined,
    listsOf: ({ summaries }) => [{ parentId: undefined, items: summaries }],
  },
  education: {
    parent: undefined,
    listsOf: ({ education }) => [{ parentId: undefined, items: education }],
  },
  skillGroup: {
    parent: undefined,
    listsOf: ({ skillGroups }) => [{ parentId: undefined, items: skillGroups }],
  },
  skill: {
    parent: "skillGroup",
    listsOf: ({ skillGroups }) => skillGroups.map(({ id, skills }) => ({ parentId: id, items: skills })),
  },
  language: {
    parent: undefined,
    listsOf: ({ spokenLanguages }) => [{ parentId: undefined, items: spokenLanguages }],
  },
  project: {
    parent: undefined,
    listsOf: ({ projects }) => [{ parentId: undefined, items: projects }],
  },
  certification: {
    parent: undefined,
    listsOf: ({ certifications }) => [{ parentId: undefined, items: certifications }],
  },
  ownSection: {
    parent: undefined,
    listsOf: ({ customSections }) => [{ parentId: undefined, items: customSections }],
  },
  ownItem: {
    parent: "ownSection",
    listsOf: ({ customSections }) => customSections.map(({ id, items }) => ({ parentId: id, items })),
  },
} as const satisfies Readonly<Record<ListedKind, KindPlace>>;
