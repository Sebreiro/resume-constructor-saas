import { expect, test } from "vitest";
import { mockEmptyLibrary, mockFilledLibrary } from "./library-mock-scenarios";
import { applyAccountMock, applyLibraryMock, applyResumesMock } from "./mock-worker";
import { mockResumes, releaseHeldResumeRequests, resumeReads, sentResumeRequests } from "./resume-mock-scenarios";

const [filled, fresh] = mockResumes;

const { libraryId, contacts, jobs, customSections } = mockFilledLibrary;

const contactIds = contacts.map(({ id }) => id);

const [job] = jobs;

const [ownSection] = customSections;

const unknownId = "01980000-0000-7000-8000-0000000009ff";

const fixedSections = [
  "Summaries",
  "WorkExperience",
  "Education",
  "Skills",
  "Languages",
  "Projects",
  "Certifications",
] as const;

const everySection = [
  ...fixedSections.map((section) => ({ section })),
  ...customSections.map(({ id }) => ({ itemId: id })),
];

/** Sends one request to the API of the resumes as the client does, and reads its answer. */
const send = async (method: string, route: string, body?: object) => {
  const response = await fetch(`/api/resumes${route}`, { method, ...(body ? { body: JSON.stringify(body) } : {}) });
  const text = await response.text();
  return { status: response.status, body: text === "" ? undefined : (JSON.parse(text) as unknown) };
};

const startWith = async (resumes = mockResumes): Promise<void> => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary });
  await applyResumesMock({ resumes });
};

const tick = (itemIds: readonly string[], isShown = true) =>
  send("PUT", `/${fresh.id}/items/shown`, { isShown, itemIds });

const order = (itemIds: readonly string[]) => send("PUT", `/${fresh.id}/items/order`, { itemIds });

test("with no mock applied a user has an empty list, and a visitor gets the refusal of the server", async () => {
  const visitor = await send("GET", "");
  await applyAccountMock({ session: "signed-in" });
  const user = await send("GET", "");

  expect(visitor).toMatchObject({ status: 401, body: { code: "NotSignedIn" } });
  expect(user).toEqual({ status: 200, body: { libraryId: mockEmptyLibrary.libraryId, resumes: [] } });
  expect(resumeReads()).toEqual({ list: 2, resume: 0 });
});

test("the list names each resume without its rows, under the id of the library of the session", async () => {
  await startWith();
  await applyAccountMock({ session: "signed-in-as-another" });
  await applyLibraryMock({ library: "empty" });

  const { body } = await send("GET", "");

  const named = mockResumes.map(({ id, name, version, createdAt }) => ({ id, name, version, createdAt }));
  expect(body).toEqual({ libraryId: "01980000-0000-7000-8000-000000000002", resumes: named });
});

test("the order of items and the resume itself are two routes", async () => {
  await startWith();

  const ordered = await order(contactIds.toReversed());
  const renamed = await send("PUT", `/${fresh.id}`, { version: 1, name: "Harbour  plans " });
  const read = await send("GET", `/${fresh.id}`);

  const items = contactIds.map((itemId, index) => ({ itemId, position: contactIds.length - index }));
  expect(ordered).toEqual({
    status: 200,
    body: { ...fresh, revision: 2, items: expect.arrayContaining(items) as unknown },
  });
  expect(renamed).toMatchObject({ status: 200, body: { name: "Harbour plans", version: 2, revision: 3 } });
  expect(read.body).toEqual(renamed.body);
  expect(sentResumeRequests().map(({ operation }) => operation)).toEqual(["orderResumeItems", "renameResume"]);
});

test("a tick, an order and a name that change nothing raise nothing", async () => {
  await startWith();
  const sections = { sections: everySection };
  const first = [
    await tick([job?.id ?? ""]),
    await order(contactIds),
    await send("PUT", `/${fresh.id}/sections/order`, sections),
  ];

  const again = [
    await tick([job?.id ?? ""]),
    await order(contactIds),
    await send("PUT", `/${fresh.id}/sections/order`, sections),
    await send("PUT", `/${fresh.id}`, { version: 1, name: fresh.name }),
  ];

  expect(first.map(({ body }) => body)).toMatchObject([{ revision: 2 }, { revision: 3 }, { revision: 4 }]);
  expect(again.map(({ body }) => body)).toEqual(Array.from({ length: 4 }, () => first[2]?.body));
});

test("a tick is taken back, and keeps the place of the item", async () => {
  await startWith();

  const { body } = await send("PUT", `/${filled.id}/items/shown`, { isShown: false, itemIds: [contactIds[0]] });

  expect(body).toEqual({
    ...filled,
    revision: 4,
    items: filled.items.map((row) => (row.itemId === contactIds[0] ? { ...row, isShown: false } : row)),
  });
});

test("the order of the sections places the fixed and the own ones", async () => {
  await startWith();
  const places = everySection.toReversed();

  const { body } = await send("PUT", `/${fresh.id}/sections/order`, { sections: places });

  expect(body).toMatchObject({
    items: [{ itemId: ownSection?.id, position: customSections.length }],
    sections: fixedSections.map((section, index) => ({ section, position: places.length - index })),
  });
});

const invalid = (field: string) => ({ status: 400, body: { errors: [{ field, code: "Invalid" }] } });

const tooLong = (field: string, limit: number) => ({
  status: 400,
  body: { errors: [{ field, code: "TooLong", limit }] },
});

const notFound = { status: 404, body: { code: "NotFound" } };

const changedOrder = { status: 409, body: { code: "OrderChanged" } };

