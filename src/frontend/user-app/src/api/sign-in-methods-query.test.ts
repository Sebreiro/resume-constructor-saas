import {
  focusManager,
  onlineManager,
  QueryCache,
  QueryClient,
  QueryClientProvider,
  QueryObserver,
  useQuery,
} from "@tanstack/react-query";
import { createElement, StrictMode } from "react";
import type { ReactElement } from "react";
import { afterEach, expect, expectTypeOf, test, vi } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { ApiHttpError, ApiNetworkError, ApiValidationError } from "./errors";
import { applyAccountMock, resetMockScenarios } from "./mock-worker";
import { isSessionLostError } from "./session-query";
import { askSignInMethodsAgain, signInMethodsQueryOptions } from "./sign-in-methods-query";
import type { SignInMethodsResponseDto } from "./sign-in-methods-query";

const methodsPath = "/api/account/sign-in-methods";

const passwordOnly = { hasPassword: true, hasGoogle: false } as const;

const googleOnly = { hasPassword: false, hasGoogle: true } as const;

const both = { hasPassword: true, hasGoogle: true } as const;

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
 * Reads the ways in as the section of the account page does, so the answer stays in the cache of the client.
 *
 * @param client - The query client that holds the answer.
 * @returns The function that reads the present answer, and the function that ends the reading.
 */
const readWith = (client: QueryClient) => {
  const observer = new QueryObserver(client, signInMethodsQueryOptions());
  const leave = observer.subscribe(() => undefined);
  return { now: () => observer.getCurrentResult(), leave };
};

/**
 * Waits until a reader holds an answer.
 *
 * @param now - The function that reads the present answer.
 * @param answer - The answer to wait for.
 */
const untilAnswer = async (
  now: () => { readonly data: SignInMethodsResponseDto | undefined },
  answer: SignInMethodsResponseDto,
): Promise<void> => {
  await vi.waitFor(() => {
    expect(now().data).toEqual(answer);
  });
};

/**
 * A part of a page that reads the ways in and names the ones the account has.
 *
 * @returns One paragraph.
 */
const WaysReader = (): ReactElement => {
  const { data } = useQuery(signInMethodsQueryOptions());
  const text = data === undefined ? "nothing yet" : `password ${String(data.hasPassword)}, Google ${String(data.hasGoogle)}`;
  return createElement("p", null, text);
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

test.each([
  ["password-only", passwordOnly],
  ["google-only", googleOnly],
  ["both", both],
] as const)("the options ask the ways-in route once and give the validated answer of %s", async (waysIn, answer) => {
  await applyAccountMock({ waysIn });
  const requests = countRequests();
  const options = signInMethodsQueryOptions();

  const data = await new QueryClient().query(options);

  expect(data).toStrictEqual(answer);
  expect(requests()).toBe(1);
  expect(options.queryKey).toEqual([methodsPath]);
});

test.each([
  ["invalid-response", ApiValidationError],
  ["offline", ApiNetworkError],
  ["failed", ApiHttpError],
] as const)("a ways-in request that answers %s rejects with the error of the api module", async (waysIn, kind) => {
  await applyAccountMock({ waysIn });

  const failure = await rejectionOf(new QueryClient().query(signInMethodsQueryOptions()));

  expect(failure).toBeInstanceOf(kind);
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
  await applyAccountMock({ waysIn: "both" });
  const requests = countRequests();
  const { now, leave } = readWith(new QueryClient());
  await untilAnswer(now, both);

  focusManager.setFocused(false);
  focusManager.setFocused(true);
  onlineManager.setOnline(false);
  onlineManager.setOnline(true);
  await settled();
  leave();

  expect(requests()).toBe(1);
});

test("a ways-in request that failed is not repeated by the query", async () => {
  await applyAccountMock({ waysIn: "invalid-response" });
  const requests = countRequests();
  const { now, leave } = readWith(new QueryClient());
  await vi.waitFor(() => {
    expect(now().error).toBeInstanceOf(ApiValidationError);
  });

  await settled();
  leave();

  expect(requests()).toBe(1);
});

test("askSignInMethodsAgain sends one new request and resolves when the new answer is in the cache", async () => {
  await applyAccountMock({ waysIn: "google-only" });
  const requests = countRequests();
  const client = new QueryClient();
  const { now, leave } = readWith(client);
  await untilAnswer(now, googleOnly);
  await applyAccountMock({ waysIn: "both" });

  await askSignInMethodsAgain(client);
  const afterTheCall = now().data;
  await settled();
  leave();

  expect(afterTheCall).toStrictEqual(both);
  expect(requests()).toBe(2);
});

test("askSignInMethodsAgain asks when the cache holds no answer yet", async () => {
  await applyAccountMock({ waysIn: "google-only" });
  const requests = countRequests();
  const client = new QueryClient();

  await askSignInMethodsAgain(client);

  expect(requests()).toBe(1);
});

test("askSignInMethodsAgain rejects when its request fails, and the reader sees the failure", async () => {
  await applyAccountMock({ waysIn: "google-only" });
  const requests = countRequests();
  const client = new QueryClient();
  const { now, leave } = readWith(client);
  await untilAnswer(now, googleOnly);
  await applyAccountMock({ waysIn: "invalid-response" });

  const failure = await rejectionOf(askSignInMethodsAgain(client));
  const { isError, error } = now();
  leave();

  expect(failure).toBeInstanceOf(ApiValidationError);
  expect(isError).toBe(true);
  expect(error).toBe(failure);
  expect(requests()).toBe(2);
});

test("askSignInMethodsAgain ends a request that still runs, so its late answer does not come back", async () => {
  await applyAccountMock({ waysIn: "loading" });
  const client = new QueryClient();
  const { now, leave } = readWith(client);
  await settled();
  await applyAccountMock({ waysIn: "both" });

  await askSignInMethodsAgain(client);
  resetMockScenarios();
  await settled();
  const afterTheLateAnswer = now().data;
  leave();

  expect(afterTheLateAnswer).toStrictEqual(both);
});

test.each([
  ["the first request", (client: QueryClient) => client.query(signInMethodsQueryOptions())],
  ["askSignInMethodsAgain", askSignInMethodsAgain],
] as const)("a 401 with no known code of %s reaches the query cache as a lost session", async (_name, ask) => {
  vi.stubGlobal("fetch", () =>
    Promise.resolve(
      new Response(JSON.stringify({ status: 401, title: "Unauthorized" }), {
        status: 401,
        headers: { "Content-Type": "application/problem+json" },
      }),
    ),
  );
  const seen: unknown[] = [];
  const client = new QueryClient({
    queryCache: new QueryCache({
      onError: (error) => {
        seen.push(error);
      },
    }),
  });

  const failure = await rejectionOf(ask(client));

  expect(isSessionLostError(failure)).toBe(true);
  expect(seen).toEqual([failure]);
});

test("a section the development build mounts twice, beside a second reader, sends one request", async () => {
  await applyAccountMock({ waysIn: "google-only" });
  const requests = countRequests();
  const readers = [createElement(WaysReader, { key: "one" }), createElement(WaysReader, { key: "two" })];

  await render(
    createElement(StrictMode, null, createElement(QueryClientProvider, { client: new QueryClient() }, readers)),
  );

  await expect.element(page.getByText("password false, Google true").nth(1)).toBeVisible();
  await settled();
  expect(requests()).toBe(1);
});

test("the answer is the generated type, with one flag for each way in", () => {
  expectTypeOf<SignInMethodsResponseDto>().toEqualTypeOf<{ hasPassword: boolean; hasGoogle: boolean }>();
});
