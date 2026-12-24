import { historyName } from "../history";
import { historyTitle } from "@/features/history";
import type { HistoryName } from "@/features/history";

export { historyName as historyNameAgain } from "../history";

/**
 * The history names this file reads, through imports the layer rule forbids.
 */
export const historyNames: readonly HistoryName[] = [historyName, historyTitle];

/**
 * Loads the history name lazily, which the layer rule forbids too.
 *
 * @returns The history name.
 */
export const loadHistoryName = async (): Promise<HistoryName> =>
  (await import("@/features/history")).historyName;
