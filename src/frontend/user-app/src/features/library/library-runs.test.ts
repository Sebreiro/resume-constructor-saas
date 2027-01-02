import { expect, test } from "vitest";
import { toTextRuns } from "@/shared/library-view";
import { toRunRequests } from "./library-runs";

const link = "https://example.test/work";

test.for([
  { what: "plain text", stored: { text: "Led a team", bold: false }, run: { text: "Led a team", isBold: false } },
  { what: "bold", stored: { text: "half", bold: true }, run: { text: "half", isBold: true } },
  { what: "a link", stored: { text: "work", bold: false, link }, run: { text: "work", isBold: false, link } },
  { what: "a bold link", stored: { text: "work", bold: true, link }, run: { text: "work", isBold: true, link } },
  ...["<b>x</b>", "**x** [a](b)", "{{name}} $t(page.title)", "&amp; \\n"].map((text) => ({
    what: `a text that looks like code: ${text}`,
    stored: { text, bold: false },
    run: { text, isBold: false },
  })),
])("turns the runs of the server into those of the module and back: $what", ({ stored, run }) => {
  const runs = toTextRuns([stored]);

  const sent = toRunRequests(runs);

  expect(runs).toEqual([{ link: undefined, ...run }]);
  expect(sent).toEqual([stored]);
});

test("a link that is null is none, and a request names no link then", () => {
  const runs = toTextRuns([{ text: "Led a team", bold: false, link: null }]);

  expect(runs).toEqual([{ text: "Led a team", isBold: false, link: undefined }]);
  expect(Object.keys(toRunRequests(runs)[0] ?? {})).toEqual(["text", "bold"]);
});

test("keeps the order of the runs", () => {
  const stored = [
    { text: "Cut it by ", bold: false },
    { text: "half", bold: true },
    { text: ", see ", bold: false },
    { text: "the work", bold: false, link },
  ];

  expect(toRunRequests(toTextRuns(stored))).toEqual(stored);
});
