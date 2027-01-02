import {
  CancelledError,
  MutationCache,
  onlineManager,
  QueryClient,
  QueryClientProvider,
  QueryObserver,
} from "@tanstack/react-query";
import type { PropsWithChildren } from "react";
import { expect, onTestFinished, test, vi } from "vitest";
import { renderHook } from "vitest-browser-react";
import { ApiHttpError, ApiNetworkError } from "./errors";
import {
  readStoredLibrary,
  showStoredLibrary,
  useAddBullet,
  useAddContact,
  useAddJob,
  useAddRole,
  useDeleteBullet,
  useDeleteContact,
  useDeleteJob,
  useDeleteRole,
  useEditBullet,
  useEditContact,
  useEditJob,
  useEditRole,
  useOrderBullets,
  useOrderContacts,
  useOrderJobs,
  useOrderRoles,
  useSaveProfile,
} from "./library-calls";
import {
  libraryReads,
  mockEmptyLibrary,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
} from "./library-mock-scenarios";
import type { LibraryMock } from "./library-mock-scenarios";
import { libraryQueryOptions } from "./library-query";
import { applyAccountMock, applyLibraryMock, endConnectionWithTheAnswer } from "./mock-worker";
import { isSessionLostError, markSessionStale, sessionQueryOptions } from "./session-query";
import { dropUserData } from "./user-data";

const { queryKey: libraryKey } = libraryQueryOptions();

const data = { libraryId: mockEmptyLibrary.libraryId, fullName: "Ada Pérez", location: "Lisbon", version: 1 };

/**
 * Renders a call that changes the library, with a page that shows the library and the session beside it, as the app
 * has them. The query client follows the rule of the app for an answer that says the session is lost.
 *
 * @param useCall - The hook of the call.
 * @param mock - The state of the library API.
 * @returns The query client, the call, and how many requests for the library came after the page had its first one.
 */
const renderCallOf = async <Call,>(useCall: () => Call, mock: LibraryMock = {}) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock(mock);
  const client: QueryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
    mutationCache: new MutationCache({
      onError: (error) => {
        if (isSessionLostError(error)) {
          void markSessionStale(client);
        }
      },
    }),
  });
  onTestFinished(new QueryObserver(client, sessionQueryOptions()).subscribe(() => undefined));
  onTestFinished(new QueryObserver(client, libraryQueryOptions()).subscribe(() => undefined));
  await expect.poll(() => client.getQueryData(libraryKey)).toBeDefined();
  const readsBefore = libraryReads();
  const wrapper = (props: PropsWithChildren) => <QueryClientProvider client={client} {...props} />;
  const { result, unmount } = await renderHook(useCall, { wrapper });

  return { client, unmount, call: result.current, readsAgain: () => libraryReads() - readsBefore };
};

/**
 * Renders the call that saves a profile as {@link renderCallOf} does.
 */
const renderCall = async (mock: LibraryMock = {}) => {
  const { call, ...rendered } = await renderCallOf(useSaveProfile, mock);
  return { ...rendered, save: () => call({ data }) };
};

const errorOf = (running: Promise<unknown>): Promise<unknown> =>
  running.then(
    () => undefined,
    (reason: unknown) => reason,
  );

test("sends the profile once, and reads the library again", async () => {
  const stored = { version: 1, fullName: "Ada King", location: null };
  const { client, save, readsAgain, unmount } = await renderCall({
    library: { ...mockEmptyLibrary, profile: stored },
  });

  const change = await save();

  const profile = { version: 2, fullName: "Ada Pérez", location: "Lisbon" };
  const library = { ...mockEmptyLibrary, profile };
  expect(change).toEqual({ kind: "saved", item: profile, library });
  expect(client.getQueryData(libraryKey)).toEqual(library);
  expect(sentLibraryRequests()).toEqual([{ operation: "saveProfile", body: data }]);
  expect(readsAgain()).toBe(1);
  await unmount();
  await expect.poll(() => client.getMutationCache().getAll()).toEqual([]);
});

