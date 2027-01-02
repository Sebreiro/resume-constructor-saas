import type { ResumeChange, ResumeInput, ResumeItemInput, ResumeSectionInput } from "./resume-types";

/**
 * Writes words into the rows: a row that is there keeps its place and its other members, and a name without a row gets
 * one at the end.
 */
const withWords = <Row extends object>(
  rows: readonly Row[],
  words: readonly Row[],
  nameOf: (row: Row) => string,
): readonly Row[] => {
  const wordOn = new Map(words.map((word) => [nameOf(word), word]));
  const held = new Set(rows.map(nameOf));
  return [
    ...rows.map((row) => ({ ...row, ...wordOn.get(nameOf(row)) })),
    ...words.filter((word) => !held.has(nameOf(word))),
  ];
};

const withItems = (rows: readonly ResumeItemInput[], words: readonly ResumeItemInput[]): readonly ResumeItemInput[] =>
  withWords(rows, words, ({ itemId }) => itemId);

const withSections = (
  rows: readonly ResumeSectionInput[],
  words: readonly ResumeSectionInput[],
): readonly ResumeSectionInput[] => withWords(rows, words, ({ section }) => section);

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
  switch (change.kind) {
    case "shown": {
      const { isShown, itemIds } = change;
      const named = itemIds.map((itemId) => ({ itemId, isShown }));
      return { ...resume, items: withItems(resume.items, named) };
    }
    case "itemOrder": {
      const named = change.itemIds.map((itemId, at) => ({ itemId, position: at + 1 }));
      return { ...resume, items: withItems(resume.items, named) };
    }
    case "sectionOrder": {
      const placed = change.sections.map((place, at) => ({ ...place, position: at + 1 }));
      return {
        ...resume,
        items: withItems(
          resume.items,
          placed.filter((place) => "itemId" in place),
        ),
        sections: withSections(
          resume.sections,
          placed.filter((place) => "section" in place),
        ),
      };
    }
  }
};
