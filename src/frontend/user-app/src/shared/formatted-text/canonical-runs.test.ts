import { expect, test } from "vitest";
import { haveSameText, toCanonicalRuns } from "./canonical-runs";
import type { TextRun } from "./text-run";

const plain = (text: string): TextRun => ({ text, isBold: false, link: undefined });

const bold = (text: string): TextRun => ({ text, isBold: true, link: undefined });

const link = (text: string): TextRun => ({ text, isBold: false, link: "https://example.test" });

type CanonicalCase = readonly [name: string, runs: readonly TextRun[], canonical: readonly TextRun[]];

/**
 * The cases of the server's test class `FormattedTextTests`, with the same runs and the same results, because both
 * sides have to make the same form.
 */
const cases: readonly CanonicalCase[] = [
  [
    "neighbours with the same marks are joined",
    [plain("Led "), plain("a team"), bold("of "), bold("five")],
    [plain("Led a team"), bold("of five")],
  ],
  ["an empty run is dropped", [plain(""), plain("one"), bold(""), plain("two")], [plain("onetwo")]],
  ["blanks at both ends are removed", [bold(" \u00a0"), plain("  one two "), bold("\n")], [plain("one two")]],
  ["a line break and a tab become one space", [plain("one\r\ntwo\tthree\u2028four")], [plain("one two three four")]],
  ["blanks across two runs become one space", [plain("one "), bold("  two")], [plain("one "), bold("two")]],
  ["a bold space before a plain run is not bold", [bold("bold "), plain("next")], [bold("bold"), plain(" next")]],
  ["a plain space after a bold run stays plain", [bold("bold"), plain(" next")], [bold("bold"), plain(" next")]],
  [
    "a bold space after a plain run is not bold",
    [plain("last"), bold(" bold text")],
    [plain("last "), bold("bold text")],
  ],
  ["blanks at the end of a link keep the link", [link("site "), plain(" next")], [link("site "), plain("next")]],
  ["blanks before a link stay outside the link", [plain("see "), link(" site")], [plain("see "), link("site")]],
  [
    "a plain space between bold words stays plain",
    [bold("bold"), plain(" "), bold("bold")],
    [bold("bold"), plain(" "), bold("bold")],
  ],
  ["only blanks give no run", [plain(" \t"), bold("\n")], []],
  ["no run gives no run", [], []],
];

const codeLikeTexts = [
  "<b>x</b>",
  "**x**",
  "{{x}}",
  "&lt;script&gt; \\n %20",
  "'single' and \"double\"",
  "\u2018single\u2019 and \u201cdouble\u201d",
  "\u{1f468}\u200d\u{1f469}\u200d\u{1f467} \u{1f44d}\u{1f3fd}",
  "\u0645\u0647\u0646\u062f\u0633 \u0628\u0631\u0645\u062c\u064a\u0627\u062a",
  "\u05de\u05d4\u05e0\u05d3\u05e1 \u05ea\u05d5\u05db\u05e0\u05d4",
  "e\u0301 and \u00e9",
];

test.each(cases)("gives the canonical form: %s", (_name, runs, canonical) => {
  expect(toCanonicalRuns(runs)).toEqual(canonical);
});

test.each(cases)("leaves a canonical text as it is: %s", (_name, _runs, canonical) => {
  expect(toCanonicalRuns(canonical)).toEqual(canonical);
});

test.each(codeLikeTexts)("keeps every sign of a text that looks like code: %j", (text) => {
  expect(toCanonicalRuns([plain(text)])).toEqual([plain(text)]);
});

test("finds two texts the same when they look the same", () => {
  expect(haveSameText([bold("a team "), plain("of  five ")], [bold("a"), bold(" team"), plain(" of five")])).toBe(true);
  expect(haveSameText([], [plain(" ")])).toBe(true);
});

test("finds a changed link different", () => {
  const changed: TextRun = { text: "site", isBold: false, link: "https://example.test/other" };

  expect(haveSameText([link("site")], [link("site")])).toBe(true);
  expect(haveSameText([link("site")], [changed])).toBe(false);
  expect(haveSameText([link("site")], [plain("site")])).toBe(false);
});

test("finds a changed word, a changed mark and a longer text different", () => {
  expect(haveSameText([plain("one")], [plain("two")])).toBe(false);
  expect(haveSameText([plain("one")], [bold("one")])).toBe(false);
  expect(haveSameText([plain("one")], [plain("one "), bold("two")])).toBe(false);
});
