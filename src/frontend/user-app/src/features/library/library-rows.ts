import type { LibraryResponseDto } from "@/api";
import type { LibraryItemKind, LibraryPlace } from "./use-library-focus";

/**
 * A stored item that has an id.
 */
interface LibraryRow {
  /** Its kind. */
  readonly kind: LibraryItemKind;

  /** Its id. */
  readonly id: string;

  /** The headings it stands under, the nearest one first. */
  readonly around: readonly LibraryPlace[];
}

const headingOf = (kind: LibraryItemKind, id?: string): LibraryPlace => ({ spot: "heading", kind, id });

const rowsOf = ({ contacts, jobs }: LibraryResponseDto): readonly LibraryRow[] => [
  ...contacts.map(({ id }): LibraryRow => ({ kind: "contact", id, around: [headingOf("contact")] })),
  ...jobs.flatMap((job): readonly LibraryRow[] => {
    const inWork = [headingOf("job")];
    const inJob = [headingOf("job", job.id), ...inWork];
    return [
      { kind: "job", id: job.id, around: inWork },
      ...job.roles.flatMap((role): readonly LibraryRow[] => {
        const inRole = [headingOf("role", role.id), ...inJob];
        return [
          { kind: "role", id: role.id, around: inJob },
          ...role.bullets.map(({ id }): LibraryRow => ({ kind: "bullet", id, around: inRole })),
        ];
      }),
    ];
  }),
];

/**
 * What a new item of a kind belongs to.
 */
const parentKinds: Readonly<Partial<Record<LibraryItemKind, LibraryItemKind>>> = { role: "job", bullet: "role" };

/**
 * Finds the stored item a place is about: the item itself, or for a new item the job or the role it belongs to.
 */
const rowAt = (library: LibraryResponseDto, { spot, kind, id }: LibraryPlace): LibraryRow | undefined => {
  const rowKind = spot === "add" ? parentKinds[kind] : kind;
  return rowsOf(library).find((row) => row.kind === rowKind && row.id === id);
};

/**
 * Tells whether a library holds what a place is about. A place the page has once is always there.
 *
 * @param library - The library.
 * @param place - The place of an item, or of a new item by what it belongs to.
 * @returns Whether it is there.
 */
export const isIn = (library: LibraryResponseDto, place: LibraryPlace): boolean =>
  place.id === undefined || rowAt(library, place) !== undefined;

/**
 * Lists the headings that can take focus after something has left the page: the one of its list, and then the ones
 * around it, the nearest first. The list of the roles of a job has the company as its heading, and the list of the
 * bullets of a role has the title of the role. A new item that belongs to no other one has the heading of its list.
 *
 * @param before - The library that still holds the item and what is around it.
 * @param part - The item, or a new item by what it belongs to.
 * @returns The headings.
 */
export const headingsAround = (before: LibraryResponseDto, part: LibraryPlace): readonly LibraryPlace[] => {
  if (part.spot === "add" && part.id === undefined) {
    return [headingOf(part.kind)];
  }
  const row = rowAt(before, part);
  const own = part.spot === "add" && row !== undefined ? [headingOf(row.kind, row.id)] : [];
  return [...own, ...(row?.around ?? [])];
};

/**
 * Names the first of the {@link headingsAround} that is still there.
 *
 * @param before - The library that still holds the item and what is around it.
 * @param now - The library the page shows next.
 * @param part - The item, or a new item by what it belongs to.
 * @returns The heading.
 */
export const headingNear = (before: LibraryResponseDto, now: LibraryResponseDto, part: LibraryPlace): LibraryPlace =>
  headingsAround(before, part).find((place) => isIn(now, place)) ?? part;
