import { mockEmptyLibrary } from "@/api";
import type { LibraryInput, ResumeInput, ResumeItemInput, ResumeSectionInput } from "@/shared/resume";

/**
 * The moment at which a resume of {@link resumeOf} was made.
 */
const resumeMoment = "2027-01-02T08:30:00+00:00";

/**
 * For component tests only. Gives one function for each kind of item, which makes an item with an id and with the
 * items under it. Their texts hold the id, so a result can be read.
 *
 * @param createdAt - The moment at which the items were made; a day before the resume of {@link resumeOf} when it is
 * not given.
 * @returns The functions, by the names of the kinds.
 */
export const libraryItems = (createdAt = "2027-01-01T08:30:00+00:00") => {
  const named = (id: string) => ({ id, createdAt, name: `The ${id}` });
  const titled = (id: string) => ({ id, createdAt, title: `The ${id}` });
  const text = (id: string) => ({ id, createdAt, runs: [{ text: `The ${id}`, bold: false }] });
  return {
    contact: (id: string) => ({ id, createdAt, type: "Email", value: `${id}@example.test` }),
    summary: text,
    job: (id: string, ...roles: LibraryInput["jobs"][number]["roles"]) => ({
      id,
      createdAt,
      company: `The ${id}`,
      roles,
    }),
    role: (id: string, ...bullets: readonly ReturnType<typeof text>[]) => ({
      ...titled(id),
      start: "2020-01",
      bullets,
    }),
    bullet: text,
    education: (id: string) => ({ id, createdAt, qualification: `The ${id}`, institution: "Example Academy" }),
    skillGroup: (id: string, ...skills: readonly ReturnType<typeof named>[]) => ({ ...named(id), skills }),
    skill: named,
    language: (id: string) => ({ ...named(id), level: "B2" }),
    project: named,
    certification: named,
    ownSection: (id: string, ...items: readonly ReturnType<typeof titled>[]) => ({ ...titled(id), items }),
    ownItem: titled,
  };
};

/**
 * For component tests only. Makes a library that holds the given lists and nothing else.
 *
 * @param lists - The lists that are not empty.
 * @returns The library.
 */
export const libraryOf = (lists: Partial<LibraryInput>): LibraryInput => ({ ...mockEmptyLibrary, ...lists });

/**
 * For component tests only. Makes a stored resume.
 *
 * @param items - What it says about items.
 * @param sections - The places of the fixed sections.
 * @returns The resume.
 */
export const resumeOf = (
  items: readonly ResumeItemInput[] = [],
  sections: readonly ResumeSectionInput[] = [],
): ResumeInput => ({ createdAt: resumeMoment, items, sections });

/**
 * For component tests only. Makes the rows of items that are ticked and have no place.
 *
 * @param itemIds - The items.
 * @returns The rows.
 */
export const ticked = (...itemIds: readonly string[]): readonly ResumeItemInput[] =>
  itemIds.map((itemId) => ({ itemId, isShown: true }));