test("adds a contact at the end and edits it with the version the user saw", async () => {
  const { libraryId, contacts } = mockFilledLibrary;
  const added = await renderCallOf(useAddContact, { library: mockFilledLibrary });
  const edited = await renderCallOf(useEditContact);
  const values = { type: "Phone", value: "+351 900 000 000" } as const;

  const add = await added.call({ data: { libraryId, ...values } });
  const { id, createdAt } = add.item;
  const edit = await edited.call({ contactId: id, data: { version: 1, ...values, value: "+351 900 000 001" } });

  const stored = { id, version: 2, createdAt, type: "Phone", value: "+351 900 000 001", label: null };
  expect(add).toMatchObject({ kind: "saved", library: { contacts: [...contacts, { ...values, id, version: 1 }] } });
  expect(edit).toEqual({
    kind: "saved",
    item: stored,
    library: { ...mockFilledLibrary, contacts: [...contacts, stored] },
  });
  expect(sentLibraryRequests()).toEqual([
    { operation: "addContact", body: { libraryId, ...values } },
    { operation: "editContact", id, body: { version: 1, type: "Phone", value: "+351 900 000 001" } },
  ]);
});

test("tells a save that could not be read again from a save that failed", async () => {
  const { save, readsAgain } = await renderCall();

  await applyLibraryMock({ library: "NotFound" });
  await expect(save()).resolves.toMatchObject({ kind: "savedNotRead", item: { version: 2 } });
  expect(readsAgain()).toBe(1);
  await applyLibraryMock({ calls: { saveProfile: "failed" } });
  const failure = await errorOf(save());

  expect(failure).toBeInstanceOf(ApiHttpError);
  expect([sentLibraryRequests().length, readsAgain()]).toEqual([2, 1]);
});

test("hands on the code of a refusal", async () => {
  const { client, save, readsAgain } = await renderCall({
    library: mockFilledLibrary,
    calls: { saveProfile: "ItemChanged" },
  });

  const refusal = await errorOf(save());

  expect(refusal).toMatchObject({ status: 409, code: "ItemChanged" });
  expect(client.getQueryData(libraryKey)).toEqual(mockFilledLibrary);
  expect(readsAgain()).toBe(0);
});

test("rejects after a lost session once the session is known again", async () => {
  const { client, save } = await renderCall({ calls: { saveProfile: "NotSignedIn" } });
  await applyAccountMock({ session: "signed-in-as-another" });

  await errorOf(save());

  expect(client.getQueryData(sessionQueryOptions().queryKey)).toMatchObject({ email: "lin@example.test" });
});

test("counts a library that left the cache during the read as not read", async () => {
  const { client, save, readsAgain } = await renderCall({ library: mockFilledLibrary });
  await applyLibraryMock({ library: { late: mockFilledLibrary } });

  const running = save();
  await expect.poll(readsAgain).toBe(1);
  dropUserData(client);
  releaseHeldLibraryRequests();

  await expect(running).resolves.toMatchObject({ kind: "savedNotRead" });
});

test("deletes a contact with the version the user saw, and reads the library again", async () => {
  const { call } = await renderCallOf(useDeleteContact, { library: mockFilledLibrary });
  const [first, ...rest] = mockFilledLibrary.contacts;

  const change = await call({ contactId: first?.id ?? "", params: { version: 1 } });

  expect(change).toMatchObject({ kind: "saved", library: { ...mockFilledLibrary, contacts: rest } });
  expect(sentLibraryRequests()).toEqual([{ operation: "deleteContact", id: first?.id, version: 1 }]);
});

test("sends the order of the contacts and reads nothing after it", async () => {
  const { client, call, readsAgain } = await renderCallOf(useOrderContacts, { library: mockFilledLibrary });
  const ids = mockFilledLibrary.contacts.map(({ id }) => id).toReversed();

  await call({ data: { ids } });

  expect(sentLibraryRequests()).toEqual([{ operation: "orderContacts", body: { ids } }]);
  expect(readsAgain()).toBe(0);
  expect(client.getQueryData(libraryKey)).toEqual(mockFilledLibrary);
  await applyAccountMock({ session: "signed-in-as-another" });
  await applyLibraryMock({ calls: { orderContacts: "NotSignedIn" } });
  await errorOf(call({ data: { ids } }));
  expect(client.getQueryData(sessionQueryOptions().queryKey)).toMatchObject({ email: "lin@example.test" });
});

