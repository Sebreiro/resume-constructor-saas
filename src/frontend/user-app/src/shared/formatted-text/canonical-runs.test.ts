import { expect, test } from "vitest";
import { haveSameText, toCanonicalRuns } from "./canonical-runs";
import { boldRun, plainRun } from "./text-run";
import type { TextRun } from "./text-run";

const link = (text: string): TextRun => ({ text, isBold: false, link: "https://example.test" });

type CanonicalCase = readonly [name: string, runs: readonly TextRun[], canonical: readonly TextRun[]];

/**
 * The cases of the server's test class `FormattedTextTests`, with the same runs and the same results, because both
 * sides have to make the same form.
 */
const cases: readonly CanonicalCase[] = [
  [
    "neighbours with the same marks are joined",
    [plainRun("Led "), plainRun("a team"), boldRun("of "), boldRun("five")],
    [plainRun("Led a team"), boldRun("of five")],
  ],
  ["an empty run is dropped", [plainRun(""), plainRun("one"), boldRun(""), plainRun("two")], [plainRun("onetwo")]],
  [
    "blanks at both ends are removed",
    [boldRun(" \u00a0"), plainRun("  one two "), boldRun("\n")],
    [plainRun("one two")],
  ],
  [
    "a line break and a tab become one space",
    [plainRun("one\r\ntwo\tthree\u2028four")],
    [plainRun("one two three four")],
  ],
  ["blanks across two runs become one space", [plainRun("one "), boldRun("  two")], [plainRun("one "), boldRun("two")]],
  [
    "a bold space before a plain run is not bold",
    [boldRun("bold "), plainRun("next")],
    [boldRun("bold"), plainRun(" next")],
  ],
  [
    "a plain space after a bold run stays plain",
    [boldRun("bold"), plainRun(" next")],
    [boldRun("bold"), plainRun(" next")],
  ],
  [
    "a bold space after a plain run is not bold",
    [plainRun("last"), boldRun(" bold text")],
    [plainRun("last "), boldRun("bold text")],
  ],
  ["blanks at the end of a link keep the link", [link("site "), plainRun(" next")], [link("site "), plainRun("next")]],
  ["blanks before a link stay outside the link", [plainRun("see "), link(" site")], [plainRun("see "), link("site")]],
  [
    "a plain space between bold words stays plain",
    [boldRun("bold"), plainRun(" "), boldRun("bold")],
    [boldRun("bold"), plainRun(" "), boldRun("bold")],
  ],
  ["only blanks give no run", [plainRun(" \t"), boldRun("\n")], []],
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
  expect(toCanonicalRuns([plainRun(text)])).toEqual([plainRun(text)]);
});

test("finds two texts the same when they look the same", () => {
  expect(
    haveSameText([boldRun("a team "), plainRun("of  five ")], [boldRun("a"), boldRun(" team"), plainRun(" of five")]),
  ).toBe(true);
  expect(haveSameText([], [plainRun(" ")])).toBe(true);
});

test("finds a changed link different", () => {
  const changed: TextRun = { text: "site", isBold: false, link: "https://example.test/other" };

  expect(haveSameText([link("site")], [link("site")])).toBe(true);
  expect(haveSameText([link("site")], [changed])).toBe(false);
  expect(haveSameText([link("site")], [plainRun("site")])).toBe(false);
});

test("finds a changed word, a changed mark and a longer text different", () => {
  expect(haveSameText([plainRun("one")], [plainRun("two")])).toBe(false);
  expect(haveSameText([plainRun("one")], [boldRun("one")])).toBe(false);
  expect(haveSameText([plainRun("one")], [plainRun("one "), boldRun("two")])).toBe(false);
});
