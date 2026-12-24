import { searchName } from "../../features/search";
import { searchTitle } from "@/features/search";
import type { SearchName } from "@/features/search";

export { searchName as searchNameAgain } from "../../features/search";

/**
 * The search names this file reads, through imports the layer rule forbids.
 */
export const searchNames: readonly SearchName[] = [searchName, searchTitle];

/**
 * Loads the search name lazily, which the layer rule forbids too.
 *
 * @returns The search name.
 */
export const loadSearchName = async (): Promise<SearchName> =>
  (await import("@/features/search")).searchName;
