import { expect, test } from "vitest";
import { boldRun, plainRun } from "@/shared/formatted-text";
import type { TextRun } from "@/shared/formatted-text";
import { contactKinds } from "@/shared/library-view";
import type { ContactKind } from "@/shared/library-view";
import {
  contactFormValues,
  jobFormValues,
  newJobFormValues,
  profileFormValues,
  roleFormValues,
  toContactRequest,
  toJobRequest,
  toNewJobRequest,
  toProfileRequest,
  toRoleRequest,
} from "./item-values";
import type { RoleFormValues } from "./item-values";
import { checkBullet, checkContact, checkJob, checkNewJob, checkProfile, checkRole } from "./library-field-checks";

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

test.for([
  ["a name alone", { fullName: "Ana García", location: "" }, {}],
  ["200 characters in both fields", { fullName: "a".repeat(200), location: "b".repeat(200) }, {}],
  ["nothing", { fullName: "", location: "" }, { fullName: required }],
  ["blanks as the name", { fullName: " \u0085\u3000", location: "" }, { fullName: required }],
  [
    "201 characters in both fields",
    { fullName: "a".repeat(201), location: "b".repeat(201) },
    { fullName: tooLong(200), location: tooLong(200) },
  ],
  ["a control character in both fields", { fullName: bell, location: bell }, { fullName: invalid, location: invalid }],
] as const)("the checks of a profile with %s", ([, values, expected]) => {
  expect(checkProfile(values)).toEqual(expected);
});

test.for([
  ["a company alone", { company: "Acme Corp", description: "" }, {}],
  ["the greatest lengths", { company: "a".repeat(200), description: "b".repeat(300) }, {}],
  ["nothing", { company: "", description: "" }, { company: required }],
  [
    "one character too many in both fields",
    { company: "a".repeat(201), description: "b".repeat(301) },
    { company: tooLong(200), description: tooLong(300) },
  ],
  [
    "a control character in both fields",
    { company: bell, description: bell },
    { company: invalid, description: invalid },
  ],
] as const)("the checks of a job with %s", ([, values, expected]) => {
  expect(checkJob(values)).toEqual(expected);
});

test("the checks of a new job name the fields of its first role as the server does", () => {
  const empty = newJobFormValues();
  const role = roleWith({ location: bell, endMonth: "01", endYear: "2021" });

  expect(checkNewJob(empty)).toEqual({
    company: required,
    "role.title": required,
    "role.start": required,
    "role.end": required,
  });
  expect(checkNewJob({ company: "Acme Corp", description: "", role })).toEqual({
    "role.location": invalid,
    "role.end": invalid,
  });
  expect(checkNewJob({ company: "Acme Corp", description: "", role: roleWith() })).toEqual({});
});

const linkKinds = ["LinkedIn", "GitHub", "Website", "Other"] as const satisfies readonly ContactKind[];

/**
 * A contact of a kind with a value, and with a label that is right for the kind.
 */
const contactOf = (type: ContactKind, value: string) => ({ type, label: type === "Other" ? "Portfolio" : "", value });

/**
 * A web address of a given length.
 */
const addressOf = (length: number): string => "https://example.test/".padEnd(length, "a");

test.for([
  ["an address", "Email", "ana@example.test"],
  ["blanks around an address", "Email", "  ana@example.test "],
  ["an address of 254 characters", "Email", `${"a".repeat(241)}@example.test`],
  ["a number", "Phone", "+351 210 000 000"],
  ["a number of 50 characters", "Phone", "1".repeat(50)],
  ["any words as a number", "Phone", "ask for Ana"],
  ["an address of 1,000 characters", "Website", addressOf(1000)],
] as const)("a contact with %s passes the checks: %s", ([, type, value]) => {
  expect(checkContact(contactOf(type, value))).toEqual({});
});

