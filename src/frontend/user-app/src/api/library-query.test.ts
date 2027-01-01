import { QueryCache, QueryClient, QueryObserver, focusManager, onlineManager } from "@tanstack/react-query";
import { afterEach, expect, onTestFinished, test, vi } from "vitest";
import { ApiHttpError, ApiNetworkError, ApiValidationError } from "./errors";
import { libraryReads, mockFilledLibrary } from "./library-mock-scenarios";
import { libraryQueryOptions } from "./library-query";
import { applyAccountMock, applyLibraryMock } from "./mock-worker";
import { isSessionLostError } from "./session-query";
import { userDataKey } from "./user-data";

/**
 * Waits as long as a request that should not have been sent would need to reach the mock worker.
 *
 * @returns A promise that settles after that time.
 */
const settled = () => new Promise<void>((resolve) => void setTimeout(resolve, 100));

/**
 * Starts to read a library as its page does, and waits for the answer. The client is mounted, as the provider of the
 * app does it: only then it hears of the focus and of the network.
 *
 * @returns The query client and the function that ends the reading.
 */
const readLibrary = async () => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary });
  const client = new QueryClient();
  client.mount();
  onTestFinished(() => {
    client.unmount();
  });
  const leave = new QueryObserver(client, libraryQueryOptions()).subscribe(() => undefined);
  await expect.poll(() => client.getQueryData(libraryQueryOptions().queryKey)).toEqual(mockFilledLibrary);
  return { client, leave };
};

const rejectionOf = (running: Promise<unknown>) => running.catch((reason: unknown) => reason);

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

  onlineManager.setOnline(false);
  focusManager.setFocused(false);
  onlineManager.setOnline(true);
  focusManager.setFocused(true);
  await settled();
  leave();

  expect(libraryReads()).toBe(1);
});

test("the answer is dropped when its last reader leaves", async () => {
  const { client, leave } = await readLibrary();

  leave();

  await expect.poll(() => client.getQueryCache().getAll()).toEqual([]);
});

test.for([
  { library: "invalid-response", kind: ApiValidationError, requests: 1 },
  { library: "offline", kind: ApiNetworkError, requests: 3 },
  { library: "failed", kind: ApiHttpError, requests: 3 },
] as const)(
  "a request that answers $library rejects with the error of the api module after $requests request(s)",
  async (row) => {
    await applyAccountMock({ session: "signed-in" });
    await applyLibraryMock({ library: row.library });

    const failure = await rejectionOf(new QueryClient().query(libraryQueryOptions()));

    expect(failure).toBeInstanceOf(row.kind);
    expect(libraryReads()).toBe(row.requests);
  },
);

test("the answer to a visitor reaches the query cache as a lost session", async () => {
  const onError = vi.fn<(error: Error) => void>();
  const client = new QueryClient({ queryCache: new QueryCache({ onError }) });

  const failure = await rejectionOf(client.query(libraryQueryOptions()));

  expect(isSessionLostError(failure)).toBe(true);
  expect(onError.mock.calls.map(([error]) => error)).toEqual([failure]);
});
