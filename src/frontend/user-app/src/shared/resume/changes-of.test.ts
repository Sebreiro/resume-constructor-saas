import { expect, test } from "vitest";
import { fullResume, libraryItems, libraryOf, resumeLibrary, resumeOf, ticked } from "@/shared/testing";
import { applyChange } from "./apply-change";
import { changesOf } from "./changes-of";
import { choicesOf, everyChoice } from "./choices-of";
import { resolveResume } from "./resolve-resume";
import type { LibraryInput, ResumeInput, ResumePress, SectionPlace } from "./resume-types";

const { job, role, bullet, skillGroup, skill, ownSection, ownItem } = libraryItems();

const library = libraryOf({
  jobs: [
    job(
      "job",
      role("role", bullet("bullet 1"), bullet("bullet 2")),
      role("old role", bullet("bullet 3"), bullet("bullet 4")),
    ),
  ],
  skillGroups: [skillGroup("group", skill("skill"))],
});

const everythingInJob = ["job", "role", "old role", "bullet 1", "bullet 2", "bullet 3", "bullet 4"];

const tick = (itemId: string, isShown = true): ResumePress => ({ kind: "tick", itemId, isShown });

const shown = (isShown: boolean, ...itemIds: readonly string[]) => ({ kind: "shown", isShown, itemIds });

const afterIn = (of: LibraryInput, resume: ResumeInput, ...presses: readonly ResumePress[]): ResumeInput =>
  presses.reduce((now, press) => changesOf(of, now, press).reduce(applyChange, now), resume);

const after = (resume: ResumeInput, press: ResumePress): ResumeInput => afterIn(library, resume, press);

test("R-37 the first tick of an item ticks everything under it, the upper items first", () => {
  const resume = after(resumeOf(), tick("job"));
  const choices = everyChoice(choicesOf(library, resume)).filter(({ id }) => everythingInJob.includes(id));
  const { sections } = resolveResume(library, resume);

  expect(changesOf(library, resumeOf(), tick("job"))).toEqual([shown(true, ...everythingInJob)]);
  expect(choices.every(({ isTicked, isShown }) => isTicked && isShown)).toBe(true);
  expect(everythingInJob.filter((id) => !JSON.stringify(sections).includes(`"id":"${id}"`))).toEqual([]);
});

test.for([
  { name: "a bullet was taken out", rows: [{ itemId: "bullet 4", isShown: false }] },
  {
    name: "a bullet was ticked and a role left out",
    rows: [...ticked("bullet 1"), { itemId: "role", isShown: false }],
  },
])("R-38 an item is ticked alone once the resume has a word on something under it: $name", ({ rows }) => {
  expect(changesOf(library, resumeOf(rows), tick("job"))).toEqual([shown(true, "job")]);
});

test("R-38 a place of something under the item is no word, and a word elsewhere does not count", () => {
  const resume = resumeOf([...ticked("group"), { itemId: "bullet 1", position: 1 }, { itemId: "job", isShown: false }]);

  expect(changesOf(library, resume, tick("job"))).toEqual([shown(true, ...everythingInJob)]);
});

test("R-39 a tick names every item above, ticked or not, and nothing else beside it", () => {
  const expected = [shown(true, "job", "role", "bullet 1")];

  expect(changesOf(library, resumeOf(), tick("bullet 1"))).toEqual(expected);
  expect(changesOf(library, resumeOf(ticked("job")), tick("bullet 1"))).toEqual(expected);
  expect(changesOf(library, resumeOf(ticked("bullet 3")), tick("role"))).toEqual([
    shown(true, "job", "role", "bullet 1", "bullet 2"),
  ]);
});

test("R-40 an item is taken out alone, and the ticks under it stay", () => {
  const before = resumeOf(ticked("job", "role", "bullet 1"));
  const resume = after(before, tick("job", false));
  const choices = everyChoice(choicesOf(library, resume));

  expect(changesOf(library, before, tick("job", false))).toEqual([shown(false, "job")]);
  expect(choices.find(({ id }) => id === "bullet 1")).toMatchObject({
    isTicked: true,
    isShown: false,
    notShown: "job",
  });
  expect(resolveResume(library, after(resume, tick("job")))).toStrictEqual(resolveResume(library, before));
});