test.for([
  ["no address", "Email", "  ", required],
  ["a text that is no address", "Email", "ana", { code: "InvalidEmail" }],
  ["an address of 255 characters", "Email", `${"a".repeat(242)}@example.test`, { code: "InvalidEmail" }],
  ["a control character in an address", "Email", `ana${bell}@example.test`, { code: "InvalidEmail" }],
  ["no number", "Phone", "", required],
  ["a number of 51 characters", "Phone", "1".repeat(51), tooLong(50)],
  ["a control character in a number", "Phone", `210${bell}`, invalid],
] as const)("a contact with %s is refused: %s", ([, type, value, expected]) => {
  expect(checkContact(contactOf(type, value))).toEqual({ value: expected });
});

test.for([
  "https://example.test/ana",
  "http://example.test",
  "HTTPS://example.test",
  " https://example.test/ana ",
  "example.test/ana",
  "example.test:8080",
])("every kind of link takes the address “%s”", (value) => {
  for (const type of linkKinds) {
    expect(checkContact(contactOf(type, value))).toEqual({});
  }
});

test.for([
  ["nothing", " ", required],
  ["an address of 1,001 characters", addressOf(1001), tooLong(1000)],
  ["a mail link", "mailto:ana@example.test", invalid],
  ["a script", "javascript:alert(1)", invalid],
  ["a script in mixed case", "JaVaScRiPt:alert(1)", invalid],
  ["data", "data:text/html,hello", invalid],
  ["an address with a user name", "https://ana@example.test", invalid],
  ["an address without a host", "https://", invalid],
  ["a blank inside", "https://example.test/my page", invalid],
  ["a backslash", "https://example.test\\ana", invalid],
  ["a control character", `https://example.test/${bell}`, invalid],
  ["half of an emoji", "https://example.test/\ud83d", invalid],
] as const)("every kind of link refuses %s", ([, value, expected]) => {
  for (const type of linkKinds) {
    expect(checkContact(contactOf(type, value))).toEqual({ value: expected });
  }
});

test("adds https:// before it checks an address", () => {
  const short = contactOf("Website", addressOf(993).slice("https://".length).padEnd(993, "a"));

  expect(checkContact(contactOf("Website", "example.test/ana"))).toEqual({});
  expect(toContactRequest(contactOf("Website", " example.test/ana "))).toStrictEqual({
    type: "Website",
    value: "https://example.test/ana",
  });
  expect(short.value).toHaveLength(993);
  expect(checkContact(short)).toEqual({ value: tooLong(1000) });
});

test.for([
  ["no label", "", required],
  ["blanks as the label", "\t ", required],
  ["a label of 201 characters", "a".repeat(201), tooLong(200)],
  ["a control character in the label", bell, invalid],
] as const)("a contact of the kind Other with %s is refused", ([, label, expected]) => {
  expect(checkContact({ type: "Other", label, value: "https://example.test" })).toEqual({ label: expected });
});

test("gives every wrong field its error, not only the first", () => {
  expect(checkContact({ type: "Other", label: "", value: "ftp://example.test" })).toEqual({
    label: required,
    value: invalid,
  });
});

test.for(contactKinds)("a label that is not in the form is not checked and not sent: %s", (type) => {
  const values = { type, label: "a".repeat(201), value: type === "Email" ? "ana@example.test" : "example.test" };

  expect(checkContact(values)).toEqual(type === "Other" ? { label: tooLong(200) } : {});
  expect("label" in toContactRequest(values)).toBe(type === "Other");
});

const linkRun = (text: string, link: string): TextRun => ({ text, isBold: false, link });

/**
 * A bullet of runs of one character that are bold by turns, so that each one stays a run of its own.
 */
const mixedRuns = (count: number): readonly TextRun[] =>
  Array.from({ length: count }, (_, index) => (index % 2 === 0 ? plainRun("a") : boldRun("b")));

