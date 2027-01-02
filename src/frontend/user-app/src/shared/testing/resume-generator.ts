import { mockEmptyLibrary } from "@/api";
import type {
  FixedSectionName,
  LibraryInput,
  LibraryItem,
  ResumeInput,
  ResumeItemInput,
  ResumeSectionInput,
} from "@/shared/resume";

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

/**
 * A library with a resume over it, both frozen in every depth.
 */
export interface GeneratedCase {
  readonly library: LibraryInput;
  readonly resume: ResumeInput;

  /** The same resume with its rows in another order. */
  readonly shuffled: ResumeInput;
}

/**
 * The moments of generated items: before the resume, with it, and after it.
 */
const moments = [
  "2026-11-03T09:15:00+00:00",
  "2027-01-01T23:59:59.9999999+00:00",
  resumeMoment,
  "2027-01-02T08:30:00.0000001+00:00",
  "2027-02-01T00:00:00+00:00",
];

const fixedSectionNames: readonly FixedSectionName[] = [
  "Summaries",
  "WorkExperience",
  "Education",
  "Skills",
  "Languages",
  "Projects",
  "Certifications",
];

/**
 * A linear generator: the same seed always gives the same row of numbers, in every browser.
 */
const numbersFrom = (seed: number) => {
  let state = seed;
  const next = (): number => {
    state = (state * 48_271) % 2_147_483_647;
    return state / 2_147_483_647;
  };
  next();
  next();
  const below = (count: number): number => Math.floor(next() * count);
  const isLucky = (chance: number): boolean => next() < chance;
  const shuffled = <Entry>(entries: readonly Entry[]): readonly Entry[] =>
    entries
      .map((entry) => ({ entry, at: next() }))
      .toSorted((first, second) => first.at - second.at)
      .map(({ entry }) => entry);
  return { below, isLucky, shuffled };
};

type Numbers = ReturnType<typeof numbersFrom>;

const generatedLibrary = ({ below }: Numbers): LibraryInput => {
  let made = 0;
  const some = <Item>(most: number, make: (items: ReturnType<typeof libraryItems>, id: string) => Item) =>
    Array.from({ length: below(most + 1) }, () => {
      made += 1;
      return make(libraryItems(moments[below(moments.length)]), `item ${String(made)}`);
    });
  return libraryOf({
    profile: { fullName: "Iris Falk" },
    contacts: some(3, ({ contact }, id) => contact(id)),
    summaries: some(3, ({ summary }, id) => summary(id)),
    jobs: some(3, ({ job }, id) =>
      job(id, ...some(2, ({ role }, roleId) => role(roleId, ...some(3, ({ bullet }, bulletId) => bullet(bulletId))))),
    ),
    education: some(2, ({ education }, id) => education(id)),
    skillGroups: some(2, ({ skillGroup }, id) => skillGroup(id, ...some(3, ({ skill }, skillId) => skill(skillId)))),
    spokenLanguages: some(2, ({ language }, id) => language(id)),
    projects: some(3, ({ project }, id) => project(id)),
    certifications: some(2, ({ certification }, id) => certification(id)),
    customSections: some(3, ({ ownSection }, id) =>
      ownSection(id, ...some(2, ({ ownItem }, itemId) => ownItem(itemId))),
    ),
  });
};

/**
 * Gives every list of a library whose order is an order of items, so all but the one of the own sections.
 */
const listsIn = (library: LibraryInput): readonly (readonly LibraryItem[])[] => [
  library.contacts,
  library.summaries,
  library.jobs,
  ...library.jobs.map(({ roles }) => roles),
  ...library.jobs.flatMap(({ roles }) => roles.map(({ bullets }) => bullets)),
  library.education,
  library.skillGroups,
  ...library.skillGroups.map(({ skills }) => skills),
  library.spokenLanguages,
  library.projects,
  library.certifications,
  ...library.customSections.map(({ items }) => items),
];

/**
 * Gives some entries a place: in a third of the cases none, else most of them, in any order.
 */
const placesFor = <Entry>(
  { isLucky, shuffled }: Numbers,
  entries: readonly Entry[],
): readonly { readonly entry: Entry; readonly place: { readonly position?: number } }[] => {
  const hasOrder = isLucky(0.67);
  return shuffled(entries).map((entry, at) => ({ entry, place: hasOrder && isLucky(0.9) ? { position: at + 1 } : {} }));
};

const generatedResume = (numbers: Numbers, library: LibraryInput): ResumeInput => {
  const { isLucky, shuffled } = numbers;
  const sections = placesFor(numbers, [...fixedSectionNames, "Hobbies", ...library.customSections]);
  const items = [...listsIn(library), [{ id: "gone" }]].flatMap((list) => placesFor(numbers, list));
  const ownSections = sections.flatMap(({ entry, place }) => (typeof entry === "string" ? [] : [{ entry, place }]));
  const rows = [...items, ...ownSections].map(({ entry, place }) => ({
    itemId: entry.id,
    ...place,
    ...(isLucky(0.85) ? { isShown: isLucky(0.8) } : {}),
  }));
  return resumeOf(
    shuffled(rows.filter((row) => "position" in row || "isShown" in row)),
    sections.flatMap(({ entry, place }) => (typeof entry === "string" ? [{ section: entry, ...place }] : [])),
  );
};

const frozen = <Value>(value: Value): Value => {
  if (typeof value === "object" && value !== null) {
    Object.values(value).forEach(frozen);
    Object.freeze(value);
  }
  return value;
};

/**
 * For component tests only. Makes a small library of any shape and a resume with ticks, places, items it says nothing
 * about and names that the library does not know.
 *
 * @param seed - A whole number from 1 on. The same one always gives the same case.
 * @returns The case.
 */
export const generatedCase = (seed: number): GeneratedCase => {
  const numbers = numbersFrom(seed);
  const library = generatedLibrary(numbers);
  const resume = generatedResume(numbers, library);
  const { items, sections } = resume;
  const shuffled = { ...resume, items: numbers.shuffled(items), sections: numbers.shuffled(sections) };
  return frozen({ library, resume, shuffled });
};
