import { focusManager, onlineManager, QueryCache, QueryClient, QueryObserver } from "@tanstack/react-query";
import { afterEach, expect, expectTypeOf, onTestFinished, test, vi } from "vitest";
import type { AccountWaysInMock } from "./account-mock-scenarios";
import { ApiHttpError, ApiNetworkError, ApiValidationError } from "./errors";
import { applyAccountMock, resetMockScenarios } from "./mock-worker";
import { isSessionLostError } from "./session-query";
import { askSignInMethodsAgain, signInMethodsQueryOptions } from "./sign-in-methods-query";
import type { SignInMethodsResponseDto } from "./sign-in-methods-query";

const methodsPath = "/api/account/sign-in-methods";

const ways = (hasPassword: boolean, hasGoogle: boolean): SignInMethodsResponseDto => ({ hasPassword, hasGoogle });

const googleOnly = ways(false, true);

const both = ways(true, true);

/**
 * How long a test waits before it counts the requests, so a request that should not have been sent would have left
 * the page.
 */
const settleMs = 100;

const settled = (): Promise<void> =>
  new Promise((resolve) => {
    setTimeout(resolve, settleMs);
  });

/**
 * Counts the ways-in requests of the page without answering them: the mock worker still answers each one.
 *
 * @returns A function that tells how many ways-in requests the page has sent so far.
 */
const countRequests = (): (() => number) => {
  const sending = vi.spyOn(globalThis, "fetch");
  return () =>
    sending.mock.calls
      .map(([input]) => (input instanceof Request ? input.url : String(input)))
      .filter((address) => address.endsWith(methodsPath)).length;
};

/**
 * Sets what the ways-in route answers and starts to read the ways in as the section of the account page does, so
 * the answer stays in the cache of the client. The client is mounted, as the provider of the app does it: only then
 * it hears of the focus and of the network.
 *
 * @param waysIn - What the route answers.
 * @returns The query client, the count of the ways-in requests, the function that reads the present state of the
 * query, and the function that ends the reading.
 */
const startReading = async (waysIn: AccountWaysInMock) => {
  await applyAccountMock({ waysIn });
  const requests = countRequests();
  const client = new QueryClient();
  client.mount();
  onTestFinished(() => {
    client.unmount();
  });
  const observer = new QueryObserver(client, signInMethodsQueryOptions());
  const leave = observer.subscribe(() => undefined);
  return { client, requests, now: () => observer.getCurrentResult(), leave };
};

/**
 * Starts to read the ways in and waits until the reader holds the first answer.
 *
 * @param waysIn - What the route answers.
 * @param answer - The answer to wait for.
 * @returns What {@link startReading} returns.
 */
const readTheFirstAnswer = async (waysIn: AccountWaysInMock, answer: SignInMethodsResponseDto) => {
  const reading = await startReading(waysIn);
  await vi.waitFor(() => {
    expect(reading.now().data).toEqual(answer);
  });
  return reading;
};

/**
 * Waits long enough for a request that should not be sent to have left the page, and ends the reading.
 *
 * @param reading - What {@link startReading} returned.
 * @returns How many ways-in requests the page sent in all.
 */
const sentInAll = async (reading: { readonly requests: () => number; readonly leave: () => void }): Promise<number> => {
  await settled();
  reading.leave();
  return reading.requests();
};

const rejectionOf = (running: Promise<unknown>): Promise<unknown> =>
  running.then(
    () => "resolved",
    (reason: unknown) => reason,
  );

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
  focusManager.setFocused(undefined);
  onlineManager.setOnline(true);
});

test.for([
  { waysIn: "password-only", answer: ways(true, false) },
  { waysIn: "google-only", answer: googleOnly },
  { waysIn: "both", answer: both },
] as const)("the options ask the ways-in route once and give the validated answer of $waysIn", async (row) => {
  await applyAccountMock({ waysIn: row.waysIn });
  const requests = countRequests();
  const options = signInMethodsQueryOptions();

  const data = await new QueryClient().query(options);

  expect(data).toStrictEqual(row.answer);
  expect(requests()).toBe(1);
  expect(options.queryKey).toEqual(["user-data", "sign-in-methods"]);
});

