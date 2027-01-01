import { useState } from "react";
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
  if (part?.spot === "delete" && !isIn(library, part)) {
    openPart.close();
  }
  const moves = useListMoves({ library, shown, isPartGone, openPart, focus, announce });

  return { library: shown, isPartGone, openPart, focus, moves, announce, onSavedNotRead };
};
