import { expect, test } from "vitest";
import { boldRun, plainRun } from "@/shared/formatted-text";
import { requiredError } from "@/shared/forms";
import { emptyDateRange } from "./date-fields";
import type { DateRangeValues } from "./date-fields";
import {
  checkDateRange,
  checkLaterDate,
  checkOptionalDate,
  checkOptionalText,
  checkOptionalWebLink,
  invalidError,
  writtenLinkOf,
} from "./field-rules";

const [required, invalid] = [requiredError, invalidError];

/**
 * What the fields of two dates hold: nothing but the given values.
 */
const range = (change: Partial<DateRangeValues>): DateRangeValues => ({ ...emptyDateRange, ...change });

test.for([
  ["no date and no box", {}, {}],
  ["blanks as both years", { startYear: " ", endYear: "\u00a0" }, {}],
  ["a start and an end", { startYear: "2012", endMonth: "06", endYear: "2016" }, {}],
  ["an end alone", { endMonth: "06", endYear: "2016" }, {}],
  ["a start with the box", { startYear: "2021", goesOn: true }, {}],
  ["a start with no end and no box", { startYear: "2021" }, { end: required }],
  ["the box with no start", { goesOn: true }, { start: required }],
  ["the box with no start and a kept end", { goesOn: true, endYear: "2016" }, { start: required }],
  ["an end in the year of a start with a month", { startMonth: "06", startYear: "2016", endYear: "2016" }, {}],
  ["an end in the month of the start", { startMonth: "06", startYear: "2016", endMonth: "06", endYear: "2016" }, {}],
  [
    "an end in the month before the start",
    { startMonth: "06", startYear: "2016", endMonth: "05", endYear: "2016" },
    { end: invalid },
  ],
  ["an end in the year before the start", { startYear: "2016", endYear: "2015" }, { end: invalid }],
  ["an end in the future", { startYear: "1900", endYear: "2100" }, {}],
  ["a wrong end that is not in the form", { startYear: "2016", endMonth: "01", endYear: "18", goesOn: true }, {}],
  ["years that are none", { startYear: "1899", endYear: "20x1" }, { start: invalid, end: invalid }],
  ["a year after the last one", { endYear: "2101" }, { end: invalid }],
  ["a start that is no year and no end", { startYear: "20x1" }, { start: invalid, end: required }],
] as const)("the checks of two dates with %s", ([, change, expected]) => {
  expect(checkDateRange(range(change))).toEqual(expected);
});

test.for([
  ["the start alone", { startMonth: "03" }, { start: required }],
  ["the start with the box", { startMonth: "03", goesOn: true }, { start: required }],
  ["the start before an end", { startMonth: "03", endYear: "2016" }, { start: required }],
  ["the end alone", { endMonth: "03" }, { end: required }],
  ["the end after a start", { startYear: "2012", endMonth: "03" }, { end: required }],
  ["both dates", { startMonth: "03", endMonth: "03" }, { start: required, end: required }],
] as const)("a month without a year comes before every other rule: %s", ([, change, expected]) => {
  expect(checkDateRange(range(change))).toEqual(expected);
});

test.for([
  ["nothing", "", " ", undefined],
  ["a year", "", " 2024 ", undefined],
  ["a year with a month", "03", "2024", undefined],
  ["a month without a year", "03", "", required],
  ["a year before the first one", "", "1899", invalid],
  ["a text", "03", "soon", invalid],
] as const)("the check of one date that may be missing with %s", ([, month, year, expected]) => {
  expect(checkOptionalDate({ month, year })).toEqual(expected);
});

test.for([
  ["no date", "", "", undefined],
  ["a date after it", "01", "2025", undefined],
  ["the same year without a month", "", "2024", undefined],
  ["an earlier date", "02", "2024", invalid],
  ["a month without a year", "02", "", required],
] as const)("the check of a date that follows March 2024 with %s", ([, month, year, expected]) => {
  expect(checkLaterDate({ month, year }, { month: "03", year: "2024" })).toEqual(expected);
});

test.for([
  ["nothing", "", undefined, undefined],
  ["blanks", " \u00a0", undefined, undefined],
  ["an address without a scheme", " example.test ", "https://example.test", undefined],
  ["an address", "http://example.test/work", "http://example.test/work", undefined],
  ["another scheme", "ftp://example.test", "ftp://example.test", invalid],
  ["a script", "javascript:alert(1)", "javascript:alert(1)", invalid],
  ["1,001 characters", "a".repeat(993), `https://${"a".repeat(993)}`, { code: "TooLong", limit: 1000 }],
] as const)("a link that may be missing with %s", ([, typed, written, expected]) => {
  expect(writtenLinkOf(typed)).toBe(written);
  expect(checkOptionalWebLink(typed)).toEqual(expected);
});

test.for([
  ["no run", [], {}],
  ["blanks only", [plainRun("  "), boldRun("\u00a0")], {}],
  ["words", [plainRun("Led a team")], {}],
  ["2,001 characters", [plainRun("a".repeat(2001))], { runs: { code: "TooLong", limit: 2000 } }],
  ["a control character", [plainRun("\u0007")], { runs: invalid }],
  [
    "an address that is not safe",
    [{ text: "Here", isBold: false, link: "javascript:alert(1)" }],
    { "runs.link": invalid },
  ],
] as const)("a text that may be missing with %s", ([, runs, expected]) => {
  expect(checkOptionalText(runs)).toEqual(expected);
});
