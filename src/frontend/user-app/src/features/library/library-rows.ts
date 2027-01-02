import type { LibraryResponseDto } from "@/api";
import { libraryKinds } from "./library-kinds";
import type { KindPlace } from "./library-kinds";
import type { ItemPlace, LibraryItemKind, LibraryPlace } from "./use-library-focus";

const places: Readonly<Partial<Record<LibraryItemKind, KindPlace>>> = libraryKinds;

const headingOf = ({ kind, id }: ItemPlace): LibraryPlace => ({ spot: "heading", kind, id });

/**
 * Lists the headings a stored item stands under, the nearest one first: the one of its list, and then those of what
 * the list stands under, as the table of the kinds names it.
 *
 * @returns The headings, or nothing when the library does not hold the item.
 */
const headingsOver = (library: LibraryResponseDto, { kind, id }: ItemPlace): readonly LibraryPlace[] | undefined => {
  const { parent, listsOf } = places[kind] ?? {};
  const list = listsOf?.(library).find(({ items }) => items.some((item) => item.id === id));
  if (list === undefined || parent === undefined) {
    return list && [headingOf({ kind })];
  }
  const owner = { kind: parent, id: list.parentId };
  return [headingOf(owner), ...(headingsOver(library, owner) ?? [])];
};

/**
 * Names the stored item a place is about: the item itself, or for a new item the one it belongs to, when it belongs to
 * one.
 */
const itemOf = ({ spot, kind, id }: LibraryPlace): ItemPlace | undefined => {
  const parent = places[kind]?.parent;
  return spot === "add" ? parent && { kind: parent, id } : { kind, id };
};

/**
 * Tells whether a library holds what a place is about. A place the page has once is always there.
 *
 * @param library - The library.
 * @param place - The place of an item, or of a new item by what it belongs to.
 * @returns Whether it is there.
 */
export const isIn = (library: LibraryResponseDto, place: LibraryPlace): boolean => {
  const item = itemOf(place);
  return place.id === undefined || (item !== undefined && headingsOver(library, item) !== undefined);
};

/**
 * Lists the headings that can take focus after something has left the page: the one of its list, and then the ones
 * around it, the nearest first. A list under an item has the name of that item as its heading. A new item that belongs
 * to no other one has the heading of its list.
 *
 * @param before - The library that still holds the item and what is around it.
 * @param part - The item, or a new item by what it belongs to.
 * @returns The headings.
 */
export const headingsAround = (before: LibraryResponseDto, part: LibraryPlace): readonly LibraryPlace[] => {
  if (part.spot === "add" && part.id === undefined) {
    return [headingOf({ kind: part.kind })];
  }
  const item = itemOf(part);
  const over = item && headingsOver(before, item);
  if (item === undefined || over === undefined) {
    return [];
  }
  return part.spot === "add" ? [headingOf(item), ...over] : over;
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
