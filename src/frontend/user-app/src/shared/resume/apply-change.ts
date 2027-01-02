import type { ResumeChange, ResumeInput, ResumeItemInput } from "./resume-types";

/**
 * Writes the named items into the rows: a row that is there keeps its other members, and an item without one gets it.
 */
const withItems = (rows: readonly ResumeItemInput[], named: readonly ResumeItemInput[]): readonly ResumeItemInput[] => {
  const wordOn = new Map(named.map((word) => [word.itemId, word]));
  const held = new Set(rows.map(({ itemId }) => itemId));
  return [
    ...rows.map((row) => ({ ...row, ...wordOn.get(row.itemId) })),
    ...named.filter(({ itemId }) => !held.has(itemId)),
  ];
};

/**
 * Applies a change to a stored resume, as the server does when it stores the change. So the page shows a press before
 * the answer comes. A change that is applied twice gives the same resume as once.
 *
 * @typeParam Resume - The form of the resume at the caller. Every member that a change does not touch stays.
 * @param resume - The stored resume. It is not changed.
 * @param change - The change.
 * @returns The resume with the change, also with the rows of items that the library does not hold any more.
 */
export const applyChange = <Resume extends ResumeInput>(resume: Resume, change: ResumeChange): Resume => {
  if (change.kind !== "shown") {
    return resume;
  }
  const { isShown, itemIds } = change;
  return {
    ...resume,
    items: withItems(
      resume.items,
      itemIds.map((itemId) => ({ itemId, isShown })),
    ),
  };
};