/**
 * Renders the four calls of one kind of item on one page.
 */
const renderCallsOf = <Add, Edit, Order, Delete>(
  useAdd: () => Add,
  useEdit: () => Edit,
  useOrder: () => Order,
  useDelete: () => Delete,
) =>
  renderCallOf(() => ({ add: useAdd(), edit: useEdit(), order: useOrder(), remove: useDelete() }), {
    library: mockFilledLibrary,
  });

const ids = {
  job: "01980000-0000-7000-8000-000000000021",
  role: "01980000-0000-7000-8000-000000000031",
  bullet: "01980000-0000-7000-8000-000000000041",
} as const;

const jobsOf = (client: QueryClient) => client.getQueryData(libraryKey)?.jobs ?? [];

test("adds a job with its first role, edits it, orders the jobs and deletes one", async () => {
  const { client, call, readsAgain } = await renderCallsOf(useAddJob, useEditJob, useOrderJobs, useDeleteJob);
  const { libraryId } = mockFilledLibrary;
  const role = { title: "Engineer", start: "2019" };

  const { item: added } = await call.add({ data: { libraryId, company: "Sample Labs", role } });
  const edited = await call.edit({ jobId: added.id, data: { version: 1, company: "Sample Labs Ltd" } });
  await call.order({ data: { ids: [added.id, ids.job] } });
  const deleted = await call.remove({ jobId: ids.job, params: { version: 1 } });

  const job = { ...added, version: 2, company: "Sample Labs Ltd" };
  expect(added.roles).toMatchObject([{ ...role, version: 1, bullets: [] }]);
  expect(edited).toMatchObject({ kind: "saved", item: job });
  expect(deleted).toMatchObject({ kind: "saved", library: { jobs: [job] } });
  expect(jobsOf(client)).toEqual([job]);
  expect(sentLibraryRequests()).toEqual([
    { operation: "addJob", body: { libraryId, company: "Sample Labs", role } },
    { operation: "editJob", id: added.id, body: { version: 1, company: "Sample Labs Ltd" } },
    { operation: "orderJobs", body: { ids: [added.id, ids.job] } },
    { operation: "deleteJob", id: ids.job, version: 1 },
  ]);
  expect(readsAgain()).toBe(3);
});

test("adds a role to its job, edits it, orders the roles and deletes one", async () => {
  const { client, call, readsAgain } = await renderCallsOf(useAddRole, useEditRole, useOrderRoles, useDeleteRole);
  const values = { title: "Engineer", start: "2019", end: "2021-02" };

  const { item: added } = await call.add({ jobId: ids.job, data: values });
  const edited = await call.edit({ roleId: added.id, data: { version: 1, title: "Engineer", start: "2019" } });
  await call.order({ jobId: ids.job, data: { ids: [added.id, ids.role] } });
  await call.remove({ roleId: ids.role, params: { version: 1 } });

  expect(added).toMatchObject({ ...values, version: 1, bullets: [] });
  expect(edited).toMatchObject({
    kind: "saved",
    item: { id: added.id, version: 2, createdAt: added.createdAt, end: null },
  });
  expect(jobsOf(client).map(({ roles }) => roles)).toEqual([[edited.item]]);
  expect(sentLibraryRequests()).toEqual([
    { operation: "addRole", id: ids.job, body: values },
    { operation: "editRole", id: added.id, body: { version: 1, title: "Engineer", start: "2019" } },
    { operation: "orderRoles", id: ids.job, body: { ids: [added.id, ids.role] } },
    { operation: "deleteRole", id: ids.role, version: 1 },
  ]);
  expect(readsAgain()).toBe(3);
});

