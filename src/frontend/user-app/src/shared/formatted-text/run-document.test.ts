import { expect, test } from "vitest";
import { toDocument, toRuns } from "./run-document";
import { plainRun } from "./text-run";
import type { TextRun } from "./text-run";

const address = "https://example.test/work";

const cases: readonly (readonly [name: string, runs: readonly TextRun[]])[] = [
  ["no run", []],
  ["plain text", [plainRun("Led a team of five.")]],
  ["bold", [plainRun("Led "), { text: "a team", isBold: true, link: undefined }, plainRun(" of five.")]],
  ["a link", [plainRun("See "), { text: "the work", isBold: false, link: address }]],
  ["a bold link", [{ text: "the work", isBold: true, link: "mailto:ada@example.test" }]],
  ["text that looks like markup", [plainRun('<b>x</b> **y** {{z}} & "q"')]],
  ["an emoji", [plainRun("Shipped 👩‍💻 twice")]],
];

test.each(cases)("turns runs into a document and back into the same runs: %s", (_name, runs) => {
  expect(toRuns(toDocument(runs))).toEqual(runs);
});

test("gives no empty run", () => {
  expect(toRuns(toDocument([plainRun(""), plainRun("a"), { text: "", isBold: true, link: address }]))).toEqual([
    plainRun("a"),
  ]);
});

test("shows a run whose address fails the check as text without a link", () => {
  const runs = [{ text: "press me", isBold: true, link: "javascript:alert(1)" }];

  expect(toRuns(toDocument(runs))).toEqual([{ text: "press me", isBold: true, link: undefined }]);
});
