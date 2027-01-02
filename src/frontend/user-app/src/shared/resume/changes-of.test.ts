import { expect, test } from "vitest";
import { libraryItems, libraryOf, resumeOf, ticked } from "@/shared/testing";
import { applyChange } from "./apply-change";
import { changesOf } from "./changes-of";
import { choicesOf, everyChoice } from "./choices-of";
import { resolveResume } from "./resolve-resume";
import type { ResumeInput, ResumePress } from "./resume-types";

const { job, role, bullet, skillGroup, skill } = libraryItems();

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

const after = (resume: ResumeInput, press: ResumePress): ResumeInput =>
  changesOf(library, resume, press).reduce(applyChange, resume);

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
