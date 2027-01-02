import { expect, test } from "vitest";
import { LibraryResponseDto } from "./generated/model/library-response-dto.zod";
import {
  libraryReads,
  mockCreatedAt,
  mockEmptyLibrary,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
} from "./library-mock-scenarios";
import type { LibraryMockAnswer } from "./library-mock-scenarios";
import { applyAccountMock, applyLibraryMock, resetMockScenarios } from "./mock-worker";

const libraryRoute = "/api/library";

const sessionRoute = "/api/account/session";

/**
 * Asks a route of the mock worker and reads the status and the JSON body of its answer.
 *
 * @param route - The route.
 * @param init - What the request is, when it is more than a read.
 * @returns The status and the body.
 */
const ask = async (route: string, init?: RequestInit): Promise<{ readonly status: number; readonly body: unknown }> => {
  const response = await fetch(route, init);
  return { status: response.status, body: (await response.json()) as unknown };
};

/**
 * Sends a request for the library of a signed-in user that the mock holds.
 *
 * @param library - The answer that holds the request.
 * @returns The running request, once the mock worker took it.
 */
const askHeld = async (library: LibraryMockAnswer) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library });
  const held = ask(libraryRoute);
  await expect.poll(libraryReads).toBe(1);
  return { held };
};

test("by default a signed-in session gets an empty library, which passes the schema", async () => {
  await applyAccountMock({ session: "signed-in" });

  const { status, body } = await ask(libraryRoute);

  expect(status).toBe(200);
  expect(body).toEqual(mockEmptyLibrary);
  expect(LibraryResponseDto.parse(body)).toMatchObject({ contacts: [], jobs: [] });
});

test("the second account gets an empty library with an id of its own, and its sign-out ends the session", async () => {
  await applyAccountMock({ session: "signed-in-as-another" });

  const { body } = await ask(libraryRoute);
  const before = await ask(sessionRoute);
  await fetch("/api/account/sign-out", { method: "POST" });
  const after = await ask(sessionRoute);

  expect(LibraryResponseDto.parse(body).libraryId).not.toBe(mockEmptyLibrary.libraryId);
  expect(before.body).toMatchObject({ state: "SignedIn", email: "lin@example.test" });
  expect(after.body).toEqual({ state: "SignedOut" });
});

test("a library of the mock is answered as it is, passes the schema and has an item of every kind", async () => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary });

  const { body } = await ask(libraryRoute);

  const { libraryId, profile, ...lists } = LibraryResponseDto.parse(body);
  const lengths = Object.values(lists).map(({ length }) => length);
  expect(body).toEqual(mockFilledLibrary);
  expect([libraryId, profile?.version]).toEqual([mockEmptyLibrary.libraryId, 1]);
  expect(Math.min(...lengths)).toBeGreaterThan(0);
  const inner = [
    lists.jobs[0]?.roles[0]?.bullets[0],
    lists.skillGroups[0]?.skills[0],
    lists.customSections[0]?.items[0],
  ];
  expect(inner).not.toContain(undefined);
});

test.for([
  { library: "failed", status: 500 },
  { library: "NotFound", status: 404 },
  { library: "RateLimited", status: 429 },
] as const)("the answer $library is a problem with the status $status", async ({ library, status }) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library });

  await expect(ask(libraryRoute)).resolves.toMatchObject({ status, body: { status } });
});

test("the answer 'offline' ends the request, and 'invalid-response' does not pass the schema", async () => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: "offline" });
  await expect(ask(libraryRoute)).rejects.toBeInstanceOf(TypeError);

  await applyLibraryMock({ library: "invalid-response" });
  const { status, body } = await ask(libraryRoute);

  expect(status).toBe(200);
  expect(LibraryResponseDto.safeParse(body).success).toBe(false);
});

test("a signed-out session gets the 401 of the server, whatever the mock names", async () => {
  await applyLibraryMock({ library: mockFilledLibrary });

  await expect(ask(libraryRoute)).resolves.toMatchObject({ status: 401, body: { code: "NotSignedIn" } });
});

test("a late answer is the one the mock named when the request arrived", async () => {
  const { held } = await askHeld({ late: mockFilledLibrary });
  await applyAccountMock({ session: "signed-in-as-another" });
  await applyLibraryMock({ library: "empty" });
  const second = await ask(libraryRoute);

  releaseHeldLibraryRequests();

  await expect(held).resolves.toEqual({ status: 200, body: mockFilledLibrary });
  expect(second.body).not.toEqual(mockFilledLibrary);
});