const ids = (count: number): readonly string[] =>
  Array.from({ length: count }, (_, number) => `01980000-0000-7000-8000-${String(number).padStart(12, "0")}`);

test.for([
  {
    what: "a tick of an unknown item",
    route: "items/shown",
    body: { isShown: true, itemIds: [unknownId] },
    end: notFound,
  },
  { what: "a tick of nothing", route: "items/shown", body: { isShown: true, itemIds: [] }, end: invalid("itemIds") },
  {
    what: "a tick of 501 items",
    route: "items/shown",
    body: { isShown: true, itemIds: ids(501) },
    end: tooLong("itemIds", 500),
  },
  { what: "an order without an item", route: "items/order", body: { itemIds: contactIds.slice(1) }, end: changedOrder },
  {
    what: "an order of two lists",
    route: "items/order",
    body: { itemIds: [...contactIds, job?.id] },
    end: changedOrder,
  },
  { what: "an order with an unknown item", route: "items/order", body: { itemIds: [unknownId] }, end: notFound },
  {
    what: "an order of items that names an own section",
    route: "items/order",
    body: { itemIds: customSections.map(({ id }) => id) },
    end: notFound,
  },
  {
    what: "an order that names an item twice",
    route: "items/order",
    body: { itemIds: [job?.id, job?.id] },
    end: invalid("itemIds"),
  },
  {
    what: "an order of the sections without one",
    route: "sections/order",
    body: { sections: everySection.slice(1) },
    end: changedOrder,
  },
  {
    what: "an order of the sections with an item that is none",
    route: "sections/order",
    body: { sections: [...everySection, { itemId: job?.id }] },
    end: notFound,
  },
  {
    what: "a place that names no section",
    route: "sections/order",
    body: { sections: [...everySection, {}] },
    end: invalid("sections"),
  },
])("$what is refused and changes nothing", async ({ route, body, end }) => {
  await startWith();

  const answer = await send("PUT", `/${fresh.id}/${route}`, body);

  expect(answer).toMatchObject(end);
  expect((await send("GET", `/${fresh.id}`)).body).toEqual(fresh);
});

test("while the library fails, no id of an item is checked", async () => {
  await startWith();
  await applyLibraryMock({ library: "failed" });

  const ends = [
    await tick([unknownId]),
    await order([unknownId]),
    await send("PUT", `/${fresh.id}/sections/order`, { sections: everySection }),
  ];

  expect(ends.map(({ status }) => status)).toEqual([200, 200, 200]);
});

test("a new resume is the first of the list, and holds nothing", async () => {
  await startWith();

  const { status, body } = await send("POST", "", { libraryId, name: "  Tech lead " });
  const list = await send("GET", "");

  expect({ status, body }).toMatchObject({
    status: 200,
    body: { name: "Tech lead", version: 1, revision: 1, items: [], sections: [] },
  });
  expect(list.body).toMatchObject({ resumes: [{ name: "Tech lead" }, { id: filled.id }, { id: fresh.id }] });
});

test("a creation is refused for a wrong name, for another library and for one resume too many", async () => {
  await startWith();
  const create = (name: string, library = libraryId) => send("POST", "", { libraryId: library, name });

  const ends = [await create(" "), await create("a".repeat(201)), await create("Tech lead", unknownId)];
  await applyResumesMock({ resumes: ids(200).map((id) => ({ ...fresh, id })) });
  const full = await create("Tech lead");

  expect([...ends, full]).toMatchObject([
    { status: 400, body: { errors: [{ field: "name", code: "Required" }] } },
    tooLong("name", 200),
    notFound,
    { status: 409, body: { code: "ListFull" } },
  ]);
});

test("a rename and a deletion compare the version, and a deleted resume is gone", async () => {
  await startWith();

  const older = [
    await send("PUT", `/${filled.id}`, { version: 2, name: "Chief engineer" }),
    await send("DELETE", `/${filled.id}?version=2`),
  ];
  const nameless = await send("PUT", `/${filled.id}`, { version: 1, name: null });
  const deleted = await send("DELETE", `/${filled.id}?version=1`);
  const after = [
    await send("DELETE", `/${filled.id}?version=1`),
    await send("PUT", `/${filled.id}`, { version: 1, name: "Chief engineer" }),
    await send("GET", `/${filled.id}`),
  ];

  expect(older.map(({ body }) => body)).toMatchObject([{ code: "ItemChanged" }, { code: "ItemChanged" }]);
  expect(nameless.status).toBe(400);
  expect(deleted).toEqual({ status: 204, body: undefined });
  expect(after).toMatchObject([notFound, notFound, notFound]);
  expect((await send("GET", "")).body).toMatchObject({ resumes: [{ id: fresh.id }] });
  expect(sentResumeRequests()[1]).toEqual({ operation: "deleteResume", id: filled.id, version: 2 });
});

test("a held read gives the resume of the moment it was sent, and one route is released alone", async () => {
  await startWith();
  await applyResumesMock({ calls: { getResume: "loading", showResumeItems: { late: "RateLimited" } } });
  const read = send("GET", `/${fresh.id}`);
  const refused = tick([job?.id ?? ""]);
  await expect.poll(() => [resumeReads().resume, sentResumeRequests().length]).toEqual([1, 1]);
  await order(contactIds);

  releaseHeldResumeRequests("getResume");
  const early = await read;
  await applyResumesMock({ calls: { getResume: "ok" } });
  const later = await send("GET", `/${fresh.id}`);
  releaseHeldResumeRequests();

  expect(early.body).toEqual(fresh);
  expect(later.body).toMatchObject({ revision: 2 });
  expect((await refused).status).toBe(429);
});
