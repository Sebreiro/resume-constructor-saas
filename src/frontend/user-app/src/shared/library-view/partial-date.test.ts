import { expect, test } from "vitest";
import { isBefore, joinPartialDate, monthNames, readPartialDate } from "./partial-date";

test("the months are the twelve of a year, in order", () => {
  expect(monthNames).toHaveLength(12);
  expect([monthNames[0], monthNames[11]]).toEqual(["january", "december"]);
});

test("joins a year and a month", () => {
  const written = joinPartialDate("2021", "03");

  expect(written).toBe("2021-03");
  expect(readPartialDate(written)).toEqual({ year: 2021, month: 3 });
});

test("reads a year alone", () => {
  const written = joinPartialDate("2021", "");

  expect(written).toBe("2021");
  expect(readPartialDate(written)).toEqual({ year: 2021, month: undefined });
});

test.for(["1900", "2100", "1900-01", "2100-12"])("reads %s, which lies in the range of the server", (written) => {
  expect(readPartialDate(written)).toBeDefined();
});

test.for([
  "",
  "1899",
  "2101",
  "21",
  "02021",
  "2021 ",
  "٢٠٢١",
  "+202",
  "2021-3",
  "2021-00",
  "2021-13",
  "2021-03-01",
  "2021/03",
  "March 2021",
])("reads no date from “%s”, as the server reads none", (written) => {
  expect(readPartialDate(written)).toBeUndefined();
});

test.for([
  ["2020", "2021", true],
  ["2021", "2020", false],
  ["2021", "2021", false],
  ["2021-02", "2021-03", true],
  ["2021-03", "2021-03", false],
  ["2021-04", "2021-03", false],
  ["2020-12", "2021-01", true],
] as const)("tells whether %s is before %s: %s", ([first, second, expected]) => {
  expect(isBefore(first, second)).toBe(expected);
});

test.for([
  ["2021", "2021-03", false],
  ["2021-01", "2021", false],
  ["2020-12", "2021", true],
  ["2022", "2021-12", false],
] as const)("compares by year when one of the two has no month: %s before %s is %s", ([first, second, expected]) => {
  expect(isBefore(first, second)).toBe(expected);
});

test("a text that is no date is before nothing", () => {
  expect([isBefore("1899", "2021"), isBefore("2021", "")]).toEqual([false, false]);
});