test("a reset answers a held request, counts from zero and answers an empty library again", async () => {
  const { held } = await askHeld("loading");

  resetMockScenarios();

  await expect(held).resolves.toEqual({ status: 200, body: mockEmptyLibrary });
  expect(libraryReads()).toBe(0);
  await applyAccountMock({ session: "signed-in" });
  await expect(ask(libraryRoute)).resolves.toEqual({ status: 200, body: mockEmptyLibrary });
});

/**
 * Sends a change to the mock worker that answers with a body.
 *
 * @param method - The method of the route.
 * @param route - The route under the one of the library.
 * @param body - The body of the request.
 * @returns The status and the body of the answer.
 */
const send = (method: "POST" | "PUT", route: string, body: object) =>
  ask(`/api/library/${route}`, {
    method,
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });

const saveProfile = (body: object) => send("PUT", "profile", body);

const sentProfile = { libraryId: mockEmptyLibrary.libraryId, fullName: "Ada Pérez" };

test("an accepted profile is in the next library, with a version that grows", async () => {
  await applyAccountMock({ session: "signed-in" });

  const first = await saveProfile(sentProfile);
  const second = await saveProfile({ ...sentProfile, location: "Lisbon", version: 1 });
  const { body } = await ask(libraryRoute);

  expect(first).toEqual({ status: 200, body: { version: 1, fullName: "Ada Pérez", location: null } });
  expect(second.body).toEqual({ version: 2, fullName: "Ada Pérez", location: "Lisbon" });
  expect(body).toEqual({ ...mockEmptyLibrary, profile: second.body });
  expect(sentLibraryRequests().map(({ body: sent }) => sent)).toEqual([
    sentProfile,
    { ...sentProfile, location: "Lisbon", version: 1 },
  ]);
});

test("a refused profile, a late refusal and the call of a visitor store nothing", async () => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ calls: { saveProfile: "ItemChanged" } });
  const refused = await saveProfile(sentProfile);
  await applyLibraryMock({ calls: { saveProfile: { late: "NotFound" } } });
  const held = saveProfile(sentProfile);
  await expect.poll(() => sentLibraryRequests().length).toBe(2);
  releaseHeldLibraryRequests();
  const late = await held;
  await applyAccountMock({ session: "signed-out" });
  const ofVisitor = await saveProfile(sentProfile);
  await applyAccountMock({ session: "signed-in" });

  expect([refused.status, late.status, ofVisitor.status]).toEqual([409, 404, 401]);
  expect((await ask(libraryRoute)).body).toEqual(mockEmptyLibrary);
});

/**
 * Calls a route of an item with a version, in the body or in the query.
 */
const changeItem = async (method: "PUT" | "DELETE", route: string, version: number, values?: object) => {
  const { status } = await fetch(`/api/library/${route}${values === undefined ? `?version=${String(version)}` : ""}`, {
    method,
    headers: { "Content-Type": "application/json" },
    ...(values === undefined ? {} : { body: JSON.stringify({ ...values, version }) }),
  });
  return status;
};

test.for([
  { kind: "contacts", id: mockFilledLibrary.contacts[0]?.id, values: { type: "Email", value: "grace@example.test" } },
  { kind: "jobs", id: mockFilledLibrary.jobs[0]?.id, values: { company: "Sample Labs" } },
  { kind: "roles", id: mockFilledLibrary.jobs[0]?.roles[0]?.id, values: { title: "Engineer", start: "2019" } },
  {
    kind: "bullets",
    id: mockFilledLibrary.jobs[0]?.roles[0]?.bullets[0]?.id,
    values: { runs: [{ text: "Led a team", bold: false }] },
  },
])("an edit and a deletion of $kind need the version of the stored item", async ({ kind, id, values }) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary });
  const route = `${kind}/${String(id)}`;

  const refused = [await changeItem("PUT", route, 2, values), await changeItem("DELETE", route, 2)];
  const { body } = await ask(libraryRoute);
  const accepted = [await changeItem("PUT", route, 1, values), await changeItem("DELETE", route, 2)];

  expect(refused).toEqual([409, 409]);
  expect(body).toEqual(mockFilledLibrary);
  expect(accepted).toEqual([200, 204]);
});

test("a profile needs the version of the stored one, and none while there is none", async () => {
  await applyAccountMock({ session: "signed-in" });
  const early = await saveProfile({ ...sentProfile, version: 1 });
  await applyLibraryMock({ library: mockFilledLibrary });

  const missing = await saveProfile(sentProfile);
  const old = await saveProfile({ ...sentProfile, version: 7 });

  expect([early, missing, old].map(({ body }) => body)).toMatchObject(
    Array.from({ length: 3 }, () => ({ status: 409, code: "ItemChanged" })),
  );
  expect((await ask(libraryRoute)).body).toEqual(mockFilledLibrary);
});

const { libraryId, skillGroups, customSections, contacts } = mockFilledLibrary;

