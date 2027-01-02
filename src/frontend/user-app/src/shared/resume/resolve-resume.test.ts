import { expect, test } from "vitest";
import { fullResolvedResume, fullResume, resumeLibrary } from "@/shared/testing";
import { indexOfLibrary, isShown, itemsUnder } from "./library-index";
import { resolveResume } from "./resolve-resume";
import type {
  LibraryInput,
  ResolvedResume,
  ResumeInput,
  ResumeItemInput,
  ResumeSectionInput,
  SectionPlace,
} from "./resume-types";

const createdAt = "2027-01-02T08:30:00+00:00";

const textOf = (text: string) => [{ text, bold: false }];

const named = (id: string) => ({ id, createdAt, name: `The ${id}` });

const titled = (id: string) => ({ id, createdAt, title: `The ${id}` });

const summary = (id: string) => ({ id, createdAt, runs: textOf(`The ${id}`) });

const bullet = (id: string) => ({ id, createdAt, runs: textOf(`The ${id}`) });

const role = (id: string, ...bullets: readonly string[]) => ({
  ...titled(id),
  start: "2020-01",
  bullets: bullets.map(bullet),
});

const contact = (id: string) => ({ id, createdAt, type: "Email", value: `${id}@example.test` });

const job = { id: "job", createdAt, company: "Example Mills", roles: [role("role", "bullet"), role("other role")] };

/**
 * A library with short ids: one item or more of each kind.
 */
const library: LibraryInput = {
  profile: { fullName: "Iris Falk", location: "Malmo" },
  contacts: [contact("first contact"), contact("second contact")],
  summaries: [summary("first summary"), summary("second summary"), summary("third summary")],
  jobs: [job],
  education: [{ id: "education", createdAt, qualification: "Diploma", institution: "Example Academy" }],
  skillGroups: [{ ...named("group"), skills: [named("skill"), named("other skill")] }],
  spokenLanguages: [{ ...named("language"), level: "B2" }],
  projects: [named("project")],
  certifications: [named("certification")],
  customSections: [
    { ...titled("first own section"), items: [titled("first own item")] },
    { ...titled("second own section"), items: [titled("second own item")] },
  ],
};

const resumeOf = (items: readonly ResumeItemInput[], sections: readonly ResumeSectionInput[] = []): ResumeInput => ({
  createdAt,
  items,
  sections,
});

const ticked = (...itemIds: readonly string[]): readonly ResumeItemInput[] =>
  itemIds.map((itemId) => ({ itemId, isShown: true }));

const placed = (...itemIds: readonly string[]): readonly ResumeItemInput[] =>
  itemIds.map((itemId, index) => ({ itemId, isShown: true, position: index + 1 }));

const everyId = [...indexOfLibrary(library).keys()];

/**
 * Ticks everything in the library but the rows that are given, which stand for themselves.
 */
const everythingBut = (...rows: readonly ResumeItemInput[]): readonly ResumeItemInput[] => [
  ...ticked(...everyId.filter((id) => !rows.some(({ itemId }) => itemId === id))),
  ...rows,
];

const sectionsOf = (...given: Parameters<typeof resumeOf>) => resolveResume(library, resumeOf(...given)).sections;

const idsIn = (items: readonly { readonly id: string }[]): readonly string[] => items.map(({ id }) => id);

const idsInSection = (kind: string, resolved: ResolvedResume): readonly string[] =>
  resolved.sections.filter((section) => section.kind === kind).flatMap(({ items }) => idsIn(items));

const placesIn = ({ sections }: ResolvedResume): readonly string[] =>
  sections.map((section) => (section.kind === "Own" ? section.id : section.kind));

const inOrderOf = (...places: readonly SectionPlace[]) => ({
  items: places.flatMap((place, index) =>
    "itemId" in place ? [{ ...place, isShown: true, position: index + 1 }] : [],
  ),
  sections: places.flatMap((place, index) => ("section" in place ? [{ ...place, position: index + 1 }] : [])),
});

/**
 * Walks a value and gives it with everything in it, at every depth.
 */
const everythingIn = (value: unknown): readonly unknown[] =>
  typeof value === "object" && value !== null ? [value, ...Object.values(value).flatMap(everythingIn)] : [value];

const frozen = <Value>(value: Value): Value => {
  for (const part of everythingIn(value)) {
    Object.freeze(part);
  }
  return value;
};

test("R-01 a resume that says nothing shows the name and the location only", () => {
  expect(resolveResume(library, resumeOf([]))).toStrictEqual({
    format: 1,
    head: { name: "Iris Falk", location: "Malmo", contacts: [] },
    sections: [],
  });
});

