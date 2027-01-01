import { useState } from "react";
import type { LibraryResponseDto } from "@/api";
import type { LibraryPage } from "./use-item-save";
import { useLibraryFocus } from "./use-library-focus";
import type { LibraryItemKind, LibraryPlace } from "./use-library-focus";
import { useOpenPart } from "./use-open-part";
import type { OpenPart } from "./use-open-part";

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

const isIn = (library: LibraryResponseDto, place: LibraryPlace): boolean =>
  place.id === undefined || rowAt(library, place) !== undefined;

/**
 * Names the heading that takes focus after something has left the page: the one of its list, and when that is gone too,
 * the nearest one around it that is still there. The list of the roles of a job has the company as its heading, and the
 * list of the bullets of a role has the title of the role.
 *
 * @param before - The library that still holds the item and what is around it.
 * @param now - The library the page shows next.
 * @param part - What was open: the item, or a new item by what it belongs to.
 * @returns The heading.
 */
export const headingNear = (before: LibraryResponseDto, now: LibraryResponseDto, part: OpenPart): LibraryPlace => {
  const row = rowAt(before, part);
  const own = part.spot === "add" && row !== undefined ? [headingOf(row.kind, row.id)] : [];
  return [...own, ...(row?.around ?? [])].find((place) => isIn(now, place)) ?? part;
};

/**
 * Builds what every part of the library page works with, from the library that was read. What is open on the page is
 * kept here, so it leaves with the library.
 *
 * A library that no longer holds the item of the open form, or the job or the role its new item belongs to, is not
 * shown while that form is open: the page keeps the last one that held it, so the form keeps its place, and the form is
 * told. A question before a delete holds nothing back.
 *
 * @param library - The library that was read last.
 * @param answers - The two functions that take what a change of the library ended with.
 * @returns The page for its parts.
 */
export const useLibraryPage = (
  library: LibraryResponseDto,
  { announce, onSavedNotRead }: Pick<LibraryPage, "announce" | "onSavedNotRead">,
): LibraryPage => {
  const openPart = useOpenPart();
  const focus = useLibraryFocus();
  const [last, setLast] = useState(library);
  const { part } = openPart;
  const isPartGone = part !== undefined && part.spot !== "delete" && !isIn(library, part);
  const shown = isPartGone ? last : library;

  if (shown !== last) {
    setLast(shown);
  }
  return { library: shown, isPartGone, openPart, focus, announce, onSavedNotRead };
};