const toolsId = "01980000-0000-7000-8000-0000000000a1";

const emptyGroupId = "01980000-0000-7000-8000-0000000000a2";

const sectionId = "01980000-0000-7000-8000-0000000000c1";

const unknownId = "01980000-0000-7000-8000-0000000000ee";

/**
 * Signs in and puts a library in place: the filled one with a second, empty group of skills, and the lists of the test.
 */
const startWith = async (lists: Partial<LibraryResponseDto> = {}) => {
  const [tools] = skillGroups;
  const emptyGroup = { id: emptyGroupId, version: 1, createdAt: mockCreatedAt, name: "Boats", skills: [] };
  const library = { ...mockFilledLibrary, skillGroups: [...(tools ? [tools] : []), emptyGroup], ...lists };
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library });
  return library;
};

const libraryNow = async () => LibraryResponseDto.parse((await ask(libraryRoute)).body);

const skillsNow = async () => (await libraryNow()).skillGroups.map(({ skills }) => skills.map(({ name }) => name));

test("a skill goes into the group its address names, and an order changes that group alone", async () => {
  await startWith();

  const { body } = await send("POST", `skill-groups/${emptyGroupId}/skills`, { name: "  Knots \t and   bends " });
  const ids = skillGroups.flatMap(({ skills }) => skills.map(({ id }) => id)).toReversed();
  await fetch(`/api/library/skill-groups/${toolsId}/skills/order`, { method: "PUT", body: JSON.stringify({ ids }) });

  expect(body).toMatchObject({ version: 1, name: "Knots and bends" });
  expect(await skillsNow()).toEqual([["Woodcarving", "Soldering"], ["Knots and bends"]]);
});

test("an edit of a group or a section keeps what stands in it, and a deletion takes it along", async () => {
  await startWith();

  const group = await send("PUT", `skill-groups/${toolsId}`, { version: 1, name: "Hand tools" });
  const section = await send("PUT", `custom-sections/${sectionId}`, { version: 1, title: "Neighbours" });
  const deleted = [
    await changeItem("DELETE", `skill-groups/${toolsId}`, 2),
    await changeItem("DELETE", `custom-sections/${sectionId}`, 2),
  ];

  expect(group.body).toEqual({ ...skillGroups[0], version: 2, name: "Hand tools" });
  expect(section.body).toEqual({ ...customSections[0], version: 2, title: "Neighbours" });
  expect(deleted).toEqual([204, 204]);
  const { customSections: sectionsLeft } = await libraryNow();
  expect([await skillsNow(), sectionsLeft]).toEqual([[[]], []]);
});

test("an edit that changes nothing keeps the version", async () => {
  const { spokenLanguages, profile } = await startWith();
  const [language] = spokenLanguages;
  const values = { name: " Portuguese ", level: "B2" };

  const same = await send("PUT", `spoken-languages/${language?.id ?? ""}`, { version: 1, ...values });
  const sameProfile = await saveProfile({ libraryId, ...profile });

  expect([same.body, sameProfile.body]).toEqual([language, profile]);
});

test.for([
  { what: "an add under a parent that is gone", method: "POST", route: `skill-groups/${unknownId}/skills` },
  { what: "an add to another library", method: "POST", route: "skill-groups", body: { libraryId: unknownId } },
  { what: "an edit of an item that is gone", method: "PUT", route: `skills/${unknownId}`, body: { version: 1 } },
  {
    what: "an order with an item that is gone",
    method: "PUT",
    route: "skill-groups/order",
    body: { ids: [toolsId, unknownId] },
  },
] as const)("$what is not found", async ({ method, route, ...rest }) => {
  const library = await startWith();

  const answer = await send(method, route, { name: "Knots", ...("body" in rest ? rest.body : {}) });

  expect(answer).toMatchObject({ status: 404, body: { code: "NotFound" } });
  expect(await libraryNow()).toEqual(library);
});

test("an order that leaves an item of the list out is refused, and so is one that is no order", async () => {
  await startWith();
  const order = (ids: readonly string[]) => send("PUT", "skill-groups/order", { ids });

  const part = await order([toolsId]);
  const none = [await order([]), await order([toolsId, toolsId])];

  expect(part).toMatchObject({ status: 409, body: { code: "OrderChanged" } });
  expect(none.map(({ body }) => body)).toMatchObject(
    Array.from({ length: 2 }, () => ({ code: "ValidationFailed", errors: [{ field: "ids", code: "Invalid" }] })),
  );
});

const skillsOf = (group: number, count: number) =>
  Array.from({ length: count }, (_, number) => ({
    id: `01980000-0000-7000-8000-${String(group).padStart(6, "0")}${String(number).padStart(6, "0")}`,
    version: 1,
    createdAt: mockCreatedAt,
    name: "Knots",
  }));

