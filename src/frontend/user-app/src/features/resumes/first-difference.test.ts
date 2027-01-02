import { expect, test } from "vitest";
import type { ResolvedResume, ResolvedSection } from "@/shared/resume";
import { fullResolvedResume } from "@/shared/testing";
import { firstDifference, headPlace } from "./first-difference";

const { head, sections } = fullResolvedResume;

/**
 * Gives the id an item of the full resume has in the fixture, by its last two signs.
 */
const idOf = (end: string): string => `01990000-0000-7000-8000-0000000000${end}`;

const withSections = (changed: readonly ResolvedSection[]): ResolvedResume => ({
  ...fullResolvedResume,
  sections: changed,
});

/**
 * Changes every list and every text of the full resume by one function, which gets each object of the value.
 */
const changedBy = (change: (part: Record<string, unknown>) => Record<string, unknown>): ResolvedResume =>
  JSON.parse(JSON.stringify(fullResolvedResume), (_name, value: unknown) =>
    typeof value === "object" && value !== null && !Array.isArray(value)
      ? change(value as Record<string, unknown>)
      : value,
  ) as ResolvedResume;

/**
 * Gives the full resume without the items of these ids, in whatever list they stand.
 */
const without = (...ends: readonly string[]): ResolvedResume => {
  const left = new Set(ends.map(idOf));
  return JSON.parse(JSON.stringify(fullResolvedResume), (_name, value: unknown) =>
    Array.isArray(value) ? value.filter((part: { readonly id?: string }) => !left.has(part.id ?? "")) : value,
  ) as ResolvedResume;
};

/**
 * Gives the full resume with the list of an item, or of the head, turned around.
 */
const withTurned = (id: string | undefined, list: string): ResolvedResume =>
  changedBy((part) =>
    list in part && part["id"] === id ? { ...part, [list]: (part[list] as unknown[]).toReversed() } : part,
  );

const withText = (end: string, name: string, text: unknown): ResolvedResume =>
  changedBy((part) => (part["id"] === idOf(end) ? { ...part, [name]: text } : part));

test("a resume that says the same has no difference, as the same object and as another one", () => {
  expect(firstDifference(fullResolvedResume, fullResolvedResume)).toBeUndefined();
  expect(firstDifference(fullResolvedResume, structuredClone(fullResolvedResume))).toBeUndefined();
});

test.for([
  ["a contact", "11"],
  ["a job", "31"],
  ["a role", "42"],
  ["a bullet in the middle", "52"],
  ["the last bullet of a role", "51"],
  ["the only bullet of a role", "55"],
  ["a skill", "83"],
  ["an item of an own section", "d2"],
] as const)("%s that is added is the difference", ([, end]) => {
  expect(firstDifference(without(end), fullResolvedResume)).toBe(idOf(end));
});

test.for([
  ["a contact", ["12"], idOf("11")],
  ["the last contact", ["15"], idOf("14")],
  ["all contacts", ["12", "11", "14", "15"], headPlace],
  ["a job", ["31"], idOf("32")],
  ["a role", ["41"], idOf("42")],
  ["a bullet", ["52"], idOf("51")],
  ["the last bullet", ["51"], idOf("52")],
  ["the only bullet of a role", ["55"], idOf("43")],
  ["a group of skills", ["71"], idOf("72")],
  ["the last item of an own section", ["d2"], idOf("d1")],
] as const)("after %s is taken out, what stands at its place is the difference", ([, ends, expected]) => {
  expect(firstDifference(fullResolvedResume, without(...ends))).toBe(expected);
});

test.for([
  ["the last role of a job", ["42"], idOf("51")],
  ["the last job", ["32"], idOf("42")],
  ["the last own section", ["c2"], idOf("a2")],
] as const)("after %s is taken out, the last line before it is the difference", ([, ends, expected]) => {
  expect(firstDifference(fullResolvedResume, without(...ends))).toBe(expected);
});

test.for([
  ["the contacts", withTurned(undefined, "contacts"), idOf("15")],
  ["the bullets of a role", withTurned(idOf("41"), "bullets"), idOf("51")],
  ["the roles of a job", withTurned(idOf("31"), "roles"), idOf("42")],
  ["the skills of a group", withTurned(idOf("71"), "skills"), idOf("83")],
  ["the items of an own section", withTurned(idOf("c1"), "items"), idOf("d2")],
] as const)("after a move in %s the first item that stands elsewhere is the difference", ([, after, expected]) => {
  expect(firstDifference(fullResolvedResume, after)).toBe(expected);
});

test("a section that is added, moved or taken out is named by its kind, and an own one by its id", () => {
  const [work, summaries, own, ...rest] = sections;
  const [first, second, third] = [work, summaries, own].map((section) => (section === undefined ? [] : [section]));
  const order = (...parts: readonly (ResolvedSection[] | undefined)[]) =>
    withSections([...parts.flatMap((part) => part ?? []), ...rest]);

  expect(firstDifference(order(first, third), fullResolvedResume)).toBe("Summaries");
  expect(firstDifference(order(first, second), fullResolvedResume)).toBe(idOf("c1"));
  expect(firstDifference(fullResolvedResume, order(second, first, third))).toBe("Summaries");
  expect(firstDifference(fullResolvedResume, order(first, third, second))).toBe(idOf("c1"));
  expect(firstDifference(fullResolvedResume, order(second, third))).toBe("Summaries");
});

test("without the last section the head is the difference, when it has no contact", () => {
  const before: ResolvedResume = { format: 1, head: { name: "Ines Halloran", contacts: [] }, sections };

  expect(firstDifference(before, { ...before, sections: [] })).toBe(headPlace);
  expect(firstDifference({ ...before, sections: [] }, before)).toBe("WorkExperience");
});

test.for([
  ["the name of the person", { ...fullResolvedResume, head: { ...head, name: "Ines Moreau" } }, headPlace],
  ["a contact", withText("14", "label", "Slides"), idOf("14")],
  ["the company of a job", withText("31", "company", "Example Harbours"), idOf("31")],
  ["the title of a role", withText("42", "title", "Developer"), idOf("42")],
  ["a mark in a bullet", withText("52", "runs", [{ text: "Led a team of four.", bold: true }]), idOf("52")],
  ["a date", withText("b1", "expires", "2028"), idOf("b1")],
  ["the title of an own section", withText("c2", "title", "Awards"), idOf("c2")],
] as const)("a change of %s is the difference", ([, after, expected]) => {
  expect(firstDifference(fullResolvedResume, after)).toBe(expected);
});

test("of several differences the first one in the order of the page counts", () => {
  const after = withText("a1", "name", "Tides");

  expect(firstDifference(without("51"), after)).toBe(idOf("51"));
});
