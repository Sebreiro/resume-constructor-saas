import {
  focusManager,
  onlineManager,
  QueryClient,
  QueryClientProvider,
  QueryObserver,
  useQuery,
} from "@tanstack/react-query";
import { createElement, StrictMode } from "react";
import type { ReactElement } from "react";
import { afterEach, expect, expectTypeOf, onTestFinished, test, vi } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { mockPendingSignUpAddress } from "./account-mock-scenarios";
import { ApiValidationError } from "./errors";
import { googlePendingSignUpQueryOptions } from "./google-sign-up-query";
import type { GooglePendingSignUpResponseDto } from "./google-sign-up-query";
import { applyAccountMock } from "./mock-worker";

const pendingPath = "/api/account/google/pending-sign-up";

const pendingAnswer = { state: "Pending", email: mockPendingSignUpAddress } as const;

/**
 * How long a test waits before it counts the requests, so a request that should not have been sent would have left
 * the page.
 */
const arrivalMs = 100;

const newClient = (): QueryClient => new QueryClient();

/**
 * Watches the requests of the page without answering them: the mock worker still answers each one.
 *
 * @returns A function that lists the paths of the requests the page has sent so far.
 */
const watchRequests = (): (() => readonly string[]) => {
  const fetchSpy = vi.spyOn(globalThis, "fetch");
  return () =>
    fetchSpy.mock.calls.map(([input]) => new URL(input instanceof Request ? input.url : String(input)).pathname);
};

/**
 * Reads the pending sign-up as a part of a page does, with a query client of its own. The client is mounted, as the
 * provider of the app does it: only then it hears of the focus and of the network.
 *
 * @returns The observer of the query, and the function that ends the reading.
 */
const startReading = () => {
  const client = newClient();
  client.mount();
  onTestFinished(() => {
    client.unmount();
  });
  const observer = new QueryObserver(client, googlePendingSignUpQueryOptions());
  return { observer, stopReading: observer.subscribe(() => undefined) };
};

const afterArrival = (): Promise<void> =>
  new Promise((resolve) => {
    setTimeout(resolve, arrivalMs);
  });

/**
 * A part of a page that reads the pending sign-up and shows its address.
 *
 * @returns One paragraph with the address, or with a fixed text while there is none.
 */
const Reader = (): ReactElement => {
  const { data } = useQuery(googlePendingSignUpQueryOptions());
  return createElement("p", null, data?.email ?? "no address yet");
};

const withClient = (client: QueryClient, ...readers: readonly ReactElement[]): ReactElement =>
  createElement(QueryClientProvider, { client }, ...readers);

afterEach(() => {
  vi.restoreAllMocks();
  focusManager.setFocused(undefined);
  onlineManager.setOnline(true);
});

test("the options ask the pending sign-up route once and give the validated answer", async () => {
  await applyAccountMock({ pendingSignUp: "pending" });
  const sentPaths = watchRequests();
  const options = googlePendingSignUpQueryOptions();

  const data = await newClient().query(options);

  expect(data).toEqual(pendingAnswer);
  expect(sentPaths()).toEqual([pendingPath]);
  expect(options.queryKey).toEqual([pendingPath]);
});

test("an answer with no pending sign-up holds the state alone", async () => {
  await applyAccountMock({ pendingSignUp: "none" });

  await expect(newClient().query(googlePendingSignUpQueryOptions())).resolves.toEqual({ state: "None" });
});

test("an answer outside the contract rejects with ApiValidationError", async () => {
  await applyAccountMock({ pendingSignUp: "invalid-response" });

  await expect(newClient().query(googlePendingSignUpQueryOptions())).rejects.toBeInstanceOf(ApiValidationError);
});

test("the options never ask again by themselves and keep nothing after the page is left", () => {
  const { refetchOnWindowFocus, refetchOnReconnect, retry, staleTime, gcTime } = googlePendingSignUpQueryOptions();

  expect([refetchOnWindowFocus, refetchOnReconnect, retry]).toEqual([false, false, false]);
  expect([staleTime, gcTime]).toEqual([Infinity, 0]);
});

test("the answer is not asked again when the window gets focus or the network comes back", async () => {
  await applyAccountMock({ pendingSignUp: "pending" });
  const sentPaths = watchRequests();
  const { observer, stopReading } = startReading();
  await vi.waitFor(() => {
    expect(observer.getCurrentResult().data).toEqual(pendingAnswer);
  });

  focusManager.setFocused(false);
  focusManager.setFocused(true);
  onlineManager.setOnline(false);
  onlineManager.setOnline(true);
  await afterArrival();
  stopReading();

  expect(sentPaths()).toEqual([pendingPath]);
});

test("a request that failed is not repeated by the query", async () => {
  await applyAccountMock({ pendingSignUp: "invalid-response" });
  const sentPaths = watchRequests();
  const { observer, stopReading } = startReading();
  await vi.waitFor(() => {
    expect(observer.getCurrentResult().error).toBeInstanceOf(ApiValidationError);
  });

  await afterArrival();
  const failures = observer.getCurrentResult().failureCount;
  stopReading();

  expect(failures).toBe(1);
  expect(sentPaths()).toEqual([pendingPath]);
});

test("two readers in one render pass send one request", async () => {
  await applyAccountMock({ pendingSignUp: "pending" });
  const sentPaths = watchRequests();

  await render(
    withClient(newClient(), createElement(Reader, { key: "first" }), createElement(Reader, { key: "second" })),
  );

  await expect.element(page.getByText(mockPendingSignUpAddress).nth(1)).toBeVisible();
  await afterArrival();
  expect(sentPaths()).toEqual([pendingPath]);
});

test("a reader the development build mounts twice sends one request", async () => {
  await applyAccountMock({ pendingSignUp: "pending" });
  const sentPaths = watchRequests();

  await render(createElement(StrictMode, null, withClient(newClient(), createElement(Reader))));

  await expect.element(page.getByText(mockPendingSignUpAddress)).toBeVisible();
  await afterArrival();
  expect(sentPaths()).toEqual([pendingPath]);
});

test("the answer is dropped when its last reader leaves", async () => {
  await applyAccountMock({ pendingSignUp: "pending" });
  const client = newClient();
  const screen = await render(withClient(client, createElement(Reader)));
  await expect.element(page.getByText(mockPendingSignUpAddress)).toBeVisible();

  await screen.unmount();

  await vi.waitFor(() => {
    expect(client.getQueryCache().getAll()).toEqual([]);
  });
});

test("the answer is the generated type, with the two states of the contract", () => {
  expectTypeOf<GooglePendingSignUpResponseDto["state"]>().toEqualTypeOf<"Pending" | "None">();
  expectTypeOf<GooglePendingSignUpResponseDto["email"]>().toEqualTypeOf<string | null | undefined>();
});
