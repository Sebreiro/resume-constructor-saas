import { useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { libraryQueryOptions } from "@/api";
import type { LibraryResponseDto } from "@/api";
import type { LibraryPage } from "./use-item-save";
import { isIn } from "./library-rows";
import { useLibraryFocus } from "./use-library-focus";
import { useListMoves } from "./use-list-moves";
import { useOpenPart } from "./use-open-part";

/**
 * Builds what every part of the library page works with, from the library that was read. What is open on the page is
 * kept here, so it leaves with the library.
 *
 * A library that no longer holds the item of the open form, or the job or the role its new item belongs to, is not
 * shown while that form is open: the page keeps the last one that held it, so the form keeps its place, and the form is
 * told. A question before a delete holds nothing back: it closes with the item it is about.
 *
 * The cache is asked for the library at each drawing, because a part of the page that draws itself again after a read
 * can come before the page is told of that read. So the end of a change and the library after it are one step.
 *
 * The form of an item stands in the place of its text. When the page cannot show the item that was just made, because
 * it was deleted elsewhere by then, the form stays where it was opened.
 *
 * @param drawn - The library the page was drawn with.
 * @param answers - The two functions that take what a change of the library ended with.
 * @returns The page for its parts.
 */
export const useLibraryPage = (
  drawn: LibraryResponseDto,
  { announce, onSavedNotRead }: Pick<LibraryPage, "announce" | "onSavedNotRead">,
): LibraryPage => {
  const queryClient = useQueryClient();
  const read = queryClient.getQueryData(libraryQueryOptions().queryKey);
  const library = read?.libraryId === drawn.libraryId ? read : drawn;
  const openPart = useOpenPart();
  const focus = useLibraryFocus();
  const [last, setLast] = useState(library);
  const { part } = openPart;
  const form = part?.spot === "delete" ? undefined : part;
  const isPartGone = form !== undefined && !isIn(library, form);
  const shown = isPartGone ? last : library;
  const formAt = form !== undefined && !isIn(shown, form) ? openPart.opened : form;

  if (shown !== last) {
    setLast(shown);
  }
  if (part?.spot === "delete" && !isIn(library, part)) {
    openPart.close();
  }
  const moves = useListMoves({ library, shown, isPartGone, openPart, focus, announce });

  return { library: shown, isPartGone, openPart, formAt, focus, moves, announce, onSavedNotRead };
};
