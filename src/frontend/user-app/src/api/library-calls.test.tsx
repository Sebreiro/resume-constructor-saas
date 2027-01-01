import { MutationCache, QueryClient, QueryClientProvider, QueryObserver } from "@tanstack/react-query";
import type { PropsWithChildren } from "react";
import { expect, onTestFinished, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import { ApiHttpError } from "./errors";
import { readLibraryAside, showStoredLibrary, useAddContact, useEditContact, useSaveProfile } from "./library-calls";
import {
  libraryReads,
  mockEmptyLibrary,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
} from "./library-mock-scenarios";
import type { LibraryMock } from "./library-mock-scenarios";
import { libraryQueryOptions } from "./library-query";
import { applyAccountMock, applyLibraryMock } from "./mock-worker";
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
  const { client, save, readsAgain, unmount } = await renderCall();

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
  const { id } = add.item;
  const edit = await edited.call({ contactId: id, data: { version: 1, ...values, value: "+351 900 000 001" } });

  const stored = { id, version: 2, type: "Phone", value: "+351 900 000 001", label: null };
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

test("reads the library aside and leaves the one on the page alone", async () => {
  const { client } = await renderCall();
  await applyLibraryMock({ library: mockFilledLibrary });

  await expect(readLibraryAside(client)).resolves.toEqual(mockFilledLibrary);

  expect(client.getQueryData(libraryKey)).toEqual(mockEmptyLibrary);
  await expect.poll(() => client.getQueryCache().getAll().length).toBe(2);
});

test.for([
  { answer: "a library that came in time", newer: undefined, shown: mockFilledLibrary },
  {
    answer: "a library that is older than the one on the page",
    newer: { ...mockEmptyLibrary, jobs: mockFilledLibrary.jobs },
    shown: { ...mockEmptyLibrary, jobs: mockFilledLibrary.jobs },
  },
])("after a change without an answer the page shows the right library: $answer", async ({ newer, shown }) => {
  const { client, readsAgain } = await renderCall();
  await applyLibraryMock({ library: { late: mockFilledLibrary } });

  const running = showStoredLibrary(client);
  await expect.poll(readsAgain).toBe(1);
  if (newer !== undefined) {
    client.setQueryData(libraryKey, newer);
  }
  releaseHeldLibraryRequests();
  await running;

  expect(client.getQueryData(libraryKey)).toEqual(shown);
});
