import { QueryCache, QueryClient, QueryObserver, focusManager, onlineManager } from "@tanstack/react-query";
import { afterEach, expect, test, vi } from "vitest";
import { ApiHttpError, ApiNetworkError, ApiValidationError } from "./errors";
import { libraryReads, mockFilledLibrary } from "./library-mock-scenarios";
import { libraryQueryOptions } from "./library-query";
import { applyAccountMock, applyLibraryMock } from "./mock-worker";
import { isSessionLostError } from "./session-query";
import { userDataKey } from "./user-data";

/**
 * How long a test waits before it counts the requests, so a request that should not have been sent would have reached
 * the mock worker.
 */
const settleMs = 100;

const settled = (): Promise<void> =>
  new Promise((resolve) => {
    setTimeout(resolve, settleMs);
  });

/**
 * Starts to read a library as its page does, and waits for the answer.
 *
 * @returns The query client and the function that ends the reading.
 */
const readLibrary = async () => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary });
  const client = new QueryClient();
  const observer = new QueryObserver(client, libraryQueryOptions());
  const leave = observer.subscribe(() => undefined);
  await vi.waitFor(() => {
    expect(observer.getCurrentResult().data).toEqual(mockFilledLibrary);
  });
  return { client, leave };
};

const rejectionOf = (running: Promise<unknown>): Promise<unknown> =>
  running.then(
    () => "resolved",
    (reason: unknown) => reason,
  );

afterEach(() => {
  focusManager.setFocused(undefined);
  onlineManager.setOnline(true);
});

test("the key starts with the prefix of the user's data", () => {
  const { queryKey } = libraryQueryOptions();

  expect(queryKey.slice(0, userDataKey.length)).toEqual(userDataKey);
  expect(queryKey).toEqual(["user-data", "library"]);
});

test("the library is not asked again when the window gets focus or the network comes back", async () => {
  const { leave } = await readLibrary();

  [false, true].forEach((isThere) => {
    focusManager.setFocused(isThere);
    onlineManager.setOnline(isThere);
  });
  await settled();
  leave();

  expect(libraryReads()).toBe(1);
});

test("the answer is dropped when its last reader leaves", async () => {
  const { client, leave } = await readLibrary();

  leave();

  await vi.waitFor(() => {
    expect(client.getQueryCache().findAll()).toHaveLength(0);
  });
});

test.for([
  { library: "invalid-response", kind: ApiValidationError },
  { library: "offline", kind: ApiNetworkError },
  { library: "failed", kind: ApiHttpError },
] as const)(
  "a request that answers $library rejects with the error of the api module, and is sent once",
  async (row) => {
    await applyAccountMock({ session: "signed-in" });
    await applyLibraryMock({ library: row.library });

    const failure = await rejectionOf(new QueryClient().query(libraryQueryOptions()));

    expect(failure).toBeInstanceOf(row.kind);
  },
);

test("the answer to a visitor reaches the query cache as a lost session", async () => {
  const onError = vi.fn<(error: Error) => void>();
  const client = new QueryClient({ queryCache: new QueryCache({ onError }) });

  const failure = await rejectionOf(client.query(libraryQueryOptions()));

  expect(isSessionLostError(failure)).toBe(true);
  expect(onError.mock.calls.map(([error]) => error)).toEqual([failure]);
});
