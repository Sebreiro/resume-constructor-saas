import { expect, test } from "vitest";
import { mockFilledLibrary } from "@/api";
import type { LibraryResponseDto } from "@/api";
import { withKnownParts } from "@/shared/page-parts";
import { libraryWith, testBullet, testContact, testJob, testRole } from "./library-test-page";

const [one, two, three] = [testContact(1, "one"), testContact(2, "two"), testContact(3, "three")];

const [lead, tester] = [
  testRole(1, "Lead", { bullets: [testBullet(1, "first"), testBullet(2, "second")] }),
  testRole(2, "Tester", { bullets: [testBullet(3, "third")] }),
];

const before = libraryWith({
  profile: mockFilledLibrary.profile,
  contacts: [one, two, three],
  jobs: [testJob(1, "Example Works", lead, tester)],
});

/**
 * Reads a library after {@link before}, as an answer whose every object is a new one.
 */
const readAfter = (now: LibraryResponseDto): LibraryResponseDto => {
  const known = withKnownParts(before, structuredClone(now));
  expect(known).toEqual(now);
  return known;
};

test("an answer that says the same is the one before it", () => {
  expect(readAfter(before)).toBe(before);
});

test("a changed item is a new one with everything around it, and every other part is the one before", () => {
  const changed = testBullet(2, "other words");
  const [job] = before.jobs;

  const known = readAfter({
    ...before,
    jobs: [testJob(1, "Example Works", { ...lead, bullets: [testBullet(1, "first"), changed] }, tester)],
  });

  const [role, other] = known.jobs[0]?.roles ?? [];
  expect(known.jobs[0]).not.toBe(job);
  expect(role).not.toBe(lead);
  expect(role?.bullets[0]).toBe(lead.bullets[0]);
  expect(role?.bullets[1]).not.toBe(lead.bullets[1]);
  expect(other).toBe(tester);
  expect(known.contacts).toBe(before.contacts);
  expect(known.profile).toBe(before.profile);
});

test.for([
  { change: "one is gone", contacts: [two, three] },
  { change: "two changed places", contacts: [two, one, three] },
  { change: "one came", contacts: [testContact(4, "four"), one, two, three] },
])("the items of a list are known by their ids: $change", ({ contacts }) => {
  const known = readAfter({ ...before, contacts });

  expect(known.contacts).not.toBe(before.contacts);
  for (const contact of before.contacts) {
    const again = known.contacts.find(({ id }) => id === contact.id);
    expect([contact, undefined].some((same) => same === again)).toBe(true);
  }
});

test("a value that comes, leaves or becomes null makes a new item", () => {
  const withLabel = { ...one, label: "Work" };

  for (const [older, newer] of [
    [one, withLabel],
    [withLabel, one],
    [withLabel, { ...one, label: null }],
    [{ ...one, label: null }, one],
  ] as const) {
    const known = withKnownParts(older, newer);
    expect(known).not.toBe(older);
    expect(known).toStrictEqual(newer);
  }
});