test("R-02 an item is shown when it is ticked and every item it stands under is ticked", () => {
  expect(sectionsOf(ticked("job", "role", "bullet"))).toStrictEqual([
    {
      kind: "WorkExperience",
      items: [
        {
          id: "job",
          company: "Example Mills",
          roles: [
            {
              id: "role",
              title: "The role",
              start: "2020-01",
              bullets: [{ id: "bullet", runs: textOf("The bullet") }],
            },
          ],
        },
      ],
    },
  ]);
});

test("R-03 a ticked item under an item that is not ticked is not shown", () => {
  const rows = new Map(ticked("role", "bullet").map((row) => [row.itemId, row]));
  const shownItems = [...indexOfLibrary(library).values()].filter((item) => isShown(rows, item));

  expect(sectionsOf(ticked("role", "bullet"))).toStrictEqual([]);
  expect(shownItems).toEqual([]);
  expect(JSON.stringify(sectionsOf(ticked("job", "other role", "bullet")))).not.toContain("The bullet");
});

test("R-04 a job without a shown role is left out", () => {
  expect(sectionsOf(ticked("job", "bullet"))).toStrictEqual([]);
});

test("R-05 a role without a shown bullet is shown", () => {
  expect(sectionsOf(ticked("job", "role"))).toMatchObject([
    { kind: "WorkExperience", items: [{ id: "job", roles: [{ id: "role", bullets: [] }] }] },
  ]);
});

test("R-06 a group of skills without a shown skill is left out", () => {
  expect(sectionsOf(ticked("group"))).toStrictEqual([]);
  expect(sectionsOf(ticked("group", "skill"))).toMatchObject([
    { kind: "Skills", items: [{ id: "group", skills: [{ id: "skill" }] }] },
  ]);
});

test("R-07 an own section without a shown item is left out", () => {
  expect(sectionsOf(ticked("first own section"))).toStrictEqual([]);
  expect(sectionsOf(ticked("first own section", "first own item"))).toStrictEqual([
    {
      kind: "Own",
      id: "first own section",
      title: "The first own section",
      items: [{ id: "first own item", title: "The first own item" }],
    },
  ]);
});

test("R-08 an item without a word on its tick is not shown, whenever it was made", () => {
  const addedLater = { ...summary("added later"), createdAt: "2027-02-01T00:00:00+00:00" };
  const longer = { ...library, summaries: [...library.summaries, addedLater] };
  const resume = resumeOf([
    { itemId: "first summary", position: 1 },
    { itemId: "second summary", isShown: null, position: null },
    { itemId: "third summary", isShown: false },
  ]);

  expect(resolveResume(longer, resume).sections).toStrictEqual([]);
});

test("R-09 every ticked summary is shown", () => {
  expect(sectionsOf(ticked("first summary", "third summary"))).toStrictEqual([
    {
      kind: "Summaries",
      items: [
        { id: "first summary", runs: textOf("The first summary") },
        { id: "third summary", runs: textOf("The third summary") },
      ],
    },
  ]);
});

test("R-10 the ticked contacts stand in the head, in the order of the resume", () => {
  const { head, sections } = resolveResume(library, resumeOf(placed("second contact", "first contact")));

  expect(head.contacts).toStrictEqual([
    { id: "second contact", type: "Email", value: "second contact@example.test" },
    { id: "first contact", type: "Email", value: "first contact@example.test" },
  ]);
  expect(sections).toStrictEqual([]);
});

test("R-11 a list without a place follows the order of the library, also when that changes", () => {
  const resume = resumeOf(ticked("third summary", "first summary", "second summary"));
  const moved = { ...library, summaries: library.summaries.toReversed() };

  expect(idsInSection("Summaries", resolveResume(library, resume))).toEqual(idsIn(library.summaries));
  expect(idsInSection("Summaries", resolveResume(moved, resume))).toEqual(idsIn(moved.summaries));
});

test("R-12 in a list with a place of its own the items with one stand first and the others after them", () => {
  const resume = resumeOf([...placed("third summary"), ...ticked("second summary", "first summary")]);

  expect(idsInSection("Summaries", resolveResume(library, resume))).toEqual([
    "third summary",
    "first summary",
    "second summary",
  ]);
});

test("R-13 an order of a list changes no other list", () => {
  const resume = resumeOf(everythingBut(...placed("other role", "role")));
  const moved = { ...library, jobs: [{ ...job, roles: job.roles.toReversed() }] };

  expect(resolveResume(library, resume)).toStrictEqual(resolveResume(moved, resumeOf(ticked(...everyId))));
});

test("R-14 sections without an order stand in the order of the library page", () => {
  expect(placesIn(resolveResume(library, resumeOf(ticked(...everyId.toReversed()))))).toEqual([
    "Summaries",
    "WorkExperience",
    "Education",
    "Skills",
    "Languages",
    "Projects",
    "Certifications",
    "first own section",
    "second own section",
  ]);
});