test("a list holds 200 items and a library 2,000, those of every kind together", async () => {
  const base = { ...mockEmptyLibrary, contacts };
  const groups = Array.from({ length: 10 }, (_, number) => ({
    id: `01980000-0000-7000-8000-0000000010${String(number).padStart(2, "0")}`,
    version: 1,
    createdAt: mockCreatedAt,
    name: "Boats",
    skills: skillsOf(number + 1, number === 9 ? 187 : 200),
  }));
  await startWith({ ...base, skillGroups: groups });
  const addTo = (group: number) => send("POST", `skill-groups/${groups[group]?.id ?? ""}/skills`, { name: "Knots" });

  const full = await addTo(0);
  const last = await addTo(9);
  const overfull = await addTo(9);

  expect(full).toMatchObject({ status: 409, body: { code: "ListFull" } });
  expect(last.status).toBe(200);
  expect(overfull).toMatchObject({ status: 409, body: { code: "LibraryFull" } });
});

const long = (length: number): string => "a".repeat(length);

const runOf = (text: string, link?: string) => ({ text, bold: false, ...(link === undefined ? {} : { link }) });

test.for([
  {
    route: "summaries",
    body: { label: long(201), runs: [runOf(" ")] },
    errors: [
      { field: "runs", code: "Required" },
      { field: "label", code: "TooLong", limit: 200 },
    ],
  },
  {
    route: "education",
    body: { start: "2020-13", runs: [runOf(long(2001))] },
    errors: [
      { field: "qualification", code: "Required" },
      { field: "institution", code: "Required" },
      { field: "start", code: "Invalid" },
      { field: "runs", code: "TooLong", limit: 2000 },
    ],
  },
  {
    route: "spoken-languages",
    body: { name: " " },
    errors: [
      { field: "name", code: "Required" },
      { field: "level", code: "Invalid" },
    ],
  },
  {
    route: "projects",
    body: { name: "Tide table", link: long(1001), start: "2020-05", end: "2020-04", runs: [runOf("Map", long(1001))] },
    errors: [
      { field: "link", code: "TooLong", limit: 1000 },
      { field: "end", code: "Invalid" },
      { field: "runs.link", code: "TooLong", limit: 1000 },
    ],
  },
  {
    route: "certifications",
    body: { name: "Radio licence", issuer: long(201), issued: "2021", expires: "2020" },
    errors: [
      { field: "issuer", code: "TooLong", limit: 200 },
      { field: "expires", code: "Invalid" },
    ],
  },
  { route: "skill-groups", body: {}, errors: [{ field: "name", code: "Required" }] },
  { route: `skill-groups/${toolsId}/skills`, body: {}, errors: [{ field: "name", code: "Required" }] },
  { route: "custom-sections", body: {}, errors: [{ field: "title", code: "Required" }] },
  {
    route: `custom-sections/${sectionId}/items`,
    body: { subtitle: long(201), runs: Array.from({ length: 81 }, () => runOf("a")) },
    errors: [
      { field: "title", code: "Required" },
      { field: "subtitle", code: "TooLong", limit: 200 },
      { field: "runs", code: "TooLong", limit: 80 },
    ],
  },
  {
    route: `custom-sections/${sectionId}/items`,
    body: { title: "Harbour day", runs: ["a", "b", "c"].map((text) => runOf(long(400) + text, long(1000))) },
    errors: [{ field: "runs", code: "TooLong", limit: 4000 }],
  },
  {
    route: "jobs",
    body: { role: { end: "2020" } },
    errors: [
      { field: "company", code: "Required" },
      { field: "role.title", code: "Required" },
      { field: "role.start", code: "Required" },
    ],
  },
])("an add to $route with values that break the rules names each field", async ({ route, body, errors }) => {
  const library = await startWith();

  const answer = await send("POST", route, { libraryId, ...body });

  expect(answer).toMatchObject({ status: 400, body: { code: "ValidationFailed", errors } });
  expect(await libraryNow()).toEqual(library);
});

test("a held call that its library accepted stays accepted when the test puts another library in place", async () => {
  await startWith();
  await applyLibraryMock({ calls: { orderSkillGroups: "loading" } });
  const held = fetch("/api/library/skill-groups/order", {
    method: "PUT",
    body: JSON.stringify({ ids: [emptyGroupId, toolsId] }),
  });
  await expect.poll(() => sentLibraryRequests().length).toBe(1);
  await applyLibraryMock({ library: mockFilledLibrary });

  releaseHeldLibraryRequests();

  expect((await held).status).toBe(204);
  expect(await libraryNow()).toEqual(mockFilledLibrary);
});