test.for([
  { waysIn: "invalid-response", kind: ApiValidationError },
  { waysIn: "offline", kind: ApiNetworkError },
  { waysIn: "failed", kind: ApiHttpError },
] as const)("a ways-in request that answers $waysIn rejects with the error of the api module", async (row) => {
  await applyAccountMock({ waysIn: row.waysIn });

  const failure = await rejectionOf(new QueryClient().query(signInMethodsQueryOptions()));

  expect(failure).toBeInstanceOf(row.kind);
});

test("the options are never asked again by themselves, and the answer leaves with its last reader", () => {
  expect(signInMethodsQueryOptions()).toMatchObject({
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    retry: false,
    staleTime: Infinity,
    gcTime: 0,
  });
});

test("the ways in are not asked again when the window gets focus or the network comes back", async () => {
  const reading = await readTheFirstAnswer("both", both);

  [false, true].forEach((isThere) => {
    focusManager.setFocused(isThere);
    onlineManager.setOnline(isThere);
  });

  await expect(sentInAll(reading)).resolves.toBe(1);
});

test("a ways-in request that failed is not repeated by the query", async () => {
  const reading = await startReading("invalid-response");
  await vi.waitFor(() => {
    expect(reading.now().error).toBeInstanceOf(ApiValidationError);
  });

  const sent = await sentInAll(reading);

  expect(sent).toBe(1);
});

test("the answer is dropped when its last reader leaves", async () => {
  const { client, leave } = await readTheFirstAnswer("google-only", googleOnly);

  leave();

  await vi.waitFor(() => {
    expect(client.getQueryCache().findAll()).toHaveLength(0);
  });
});

test("askSignInMethodsAgain sends one new request and resolves when the new answer is in the cache", async () => {
  const reading = await readTheFirstAnswer("google-only", googleOnly);
  await applyAccountMock({ waysIn: "both" });

  await askSignInMethodsAgain(reading.client);
  const afterTheCall = reading.now().data;

  expect(afterTheCall).toStrictEqual(both);
  await expect(sentInAll(reading)).resolves.toBe(2);
});

test("askSignInMethodsAgain asks when the cache holds no answer yet", async () => {
  await applyAccountMock({ waysIn: "google-only" });
  const requests = countRequests();

  await askSignInMethodsAgain(new QueryClient());

  expect(requests()).toBe(1);
});

test("askSignInMethodsAgain rejects when its request fails, and the reader sees the failure", async () => {
  const { client, requests, now, leave } = await readTheFirstAnswer("google-only", googleOnly);
  await applyAccountMock({ waysIn: "invalid-response" });

  const failure = await rejectionOf(askSignInMethodsAgain(client));
  const { isError, error } = now();
  leave();

  expect(failure).toBeInstanceOf(ApiValidationError);
  expect([isError, error]).toEqual([true, failure]);
  expect(requests()).toBe(2);
});

test("askSignInMethodsAgain ends a request that still runs, so its late answer does not come back", async () => {
  const { client, now, leave } = await startReading("loading");
  await settled();
  await applyAccountMock({ waysIn: "both" });

  await askSignInMethodsAgain(client);
  resetMockScenarios();
  await settled();
  const afterTheLateAnswer = now().data;
  leave();

  expect(afterTheLateAnswer).toStrictEqual(both);
});

test.for([
  { name: "the first request", ask: (client: QueryClient) => client.query(signInMethodsQueryOptions()) },
  { name: "askSignInMethodsAgain", ask: askSignInMethodsAgain },
])("a 401 with no known code of $name reaches the query cache as a lost session", async ({ ask }) => {
  const unauthorized = { status: 401, headers: { "Content-Type": "application/problem+json" } };
  vi.stubGlobal("fetch", () => Promise.resolve(new Response(JSON.stringify({ status: 401 }), unauthorized)));
  const onError = vi.fn<(error: Error) => void>();

  const failure = await rejectionOf(ask(new QueryClient({ queryCache: new QueryCache({ onError }) })));

  expect(isSessionLostError(failure)).toBe(true);
  expect(onError.mock.calls.map(([error]) => error)).toEqual([failure]);
});

test("the answer is the generated type, with one flag for each way in", () => {
  expectTypeOf<SignInMethodsResponseDto>().toEqualTypeOf<{ hasPassword: boolean; hasGoogle: boolean }>();
});