test("R-15 an order of the sections holds fixed and own sections side by side", () => {
  const { items, sections } = inOrderOf(
    { itemId: "second own section" },
    { section: "Certifications" },
    { section: "Skills" },
    { itemId: "first own section" },
    { section: "Projects" },
    { section: "Languages" },
    { section: "Education" },
    { section: "Summaries" },
    { section: "WorkExperience" },
  );

  expect(placesIn(resolveResume(library, resumeOf(everythingBut(...items), sections)))).toEqual([
    "second own section",
    "Certifications",
    "Skills",
    "first own section",
    "Projects",
    "Languages",
    "Education",
    "Summaries",
    "WorkExperience",
  ]);
});

test("R-16 a section without a place stands at the end of an order of the sections", () => {
  const { items, sections } = inOrderOf(
    { section: "Languages" },
    { itemId: "second own section" },
    { section: "Projects" },
  );

  expect(placesIn(resolveResume(library, resumeOf(everythingBut(...items), sections)))).toEqual([
    "Languages",
    "second own section",
    "Projects",
    "Summaries",
    "WorkExperience",
    "Education",
    "Skills",
    "Certifications",
    "first own section",
  ]);
});

test("R-17 a section without a shown item is left out, also when it has a place", () => {
  const { sections } = inOrderOf({ section: "Skills" }, { section: "Languages" });

  expect(sectionsOf(ticked("language"), sections)).toStrictEqual([
    { kind: "Languages", items: [{ id: "language", name: "The language", level: "B2" }] },
  ]);
});

test("R-18 an id or a section that the library does not know changes nothing", () => {
  const rows = placed("gone", "second summary", "first summary");
  const withoutFirst = { ...library, summaries: library.summaries.slice(1) };

  expect(sectionsOf(rows, [{ section: "Hobbies", position: 1 }])).toStrictEqual(
    sectionsOf(placed("second summary", "first summary")),
  );
  expect(idsInSection("Summaries", resolveResume(withoutFirst, resumeOf(rows)))).toEqual(["second summary"]);
});

test("R-19 an item that comes back to the library has its tick and its place again", () => {
  const resume = resumeOf(placed("third summary", "first summary", "second summary"));
  const before = resolveResume(library, resume);
  const deleted = resolveResume({ ...library, summaries: library.summaries.slice(0, 2) }, resume);
  const back = resolveResume({ ...library, summaries: library.summaries.toReversed() }, resume);

  expect(idsInSection("Summaries", deleted)).toEqual(["first summary", "second summary"]);
  expect(back).toStrictEqual(before);
});

test("R-20 an item that was edited in the library is shown with its new text", () => {
  const edited = { ...library, projects: [{ ...named("project"), name: "A better name" }] };

  expect(resolveResume(edited, resumeOf(ticked("project"))).sections).toStrictEqual([
    { kind: "Projects", items: [{ id: "project", name: "A better name" }] },
  ]);
});

test("R-21 an item that was deleted takes everything under it with it", () => {
  const withoutRole = { ...library, jobs: [{ ...job, roles: job.roles.slice(1) }] };
  const resume = resumeOf(ticked("job", "role", "bullet", "other role"));

  expect(resolveResume(withoutRole, resume).sections).toMatchObject([
    { kind: "WorkExperience", items: [{ id: "job", roles: [{ id: "other role", bullets: [] }] }] },
  ]);
  expect(resolveResume({ ...library, jobs: [] }, resume).sections).toStrictEqual([]);
});

test("R-22 the full resume shows every field that a page can print, with the id of its item", () => {
  expect(resolveResume(resumeLibrary, fullResume)).toStrictEqual(fullResolvedResume);
});

test("R-23 a value that is missing is a missing member and never null", () => {
  const withoutValues = { ...library, profile: { fullName: "Iris Falk", location: null } };

  expect(resolveResume(withoutValues, resumeOf([])).head).toStrictEqual({ name: "Iris Falk", contacts: [] });
  expect(resolveResume({ ...library, profile: null }, resumeOf([])).head).toStrictEqual({ contacts: [] });
  expect(everythingIn(resumeLibrary)).toContain(null);
  expect(everythingIn(resolveResume(resumeLibrary, fullResume))).not.toContain(null);
});

test("R-24 no private label of a summary and nothing of an item that is not ticked is in the result", () => {
  const isTicked = new Map(fullResume.items.map((row) => [row.itemId, row.isShown === true]));
  const values = everythingIn(resolveResume(resumeLibrary, fullResume));
  const shownIds = values.filter((value) => typeof value === "string" && isTicked.has(value));
  const labels = resumeLibrary.summaries.flatMap(({ label }) => (typeof label === "string" ? [label] : []));

  expect(labels).not.toEqual([]);
  expect(values.filter((value) => labels.some((label) => label === value))).toEqual([]);
  expect(shownIds).not.toEqual([]);
  expect(shownIds.filter((id) => typeof id === "string" && isTicked.get(id) !== true)).toEqual([]);
  expect(values).not.toContain("Fortran");
});

