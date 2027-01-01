import { expect, test } from "vitest";
import { LibraryResponseDto } from "./generated/model/library-response-dto.zod";
import {
  libraryReads,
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

  const { profile, contacts, jobs } = LibraryResponseDto.parse(body);
  expect(body).toEqual(mockFilledLibrary);
  expect([profile, contacts[0], jobs[0]?.roles[0]?.bullets[0]]).not.toContain(undefined);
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

const profileRoute = "/api/library/profile";

/**
 * Sends a profile to the mock worker.
 *
 * @param body - The body of the request.
 * @returns The status and the body of the answer.
 */
const saveProfile = (body: object) =>
  ask(profileRoute, {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });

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
