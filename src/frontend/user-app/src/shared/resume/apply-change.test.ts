import { expect, test } from "vitest";
import { fullResume } from "@/shared/testing";
import { applyChange } from "./apply-change";
import type { ResumeChange } from "./resume-types";

const [first, second] = fullResume.items.map(({ itemId }) => itemId);

const everyChange: readonly ResumeChange[] = [
  { kind: "shown", isShown: false, itemIds: [first ?? "", second ?? "", "not said yet"] },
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