test("R-25 a fixed section has no title, a level is its step and a date is the text of the library", () => {
  const { sections } = resolveResume(library, resumeOf(ticked(...everyId)));
  const membersOf = (section: object): readonly string[] => Object.keys(section);

  expect(sections.filter(({ kind }) => kind !== "Own").map(membersOf)).toEqual(Array(7).fill(["kind", "items"]));
  expect(sections).toContainEqual({
    kind: "Languages",
    items: [{ id: "language", name: "The language", level: "B2" }],
  });
  expect(sections[1]).toMatchObject({ items: [{ roles: [{ start: "2020-01" }, { start: "2020-01" }] }] });
});

test("R-26 the order of the rows means nothing", () => {
  const { items, sections } = fullResume;
  const turned = { ...fullResume, items: items.toReversed(), sections: sections.toReversed() };
  const cut = { ...fullResume, items: [...items.slice(19), ...items.slice(0, 19)] };
  const byId = {
    ...fullResume,
    items: items.toSorted((first, second) => (first.itemId < second.itemId ? -1 : 1)),
    sections: sections.toSorted((first, second) => (first.section < second.section ? -1 : 1)),
  };

  for (const resume of [turned, cut, byId]) {
    expect(resolveResume(resumeLibrary, resume)).toStrictEqual(fullResolvedResume);
  }
});

test("R-27 the result is plain JSON of the format 1, and a second call gives the same text", () => {
  const resolved = resolveResume(resumeLibrary, fullResume);
  const text = JSON.stringify(resolved);

  expect(resolved.format).toBe(1);
  expect(JSON.parse(text)).toStrictEqual(resolved);
  expect(JSON.stringify(resolveResume(resumeLibrary, fullResume))).toBe(text);
});

test("R-28 neither the library nor the resume is changed", () => {
  const ownLibrary = frozen(structuredClone(resumeLibrary));
  const ownResume = frozen(structuredClone(fullResume));

  expect(resolveResume(ownLibrary, ownResume)).toStrictEqual(fullResolvedResume);
  expect(ownLibrary).toStrictEqual(resumeLibrary);
  expect(ownResume).toStrictEqual(fullResume);
});

test("the index holds each item once, with its parent, its list and what stands under it", () => {
  const index = indexOfLibrary(library);

  expect(index.get("bullet")).toMatchObject({ kind: "bullet", parent: { kind: "role", item: { id: "role" } } });
  expect(index.get("role")?.list.map(({ item }) => item.id)).toEqual(["role", "other role"]);
  expect(index.get("role")?.children).toEqual([index.get("bullet")]);
  expect(index.get("job")?.parent).toBeUndefined();
  expect(index.size).toBe(20);
});

test("the full library has every kind of item, and every section is in the full result", () => {
  const indexed = [...indexOfLibrary(resumeLibrary).values()];
  const kinds = Object.keys(itemsUnder);

  expect(kinds).toHaveLength(13);
  expect(new Set(indexed.map(({ kind }) => kind))).toEqual(new Set(kinds));
  expect(new Set(fullResolvedResume.sections.map(({ kind }) => kind)).size).toBe(8);
});

test("the full library has each field filled in an item and each field that may be empty left empty in one", () => {
  const indexed = [...indexOfLibrary(resumeLibrary).values()];
  const fields = indexed.flatMap(({ kind, item }) =>
    Object.entries<unknown>({ ...item }).map(([name, value]) => ({ name: `${kind} ${name}`, isEmpty: value === null })),
  );
  const namesWhere = (isEmpty: boolean) =>
    new Set(fields.filter((field) => field.isEmpty === isEmpty).map(({ name }) => name));

  expect([...namesWhere(true)].filter((name) => !namesWhere(false).has(name))).toEqual([]);
  expect([...namesWhere(true)].toSorted()).toEqual([
    "certification expires",
    "certification issued",
    "certification issuer",
    "certification link",
    "contact label",
    "education end",
    "education location",
    "education runs",
    "education start",
    "job description",
    "ownItem end",
    "ownItem runs",
    "ownItem start",
    "ownItem subtitle",
    "project end",
    "project link",
    "project runs",
    "project start",
    "role end",
    "role location",
    "summary label",
  ]);
});

test("every address of the full library belongs to nobody", () => {
  const texts = everythingIn(resumeLibrary).filter((value) => typeof value === "string");
  const addresses = texts.filter((text) => /@|:\/\//.test(text));

  expect(addresses).not.toEqual([]);
  expect(
    addresses.filter((address) => !/^(?:[^@/]+@|https:\/\/(?:\w+\.)?)example\.test(?:\/|$)/.test(address)),
  ).toEqual([]);
});
