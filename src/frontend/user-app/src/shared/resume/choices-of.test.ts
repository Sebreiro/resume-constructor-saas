import { expect, test } from "vitest";
import { fullResume, libraryItems, libraryOf, resumeLibrary, resumeOf, ticked } from "@/shared/testing";
import { choicesOf, everyChoice } from "./choices-of";
import { indexOfLibrary } from "./library-index";
import type { ItemChoice, LibraryInput, NotShownReason, ResumeInput, SectionMoves } from "./resume-types";

const { contact, summary, job, role, bullet, skillGroup, skill, ownSection, ownItem, project } = libraryItems();

const library = libraryOf({
  contacts: [contact("contact")],
  summaries: [summary("first summary"), summary("second summary"), summary("third summary")],
  jobs: [job("job", role("role", bullet("bullet")), role("other role")), job("other job")],
  skillGroups: [skillGroup("group", skill("skill")), skillGroup("empty group")],
  customSections: [ownSection("own section", ownItem("own item")), ownSection("empty own section")],
});

const everyChoiceOf = (resume: ResumeInput, of: LibraryInput = library) => everyChoice(choicesOf(of, resume));

const choiceOf = (id: string, resume: ResumeInput, of: LibraryInput = library) =>
  everyChoiceOf(resume, of).find((choice) => choice.id === id);

const idsWhere = (name: "isTicked" | "isShown", resume: ResumeInput): readonly string[] =>
  everyChoiceOf(resume)
    .filter((choice) => choice[name])
    .map(({ id }) => id);

const placesIn = (of: LibraryInput, resume: ResumeInput) => choicesOf(of, resume).sections.map(({ place }) => place);

test("R-29 the choices hold every item of the library, each once and with the items under it", () => {
  const index = indexOfLibrary(resumeLibrary);
  const choices = everyChoiceOf(fullResume, resumeLibrary);

  expect(choices.map(({ id }) => id).toSorted()).toEqual([...index.keys()].toSorted());
  for (const { id, kind, item, children } of choices) {
    const indexed = index.get(id);
    expect({ kind, item }).toStrictEqual({ kind: indexed?.kind, item: indexed?.item });
    expect(children.map((child) => child.id).toSorted()).toEqual(indexed?.children.map((child) => child.item.id));
  }
});

test("R-30 the choices stand in the order of the resume, what is not shown at its place in the whole list", () => {
  const { contacts, sections } = choicesOf(resumeLibrary, fullResume);

  expect(contacts.map(({ item }) => item)).toEqual([1, 0, 3, 4, 2, 5].map((at) => resumeLibrary.contacts[at]));
  expect(sections.map(({ place }) => place)).toEqual([
    { section: "WorkExperience" },
    { section: "Summaries" },
    { itemId: resumeLibrary.customSections[0]?.id },
    { section: "Skills" },
    { section: "Education" },
    { itemId: resumeLibrary.customSections[2]?.id },
    { section: "Languages" },
    { section: "Certifications" },
    { section: "Projects" },
    { itemId: resumeLibrary.customSections[1]?.id },
  ]);
});

test("R-31 a fixed section without an item in the library is no choice, an own section always is", () => {
  const small = libraryOf({ projects: [project("project")], customSections: [ownSection("empty own section")] });

  expect(placesIn(small, resumeOf())).toEqual([{ section: "Projects" }, { itemId: "empty own section" }]);
  expect(choicesOf(small, resumeOf()).isEmpty).toBe(false);
  expect(choicesOf(libraryOf({ profile: { fullName: "Iris Falk" } }), resumeOf())).toEqual({
    contacts: [],
    sections: [],
    newItemIds: [],
    isEmpty: true,
  });
});

test("R-32 a choice is ticked by the word on it, and shown by the rule of the result", () => {
  const resume = resumeOf([
    ...ticked("third summary", "job", "other role", "bullet", "own section", "own item"),
    { itemId: "first summary", isShown: false },
    { itemId: "second summary", position: 1 },
  ]);

  expect(idsWhere("isTicked", resume)).toEqual([
    "third summary",
    "job",
    "bullet",
    "other role",
    "own section",
    "own item",
  ]);
  expect(idsWhere("isShown", resume)).toEqual(["third summary", "job", "other role", "own section", "own item"]);
});

test.for<{ name: string; ids: readonly string[]; of: string; notShown: NotShownReason }>([
  { name: "R-33 the job above is not ticked", ids: ["role", "bullet"], of: "bullet", notShown: "job" },
  { name: "R-33 the role above is not ticked", ids: ["job", "bullet"], of: "bullet", notShown: "role" },
  { name: "R-33 neither is, and the nearest counts", ids: ["bullet"], of: "bullet", notShown: "role" },
  { name: "R-33 the group above is not ticked", ids: ["skill"], of: "skill", notShown: "group" },
  { name: "R-33 the own section above is not ticked", ids: ["own item"], of: "own item", notShown: "section" },
  { name: "R-34 no role of the job is shown", ids: ["job", "bullet"], of: "job", notShown: "needsRole" },
  { name: "R-34 no skill of the group is shown", ids: ["group"], of: "group", notShown: "needsSkill" },
  { name: "R-34 no item of the section is shown", ids: ["own section"], of: "own section", notShown: "needsItem" },
  { name: "R-35 the group is empty", ids: ["empty group"], of: "empty group", notShown: "empty" },
  { name: "R-35 the section is empty", ids: ["empty own section"], of: "empty own section", notShown: "empty" },
  { name: "R-35 the job is empty", ids: ["other job"], of: "other job", notShown: "empty" },
])("$name: $notShown", ({ ids, of, notShown }) => {
  expect(choiceOf(of, resumeOf(ticked(...ids)))).toMatchObject({ isTicked: true, isShown: false, notShown });
});

