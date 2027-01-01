import { expect, test } from "vitest";
import { roleFormValues, toRoleRequest } from "./item-values";
import type { RoleFormValues } from "./item-values";
import { checkRole } from "./library-field-checks";

/**
 * A control character that is no white space, which the server never stores.
 */
const bell = "\u0007";

const required = { code: "Required" } as const;

const invalid = { code: "Invalid" } as const;

const tooLong = (limit: number) => ({ code: "TooLong", limit }) as const;

/**
 * A role that passes every check, with the given values in place of its own.
 */
const roleWith = (change: Partial<RoleFormValues> = {}): RoleFormValues => ({
  title: "Senior engineer",
  location: "Lisbon",
  startMonth: "03",
  startYear: "2021",
  worksHere: false,
  endMonth: "06",
  endYear: "2023",
  ...change,
});

test.for([
  ["every field", {}],
  ["a title of 200 characters", { title: "a".repeat(200) }],
  ["a title of 200 characters and blanks around it", { title: `  ${"a".repeat(200)}\t` }],
  ["no location", { location: "" }],
  ["blanks as the location", { location: " \u00a0 " }],
  ["a start and an end without a month", { startMonth: "", endMonth: "" }],
  ["an end in the year of the start, without a month", { endMonth: "", endYear: "2021" }],
  ["an end in the month of the start", { endMonth: "03", endYear: "2021" }],
  ["an end in the future", { endYear: "2100" }],
  ["blanks around a year", { startYear: " 2021 " }],
  ["a wrong end that is not in the form", { worksHere: true, endMonth: "01", endYear: "18" }],
  ["a title in another script with an emoji", { title: "مهندسة 👩‍💻" }],
] as const)("a role with %s passes the checks", ([, change]) => {
  expect(checkRole(roleWith(change))).toEqual({});
});

test.for([
  ["no title", { title: "" }, { title: required }],
  ["blanks as the title", { title: " \u2003\n" }, { title: required }],
  ["a title of 201 characters", { title: "a".repeat(201) }, { title: tooLong(200) }],
  ["a control character in the title", { title: `Engineer${bell}` }, { title: invalid }],
  ["a long title with a control character", { title: bell.repeat(201) }, { title: invalid }],
  ["half of an emoji in the title", { title: "Engineer \ud83d" }, { title: invalid }],
  ["a location of 201 characters", { location: "a".repeat(201) }, { location: tooLong(200) }],
  ["a control character in the location", { location: bell }, { location: invalid }],
  ["no start", { startMonth: "", startYear: "" }, { start: required }],
  ["a month of the start and no year", { startYear: "  " }, { start: required }],
  ["a start year of 1899", { startYear: "1899" }, { start: invalid }],
  ["a start year of 2101", { startYear: "2101" }, { start: invalid }],
  ["a start year of two digits", { startYear: "21" }, { start: invalid }],
  ["no end and no tick", { endMonth: "", endYear: "" }, { end: required }],
  ["a month of the end and no year", { endYear: "" }, { end: required }],
  ["an end year that is no number", { endYear: "soon" }, { end: invalid }],
  ["an end before its start", { endMonth: "02", endYear: "2021" }, { end: invalid }],
  ["an end in a year before its start, without a month", { endMonth: "", endYear: "2020" }, { end: invalid }],
] as const)("a role with %s is refused", ([, change, expected]) => {
  expect(checkRole(roleWith(change))).toEqual(expected);
});

test("a new role gets an error on its title, its start and its end, not only the first", () => {
  expect(checkRole(roleFormValues())).toEqual({ title: required, start: required, end: required });
});

test("an end is not compared with a start that is none", () => {
  expect(checkRole(roleWith({ startYear: "3021" }))).toEqual({ start: invalid });
});

test("a checked role becomes the values of a request, each in the form the server stores", () => {
  const typed = roleWith({ title: "  Senior\t engineer ", location: " ", startMonth: "", startYear: " 2021 " });

  expect(toRoleRequest(typed)).toStrictEqual({ title: "Senior engineer", start: "2021", end: "2023-06" });
});

test("a role somebody still holds is sent without the end that was typed", () => {
  const request = toRoleRequest(roleWith({ worksHere: true }));

  expect(request).toStrictEqual({ title: "Senior engineer", start: "2021-03", location: "Lisbon" });
});

test.for([
  { title: "Engineer", start: "2019-11", end: "2021", location: "Porto" },
  { title: "Engineer", start: "2019" },
])("a stored role fills the form and comes back unchanged: $start", (role) => {
  expect(toRoleRequest(roleFormValues(role))).toStrictEqual(role);
});

test("a stored role without an end has the box ticked and empty end fields", () => {
  const values = roleFormValues({ title: "Engineer", start: "2019-11", end: null, location: null });

  expect(values).toEqual({
    title: "Engineer",
    location: "",
    startMonth: "11",
    startYear: "2019",
    worksHere: true,
    endMonth: "",
    endYear: "",
  });
});
