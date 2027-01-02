import { expect, test } from "vitest";
import { fullResume, resumeOf, ticked } from "@/shared/testing";
import { applyChange } from "./apply-change";
import type { ResumeChange } from "./resume-types";

const [first, second] = fullResume.items.map(({ itemId }) => itemId);

const everyChange: readonly ResumeChange[] = [
  { kind: "shown", isShown: false, itemIds: [first ?? "", second ?? "", "not said yet"] },
  { kind: "itemOrder", itemIds: [second ?? "", "not said yet", first ?? ""] },
  { kind: "sectionOrder", sections: [{ itemId: second ?? "" }, { section: "Skills" }, { itemId: "not said yet" }] },
];

test("R-43 a tick is written on each item it names, with its place kept, and everything else stays", () => {
  const change: ResumeChange = { kind: "shown", isShown: false, itemIds: [second ?? "", "not said yet"] };
  const [firstRow, secondRow, ...others] = fullResume.items;

  expect(applyChange(fullResume, change)).toStrictEqual({
    ...fullResume,
    items: [firstRow, { ...secondRow, isShown: false }, ...others, { itemId: "not said yet", isShown: false }],
  });
});

test.for(everyChange)("R-44 a change that is applied twice gives the same resume: $kind", (change) => {
  const before = structuredClone(fullResume);
  const once = applyChange(fullResume, change);

  expect(fullResume).toStrictEqual(before);
  expect(once).not.toStrictEqual(fullResume);
  expect(applyChange(once, change)).toStrictEqual(once);
});

test("R-58 an order gives each item a place from 1 on and touches no tick", () => {
  const items = [
    { itemId: "left out", isShown: false, position: 7 },
    { itemId: "ticked", isShown: true },
    { itemId: "elsewhere", position: 3 },
  ];

  expect(
    applyChange(resumeOf(items), { kind: "itemOrder", itemIds: ["no word", "ticked", "left out"] }).items,
  ).toStrictEqual([
    { itemId: "left out", isShown: false, position: 3 },
    { itemId: "ticked", isShown: true, position: 2 },
    { itemId: "elsewhere", position: 3 },
    { itemId: "no word", position: 1 },
  ]);
});

test("R-59 an order of the sections counts fixed and own ones in one sequence", () => {
  const resume = resumeOf(ticked("own section"), [
    { section: "Skills", position: 1 },
    { section: "Hobbies", position: 9 },
  ]);
  const change: ResumeChange = {
    kind: "sectionOrder",
    sections: [{ section: "Projects" }, { itemId: "own section" }, { section: "Skills" }, { itemId: "other section" }],
  };

  expect(applyChange(resume, change)).toStrictEqual({
    ...resume,
    items: [
      { itemId: "own section", isShown: true, position: 2 },
      { itemId: "other section", position: 4 },
    ],
    sections: [
      { section: "Skills", position: 3 },
      { section: "Hobbies", position: 9 },
      { section: "Projects", position: 1 },
    ],
  });
});
