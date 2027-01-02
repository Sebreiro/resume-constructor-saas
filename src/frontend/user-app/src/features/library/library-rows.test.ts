import { expect, test } from "vitest";
import { mockFilledLibrary } from "@/api";
import type { LibraryResponseDto } from "@/api";
import { libraryKinds } from "./library-kinds";
import type { KindPlace, ListedKind } from "./library-kinds";
import { headingNear, headingsAround, isIn, itemsAround } from "./library-rows";
import { sectionLists, testItemId } from "./library-test-page";
import type { ItemPlace } from "./use-library-focus";

const contactId = "01980000-0000-7000-8000-000000000011";

const jobId = "01980000-0000-7000-8000-000000000021";

const roleId = "01980000-0000-7000-8000-000000000031";

const bulletId = "01980000-0000-7000-8000-000000000041";

/**
 * A library with one item of each kind.
 */
const filled: LibraryResponseDto = {
  ...mockFilledLibrary,
  contacts: mockFilledLibrary.contacts.slice(0, 1),
  ...sectionLists,
};

const withoutContacts: LibraryResponseDto = { ...filled, contacts: [] };

const withoutJobs: LibraryResponseDto = { ...filled, jobs: [] };

const withoutRoles: LibraryResponseDto = {
  ...filled,
  jobs: mockFilledLibrary.jobs.map((job) => ({ ...job, roles: [] })),
};

const withoutBullets: LibraryResponseDto = {
  ...filled,
  jobs: mockFilledLibrary.jobs.map((job) => ({ ...job, roles: job.roles.map((role) => ({ ...role, bullets: [] })) })),
};

const withoutGroups: LibraryResponseDto = { ...filled, skillGroups: [] };

const withoutSkills: LibraryResponseDto = {
  ...filled,
  skillGroups: filled.skillGroups.map((skillGroup) => ({ ...skillGroup, skills: [] })),
};

const withoutOwnSections: LibraryResponseDto = { ...filled, customSections: [] };

const withoutOwnItems: LibraryResponseDto = {
  ...filled,
  customSections: filled.customSections.map((ownSection) => ({ ...ownSection, items: [] })),
};

const [contacts, work, skills, ownSections] = [
  { kind: "contact" },
  { kind: "job" },
  { kind: "skillGroup" },
  { kind: "ownSection" },
] as const;

const [job, role, group, section] = [
  { kind: "job", id: jobId },
  { kind: "role", id: roleId },
  { kind: "skillGroup", id: testItemId(3) },
  { kind: "ownSection", id: testItemId(8) },
] as const;

const [skillId, ownItemId] = [testItemId(4), testItemId(9)];

test.for([
  {
    gone: "a contact",
    part: { spot: "edit", kind: "contact", id: contactId },
    now: withoutContacts,
    heading: contacts,
  },
  { gone: "a job", part: { spot: "edit", kind: "job", id: jobId }, now: withoutJobs, heading: work },
  { gone: "a role", part: { spot: "edit", kind: "role", id: roleId }, now: withoutRoles, heading: job },
  { gone: "a role with its job", part: { spot: "edit", kind: "role", id: roleId }, now: withoutJobs, heading: work },
  { gone: "the job of a new role", part: { spot: "add", kind: "role", id: jobId }, now: withoutJobs, heading: work },
  { gone: "a bullet", part: { spot: "edit", kind: "bullet", id: bulletId }, now: withoutBullets, heading: role },
  {
    gone: "a bullet with its role",
    part: { spot: "edit", kind: "bullet", id: bulletId },
    now: withoutRoles,
    heading: job,
  },
  {
    gone: "a bullet with its job",
    part: { spot: "edit", kind: "bullet", id: bulletId },
    now: withoutJobs,
    heading: work,
  },
  {
    gone: "the role of a new bullet",
    part: { spot: "add", kind: "bullet", id: roleId },
    now: withoutRoles,
    heading: job,
  },
  {
    gone: "a new contact that no page showed",
    part: { spot: "add", kind: "contact" },
    now: withoutContacts,
    heading: contacts,
  },
  { gone: "a deleted role", part: { spot: "delete", kind: "role", id: roleId }, now: withoutRoles, heading: job },
  { gone: "a skill", part: { spot: "edit", kind: "skill", id: skillId }, now: withoutSkills, heading: group },
  {
    gone: "a skill with its group",
    part: { spot: "edit", kind: "skill", id: skillId },
    now: withoutGroups,
    heading: skills,
  },
  {
    gone: "the group of a new skill",
    part: { spot: "add", kind: "skill", id: group.id },
    now: withoutGroups,
    heading: skills,
  },
  {
    gone: "an own item",
    part: { spot: "edit", kind: "ownItem", id: ownItemId },
    now: withoutOwnItems,
    heading: section,
  },
  {
    gone: "an own item with its section",
    part: { spot: "edit", kind: "ownItem", id: ownItemId },
    now: withoutOwnSections,
    heading: ownSections,
  },
  {
    gone: "the section of a new own item",
    part: { spot: "add", kind: "ownItem", id: section.id },
    now: withoutOwnSections,
    heading: ownSections,
  },
] as const)("focus goes to the nearest heading that is left: $gone", ({ part, now, heading }) => {
  expect(headingNear(filled, now, part)).toEqual({ spot: "heading", id: undefined, ...heading });
});

