import type { LibraryResponseDto } from "@/api";
import type { LibraryPage } from "./use-item-save";
import { useLibraryFocus } from "./use-library-focus";
import { useOpenPart } from "./use-open-part";

/**
 * Builds what every part of the library page works with, from the library that was read. What is open on the page is
 * kept here, so it leaves with the library.
 *
 * @param library - The library that was read last.
 * @param announce - Puts a text into the announcement region.
 * @returns The page for its parts.
 */
export const useLibraryPage = (library: LibraryResponseDto, announce: LibraryPage["announce"]): LibraryPage => {
  const openPart = useOpenPart();
  const focus = useLibraryFocus();

  return { library, openPart, focus, announce };
};