test("R-36 only an item that is ticked and not shown has a reason", () => {
  const withReason = everyChoiceOf(resumeOf(ticked("job", "role", "bullet", "skill"))).filter(
    ({ notShown }) => notShown !== undefined,
  );

  expect(withReason.map(({ id }) => id)).toEqual(["skill"]);
  expect(everyChoiceOf(resumeOf()).every(({ notShown }) => notShown === undefined)).toBe(true);
});

const later = libraryItems("2027-01-03T08:30:00+00:00");

const grown = libraryOf({
  contacts: [contact("contact"), later.contact("new contact")],
  summaries: [later.summary("new summary"), summary("summary")],
  jobs: [
    job("job", role("role", bullet("bullet"), later.bullet("new bullet"))),
    later.job("new job", later.role("new role")),
  ],
  customSections: [later.ownSection("new section", later.ownItem("new item"))],
});

const newIdsOf = (resume: ResumeInput): readonly string[] => choicesOf(grown, resume).newItemIds;

test("R-45 an item is new when it was made after the resume and the resume has no word on its tick", () => {
  const resume = resumeOf([...ticked("new job"), { itemId: "new bullet", isShown: false }]);
  const newItems = everyChoiceOf(resume, grown).filter(({ isNew }) => isNew);

  expect(newItems.map(({ id }) => id)).toEqual(["new contact", "new summary", "new role", "new section", "new item"]);
  expect(choicesOf(library, resumeOf()).newItemIds).toEqual([]);
});

test.for([
  { createdAt: "2027-01-02T08:30:00+00:00", isNew: false },
  { createdAt: "2027-01-02T08:30:00.2+00:00", isNew: false },
  { createdAt: "2027-01-02T08:30:00.2499999+00:00", isNew: false },
  { createdAt: "2027-01-02T08:30:00.25+00:00", isNew: false },
  { createdAt: "2027-01-02T08:30:00.2500001+00:00", isNew: true },
  { createdAt: "2027-01-02T08:30:00.3+00:00", isNew: true },
  { createdAt: "2027-01-02T08:30:01+00:00", isNew: true },
])("R-46 an item made at $createdAt is new in a resume made at 08:30:00.25: $isNew", ({ createdAt, isNew }) => {
  const resume = { ...resumeOf(), createdAt: "2027-01-02T08:30:00.25+00:00" };
  const small = libraryOf({ projects: [libraryItems(createdAt).project("project")] });

  expect(choiceOf("project", resume, small)?.isNew).toBe(isNew);
});

test("R-47 an item with a place only is still new", () => {
  expect(newIdsOf(resumeOf([{ itemId: "new summary", position: 2 }]))).toContain("new summary");
});

test("R-48 the new items are listed in the order of the page", () => {
  const resume = resumeOf([{ itemId: "new section", position: 1 }], [{ section: "WorkExperience", position: 2 }]);

  expect(newIdsOf(resume)).toEqual([
    "new contact",
    "new section",
    "new item",
    "new bullet",
    "new job",
    "new role",
    "new summary",
  ]);
});

const movesIn = (choices: readonly (SectionMoves | ItemChoice)[]) =>
  choices.map(({ hasMoves, canMoveUp, canMoveDown }) => ({ hasMoves, canMoveUp, canMoveDown }));

const no = { hasMoves: false, canMoveUp: false, canMoveDown: false };

const onlyUp = { hasMoves: true, canMoveUp: true, canMoveDown: false };

const onlyDown = { hasMoves: true, canMoveUp: false, canMoveDown: true };

const both = { hasMoves: true, canMoveUp: true, canMoveDown: true };

test("R-52 an item has moves when it and another one of its list are shown, but none past the ends", () => {
  const four = libraryOf({ projects: ["first", "second", "third", "fourth"].map(project) });
  const movesFor = (...ids: readonly string[]) => movesIn(everyChoiceOf(resumeOf(ticked(...ids)), four));

  expect(movesFor("first", "second", "fourth")).toEqual([onlyDown, both, no, onlyUp]);
  expect(movesFor("second")).toEqual([no, no, no, no]);
  expect(choiceOf("role", resumeOf(ticked("role", "other role")))).toMatchObject(no);
});

test("R-52 a section has moves when it and another one are shown", () => {
  const movesFor = (...ids: readonly string[]) => movesIn(choicesOf(library, resumeOf(ticked(...ids))).sections);

  expect(movesFor("first summary", "job", "role", "own section", "own item")).toEqual([onlyDown, both, no, onlyUp, no]);
  expect(movesFor("first summary", "job", "own item")).toEqual([no, no, no, no, no]);
});