/**
 * What the table of the kinds has to say of one kind.
 */
interface ExpectedPlace {
  readonly kind: ListedKind;

  /** The id of its one item in {@link filled}. */
  readonly id: string;

  /** The item its list stands under; left out for a kind with one list on the page. */
  readonly under?: ItemPlace;

  /** The headings around the item, the nearest one first. */
  readonly headings: readonly ItemPlace[];
}

const expectedPlaces: readonly ExpectedPlace[] = [
  { kind: "contact", id: contactId, headings: [contacts] },
  { kind: "job", id: jobId, headings: [work] },
  { kind: "role", id: roleId, under: job, headings: [job, work] },
  { kind: "bullet", id: bulletId, under: role, headings: [role, job, work] },
  { kind: "summary", id: testItemId(1), headings: [{ kind: "summary" }] },
  { kind: "education", id: testItemId(2), headings: [{ kind: "education" }] },
  { kind: "skillGroup", id: group.id, headings: [skills] },
  { kind: "skill", id: skillId, under: group, headings: [group, skills] },
  { kind: "language", id: testItemId(5), headings: [{ kind: "language" }] },
  { kind: "project", id: testItemId(6), headings: [{ kind: "project" }] },
  { kind: "certification", id: testItemId(7), headings: [{ kind: "certification" }] },
  { kind: "ownSection", id: section.id, headings: [ownSections] },
  { kind: "ownItem", id: ownItemId, under: section, headings: [section, ownSections] },
];

const places: Readonly<Record<ListedKind, KindPlace>> = libraryKinds;

test("every kind of the table has a row here", () => {
  expect(expectedPlaces.map(({ kind }) => kind).sort()).toEqual(Object.keys(libraryKinds).sort());
});

test.for(expectedPlaces)(
  "$kind has its parent, its list and the headings around it",
  ({ kind, id, under, headings }) => {
    const lists = places[kind]
      .listsOf(filled)
      .map(({ parentId, items }) => [parentId, ...items.map((item) => item.id)]);

    expect(places[kind].parent).toBe(under?.kind);
    expect(lists).toEqual([[under?.id, id]]);
    expect(headingsAround(filled, { spot: "edit", kind, id })).toEqual(
      headings.map((heading) => ({ spot: "heading", id: undefined, ...heading })),
    );
  },
);

test.for(expectedPlaces)(
  "a stored item and a new one are in the library only while it holds what they name: $kind",
  ({ kind, id, under }) => {
    const heldIds = (spot: "edit" | "add") =>
      expectedPlaces.filter((other) => isIn(filled, { spot, kind, id: other.id })).map((other) => other.id);

    expect(heldIds("edit")).toEqual([id]);
    expect(heldIds("add")).toEqual(under === undefined ? [] : [under.id]);
  },
);

test.for(expectedPlaces)(
  "what is open at an item, or at a new one beside it, is in every item around it: $kind",
  ({ kind, id, under, headings }) => {
    const around = headings.filter((heading) => heading.id !== undefined);
    const itemsOf = (spot: "delete" | "add", placeId: string | undefined) =>
      itemsAround(filled, { spot, kind, id: placeId }).map((item) => ({ kind: item.kind, id: item.id }));

    expect(itemsOf("delete", id)).toEqual([{ kind, id }, ...around]);
    expect(itemsOf("add", under?.id)).toEqual(around);
    expect(itemsOf("delete", "gone")).toEqual([]);
  },
);