test("R-41 a tick is cut into changes of at most 500 ids, the upper items first", () => {
  const names = Array.from({ length: 1200 }, (_, at) => `skill ${String(at)}`);
  const large = libraryOf({ skillGroups: [skillGroup("large group", ...names.map(skill))] });
  const changes = changesOf(large, resumeOf(), tick("large group"));

  expect(changes.map((change) => (change.kind === "shown" ? change.itemIds.length : 0))).toEqual([500, 500, 201]);
  expect(changes.flatMap((change) => (change.kind === "shown" ? change.itemIds : []))).toEqual([
    "large group",
    ...names,
  ]);
});

test("R-42 a press on an item that the library does not hold changes nothing", () => {
  expect(changesOf(library, resumeOf(ticked("gone")), tick("gone", false))).toEqual([]);
});

const later = libraryItems("2027-01-03T08:30:00+00:00");

const grown = libraryOf({
  jobs: [later.job("new job", later.role("new role")), job("old job", role("role", later.bullet("new bullet")))],
  projects: ["first", "second", "third", "fourth"].map(later.project),
  customSections: [ownSection("own section", ownItem("own item")), ownSection("other section")],
});

const newIdsOf = (resume: ResumeInput): readonly string[] => choicesOf(grown, resume).newItemIds;

const move = (itemId: string, direction: "up" | "down"): ResumePress => ({ kind: "move", itemId, direction });

const everyNewId = ["new job", "new role", "new bullet", "first", "second", "third", "fourth"];

test("R-49 a tick and a press on leave out take the mark from what they name, a move takes none", () => {
  const ordered = afterIn(grown, resumeOf(ticked("first", "second")), move("first", "down"));

  expect(newIdsOf(afterIn(grown, resumeOf(), tick("first")))).toEqual(everyNewId.filter((id) => id !== "first"));
  expect(changesOf(grown, resumeOf(), tick("new job", false))).toEqual([shown(false, "new job")]);
  expect(newIdsOf(afterIn(grown, resumeOf(), tick("new job", false)))).toEqual(everyNewId.slice(1));
  expect(newIdsOf(ordered)).toEqual(["new job", "new role", "new bullet", "third", "fourth"]);
});

test("R-50 leave out all names every new item, in changes of at most 500 ids, and none without a new item", () => {
  const leaveOutNew: ResumePress = { kind: "leaveOutNew" };
  const large = libraryOf({ projects: Array.from({ length: 501 }, (_, at) => later.project(`project ${String(at)}`)) });

  expect(changesOf(grown, resumeOf(), leaveOutNew)).toEqual([shown(false, ...everyNewId)]);
  expect(newIdsOf(afterIn(grown, resumeOf(), leaveOutNew))).toEqual([]);
  expect(changesOf(library, resumeOf(), leaveOutNew)).toEqual([]);
  expect(changesOf(large, resumeOf(), leaveOutNew)).toHaveLength(2);
});

test("R-51 a move passes the next shown item and what is not shown before it, and names the whole list", () => {
  const resume = resumeOf(ticked("first", "third", "fourth"));

  expect(changesOf(grown, resume, move("first", "down"))).toEqual([
    { kind: "itemOrder", itemIds: ["second", "third", "first", "fourth"] },
  ]);
  expect(changesOf(grown, resume, move("third", "up"))).toEqual([
    { kind: "itemOrder", itemIds: ["third", "first", "second", "fourth"] },
  ]);
  expect(resolveResume(grown, afterIn(grown, resume, move("first", "down"), move("first", "up")))).toStrictEqual(
    resolveResume(grown, resume),
  );
});