test("adds a bullet to its role, edits it, orders the bullets and deletes one", async () => {
  const { client, call, readsAgain } = await renderCallsOf(
    useAddBullet,
    useEditBullet,
    useOrderBullets,
    useDeleteBullet,
  );
  const runs = [{ text: "Led a team", bold: true }];

  const { item: added } = await call.add({ roleId: ids.role, data: { runs } });
  const edited = await call.edit({ bulletId: added.id, data: { version: 1, runs: [{ text: "Led", bold: false }] } });
  await call.order({ roleId: ids.role, data: { ids: [added.id, ids.bullet] } });
  await call.remove({ bulletId: ids.bullet, params: { version: 1 } });

  expect(added).toMatchObject({ runs, version: 1 });
  expect(edited.item).toEqual({
    id: added.id,
    version: 2,
    createdAt: added.createdAt,
    runs: [{ text: "Led", bold: false }],
  });
  expect(jobsOf(client).flatMap(({ roles }) => roles.map(({ bullets }) => bullets))).toEqual([[edited.item]]);
  expect(sentLibraryRequests()).toEqual([
    { operation: "addBullet", id: ids.role, body: { runs } },
    { operation: "editBullet", id: added.id, body: { version: 1, runs: [{ text: "Led", bold: false }] } },
    { operation: "orderBullets", id: ids.role, body: { ids: [added.id, ids.bullet] } },
    { operation: "deleteBullet", id: ids.bullet, version: 1 },
  ]);
  expect(readsAgain()).toBe(3);
});

test("reads the stored library aside, tells the caller, and then puts it on the page", async () => {
  const { client } = await renderCall();
  await applyLibraryMock({ library: mockFilledLibrary });
  const shownAtRead: unknown[] = [];

  const library = await readStoredLibrary(client, () => {
    shownAtRead.push(client.getQueryData(libraryKey));
  });

  expect(library).toEqual(mockFilledLibrary);
  expect(shownAtRead).toEqual([mockEmptyLibrary]);
  expect(client.getQueryData(libraryKey)).toBe(library);
  await expect.poll(() => client.getQueryCache().getAll().length).toBe(2);
});

test("a read of the stored library that fails leaves the one on the page alone", async () => {
  const { client } = await renderCall();
  await applyLibraryMock({ library: "failed" });
  const onRead = vi.fn();

  const failure = await errorOf(readStoredLibrary(client, onRead));
  await showStoredLibrary(client);

  expect(failure).toBeInstanceOf(ApiHttpError);
  expect(onRead).not.toHaveBeenCalled();
  expect(client.getQueryState(libraryKey)).toMatchObject({ status: "success", data: mockEmptyLibrary });
});

test("never puts an older library over a newer one: the stored one is read once more", async () => {
  const { client, readsAgain } = await renderCall();
  await applyLibraryMock({ library: { late: mockEmptyLibrary } });
  const onRead = vi.fn();

  const running = readStoredLibrary(client, onRead);
  await expect.poll(readsAgain).toBe(1);
  await applyLibraryMock({ library: mockFilledLibrary });
  await client.refetchQueries({ queryKey: libraryKey, exact: true });
  releaseHeldLibraryRequests();

  await expect(running).resolves.toEqual(mockFilledLibrary);
  expect(client.getQueryData(libraryKey)).toEqual(mockFilledLibrary);
  expect([onRead.mock.calls.length, readsAgain()]).toEqual([1, 3]);
});

test("waits for a read of the page that started before the stored library is asked", async () => {
  const { client, readsAgain } = await renderCall();
  await applyLibraryMock({ library: { late: mockEmptyLibrary } });
  void client.refetchQueries({ queryKey: libraryKey, exact: true });
  await expect.poll(readsAgain).toBe(1);

  const running = readStoredLibrary(client);
  await applyLibraryMock({ library: mockFilledLibrary });
  releaseHeldLibraryRequests();
  await running;

  expect(client.getQueryData(libraryKey)).toEqual(mockFilledLibrary);
  expect(readsAgain()).toBe(2);
});