test.for([
  ["2,000 characters", [plainRun("a".repeat(2000))]],
  ["2,000 characters and blanks around them", [plainRun(`  ${"a".repeat(2000)}\n`)]],
  ["80 runs", mixedRuns(80)],
  ["100 runs that look like one", Array.from({ length: 100 }, () => plainRun("a"))],
  [
    "4,000 characters with the addresses",
    [linkRun("a".repeat(1000), addressOf(1000)), linkRun("b".repeat(1000), addressOf(999).concat("b"))],
  ],
  ["a mail link", [linkRun("Write", "mailto:ana@example.test")]],
  ["a text that looks like code", [plainRun("<b>{{x}}</b> $t(y)")]],
] as const)("a bullet with %s passes the checks", ([, runs]) => {
  expect(checkBullet({ runs })).toEqual({});
});

test.for([
  ["no run", [], { runs: required }],
  ["blanks only", [plainRun("  "), boldRun("\u00a0")], { runs: required }],
  ["2,001 characters", [plainRun("a".repeat(2001))], { runs: tooLong(2000) }],
  ["81 runs", mixedRuns(81), { runs: tooLong(80) }],
  [
    "4,001 characters with the addresses",
    [
      linkRun("a".repeat(990), addressOf(1000)),
      linkRun("b".repeat(989), addressOf(999).concat("b")),
      linkRun("c", addressOf(21)),
    ],
    { runs: tooLong(4000) },
  ],
  ["a control character", [plainRun("Cut "), boldRun(bell)], { runs: invalid }],
  ["an emoji that two runs share", [plainRun("\ud83d"), boldRun("\ude00")], { runs: invalid }],
  ["a control character in a long text", [plainRun(bell.repeat(2001))], { runs: invalid }],
  ["an address of 1,001 characters", [linkRun("Here", addressOf(1001))], { "runs.link": tooLong(1000) }],
  ["an address that is not safe", [linkRun("Here", "javascript:alert(1)")], { "runs.link": invalid }],
  [
    "an address that is not safe before one that is too long",
    [linkRun("Here", "javascript:alert(1)"), linkRun("There", addressOf(1001))],
    { "runs.link": tooLong(1000) },
  ],
  ["half of an emoji in an address", [linkRun("Here", "https://example.test/\ud83d")], { "runs.link": invalid }],
] as const)("a bullet with %s is refused", ([, runs, expected]) => {
  expect(checkBullet({ runs })).toEqual(expected);
});

test("the values of a request are on one line, and a member without a value is left out", () => {
  expect(toProfileRequest({ fullName: " Ana  García ", location: " " })).toStrictEqual({ fullName: "Ana García" });
  expect(toJobRequest({ company: "Acme\nCorp", description: "" })).toStrictEqual({ company: "Acme Corp" });
  expect(toContactRequest(contactOf("Phone", " 210  000 "))).toStrictEqual({ type: "Phone", value: "210 000" });
  expect(toNewJobRequest({ company: "Acme", description: "Tools", role: roleWith({ worksHere: true }) })).toStrictEqual(
    {
      company: "Acme",
      description: "Tools",
      role: { title: "Senior engineer", start: "2021-03", location: "Lisbon" },
    },
  );
});

test("a stored profile, contact and job fill their forms and come back unchanged", () => {
  const profile = { fullName: "Ana García", location: "Lisbon" };
  const contact = { type: "Other", label: "Portfolio", value: "https://example.test/" } as const;
  const job = { company: "Acme Corp", description: "Tools for builders" };

  expect(toProfileRequest(profileFormValues(profile))).toStrictEqual(profile);
  expect(toContactRequest(contactFormValues(contact))).toStrictEqual(contact);
  expect(toJobRequest(jobFormValues(job))).toStrictEqual(job);
  expect(profileFormValues({ fullName: "Ana", location: null })).toEqual({ fullName: "Ana", location: "" });
  expect(contactFormValues({ type: "Phone", value: "210" })).toEqual({ type: "Phone", label: "", value: "210" });
  expect(jobFormValues({ company: "Acme", description: null })).toEqual({ company: "Acme", description: "" });
});