test.for([
  { name: "the first shown item up", ids: ["second", "third"], press: move("second", "up") },
  { name: "the last shown item down", ids: ["second", "third"], press: move("third", "down") },
  { name: "the only shown item", ids: ["second"], press: move("second", "down") },
  { name: "an item that is not shown", ids: ["second", "third"], press: move("first", "down") },
  { name: "an item that the library does not hold", ids: ["second", "gone"], press: move("gone", "up") },
])("R-53 a move without a shown item to pass gives no change: $name", ({ ids, press }) => {
  expect(changesOf(grown, resumeOf(ticked(...ids)), press)).toEqual([]);
});

test("R-54 from the first move on a list keeps its order, and what the library gets later stands after it", () => {
  const resume = afterIn(grown, resumeOf(ticked("first", "second", "third")), move("first", "down"));
  const changed = libraryOf({ projects: ["added", "third", "fourth", "second", "first"].map(later.project) });
  const idsOf = (of: LibraryInput) => choicesOf(of, resume).sections.flatMap(({ items }) => items.map(({ id }) => id));

  expect(resume.items.filter(({ itemId }) => itemId === "fourth")).toEqual([{ itemId: "fourth", position: 4 }]);
  expect(idsOf(changed)).toEqual(["second", "first", "third", "fourth", "added"]);
});

const moveSection = (section: SectionPlace, direction: "up" | "down"): ResumePress => ({
  kind: "moveSection",
  section,
  direction,
});

test("R-55 a section passes the next shown section, and the change names the seven fixed and every own one", () => {
  const resume = resumeOf(ticked("old job", "role", "first", "own section", "own item"));
  const change = (...places: readonly SectionPlace[]) => [{ kind: "sectionOrder", sections: places }];
  const others: readonly SectionPlace[] = [{ section: "Education" }, { section: "Skills" }, { section: "Languages" }];

  expect(changesOf(grown, resume, moveSection({ section: "WorkExperience" }, "down"))).toEqual(
    change(
      { section: "Summaries" },
      ...others,
      { section: "Projects" },
      { section: "WorkExperience" },
      { section: "Certifications" },
      { itemId: "own section" },
      { itemId: "other section" },
    ),
  );
  expect(changesOf(grown, resume, moveSection({ itemId: "own section" }, "up"))).toEqual(
    change(
      { section: "Summaries" },
      { section: "WorkExperience" },
      ...others,
      { itemId: "own section" },
      { section: "Projects" },
      { section: "Certifications" },
      { itemId: "other section" },
    ),
  );
});

test.for<{ name: string; section: SectionPlace; direction: "up" | "down" }>([
  { name: "the first shown section up", section: { section: "Projects" }, direction: "up" },
  { name: "the last shown section down", section: { itemId: "own section" }, direction: "down" },
  { name: "a section that is not shown", section: { section: "WorkExperience" }, direction: "down" },
  { name: "a section that the library does not hold", section: { itemId: "gone" }, direction: "up" },
])("R-56 a move without a shown section to pass gives no change: $name", ({ section, direction }) => {
  const resume = resumeOf(ticked("first", "own section", "own item"));

  expect(changesOf(grown, resume, moveSection(section, direction))).toEqual([]);
});

test("R-57 an own section is in no order of items, whatever is pressed", () => {
  const choices = choicesOf(resumeLibrary, fullResume);
  const ownIds = resumeLibrary.customSections.map(({ id }) => id);
  const directions = ["up", "down"] as const;
  const presses = [
    ...everyChoice(choices).flatMap(({ id }) => [tick(id), tick(id, false), ...directions.map((to) => move(id, to))]),
    ...choices.sections.flatMap(({ place }) => directions.map((to) => moveSection(place, to))),
  ];
  const orders = presses
    .flatMap((press) => changesOf(resumeLibrary, fullResume, press))
    .flatMap((change) => (change.kind === "itemOrder" ? [change.itemIds] : []));

  expect(orders).not.toEqual([]);
  expect(orders.filter((itemIds) => itemIds.some((id) => ownIds.includes(id)))).toEqual([]);
  expect(choices.sections.flatMap((section) => ("own" in section ? [section.own.hasMoves] : []))).toEqual([
    false,
    false,
    false,
  ]);
});