test("a page that was left gets no library and asks for none", async () => {
  const { client, readsAgain } = await renderCall();
  await applyLibraryMock({ library: { late: mockFilledLibrary } });
  const running = readStoredLibrary(client);
  await expect.poll(readsAgain).toBe(1);

  client
    .getQueryCache()
    .find({ queryKey: libraryKey })
    ?.observers.forEach((observer) => {
      observer.destroy();
    });
  releaseHeldLibraryRequests();
  await running;
  await showStoredLibrary(client);

  expect(client.getQueryData(libraryKey)).not.toEqual(mockFilledLibrary);
  expect(readsAgain()).toBe(1);
});

test("the stored library of a user whose data was dropped meanwhile does not come into the cache", async () => {
  const { client, readsAgain } = await renderCall();
  await applyLibraryMock({ library: { late: mockFilledLibrary } });
  const onRead = vi.fn();
  const running = errorOf(readStoredLibrary(client, onRead));
  await expect.poll(readsAgain).toBe(1);

  dropUserData(client);
  releaseHeldLibraryRequests();

  const failure = await running;
  expect(client.getQueryData(libraryKey)).toBeUndefined();
  expect(onRead).not.toHaveBeenCalled();
  expect(failure).toBeInstanceOf(CancelledError);
});

test("a read that is not sent, because the browser says that it has no connection, is no read", async () => {
  const { client, save } = await renderCall({ calls: { saveProfile: "loading" } });
  onTestFinished(() => {
    onlineManager.setOnline(true);
  });
  const running = save();
  await expect.poll(sentLibraryRequests).toHaveLength(1);

  await endConnectionWithTheAnswer();

  await expect(running).resolves.toMatchObject({ kind: "savedNotRead", item: { version: 2 } });
  expect(client.getQueryData(libraryKey)).toEqual(mockEmptyLibrary);
});

test("never puts a library on the page that is older than a read of the page that failed", async () => {
  const { client, readsAgain } = await renderCall();
  await applyLibraryMock({ library: { late: mockEmptyLibrary } });

  const running = readStoredLibrary(client);
  await expect.poll(readsAgain).toBe(1);
  await applyLibraryMock({ library: "NotFound" });
  await client.refetchQueries({ queryKey: libraryKey, exact: true });
  await applyLibraryMock({ library: mockFilledLibrary });
  releaseHeldLibraryRequests();

  await expect(running).resolves.toEqual(mockFilledLibrary);
  expect(client.getQueryData(libraryKey)).toEqual(mockFilledLibrary);
  expect(readsAgain()).toBe(3);
});

test("what is read beside the stored library comes with it, and a failure of it keeps both from the page", async () => {
  const { client } = await renderCall();
  await applyLibraryMock({ library: mockFilledLibrary });
  const onRead = vi.fn();

  const failure = await errorOf(readStoredLibrary(client, onRead, Promise.reject(new ApiNetworkError())));

  expect(failure).toBeInstanceOf(ApiNetworkError);
  expect([onRead.mock.calls.length, client.getQueryData(libraryKey)]).toEqual([0, mockEmptyLibrary]);

  await readStoredLibrary(client, onRead, Promise.resolve("beside"));

  expect(onRead.mock.calls).toEqual([["beside"]]);
  expect(client.getQueryData(libraryKey)).toEqual(mockFilledLibrary);
});

test("a user who leaves while a read of the page is waited for causes no further read", async () => {
  const { client, readsAgain } = await renderCall();
  await applyLibraryMock({ library: { late: mockFilledLibrary } });
  void client.refetchQueries({ queryKey: libraryKey, exact: true });
  await expect.poll(readsAgain).toBe(1);

  const running = errorOf(readStoredLibrary(client));
  dropUserData(client);
  releaseHeldLibraryRequests();

  expect(await running).toBeInstanceOf(CancelledError);
  await new Promise((resolve) => void setTimeout(resolve, 100));
  expect(readsAgain()).toBe(1);
});
