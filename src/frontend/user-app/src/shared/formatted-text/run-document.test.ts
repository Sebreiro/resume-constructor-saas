import { expect, test } from "vitest";
import { toDocument, toRuns } from "./run-document";
import type { TextRun } from "./text-run";

const plain = (text: string): TextRun => ({ text, isBold: false, link: undefined });

const address = "https://example.test/work";

const cases: readonly (readonly [name: string, runs: readonly TextRun[]])[] = [
  ["no run", []],
  ["plain text", [plain("Led a team of five.")]],
  ["bold", [plain("Led "), { text: "a team", isBold: true, link: undefined }, plain(" of five.")]],
  ["a link", [plain("See "), { text: "the work", isBold: false, link: address }]],
  ["a bold link", [{ text: "the work", isBold: true, link: "mailto:ada@example.test" }]],
  ["text that looks like markup", [plain('<b>x</b> **y** {{z}} & "q"')]],
  ["an emoji", [plain("Shipped 👩‍💻 twice")]],
];

test.each(cases)("turns runs into a document and back into the same runs: %s", (_name, runs) => {
  expect(toRuns(toDocument(runs))).toEqual(runs);
});

test("gives no empty run", () => {
  expect(toRuns(toDocument([plain(""), plain("a"), { text: "", isBold: true, link: address }]))).toEqual([plain("a")]);
});

test("shows a run whose address fails the check as text without a link", () => {
  const runs = [{ text: "press me", isBold: true, link: "javascript:alert(1)" }];

  expect(toRuns(toDocument(runs))).toEqual([{ text: "press me", isBold: true, link: undefined }]);
});
