import { QueryClient, QueryObserver } from "@tanstack/react-query";
import { afterEach, expect, expectTypeOf, onTestFinished, test, vi } from "vitest";
import { ApiHttpError, ApiNetworkError, ApiValidationError } from "./errors";
import {
  askSessionAnew,
  isSessionLostError,
  lastSessionOf,
  markSessionStale,
  sessionQueryOptions,
} from "./session-query";
import type { SessionResponseDto, SessionState } from "./session-query";
import { dropUserData } from "./user-data";

const sessionPath = "/api/account/session";

const signedIn = { state: "SignedIn", email: "ada@example.test", language: "en" } as const;

const signedOut = { state: "SignedOut" } as const;

const jsonAnswer = (body: unknown): Response =>
  new Response(JSON.stringify(body), { status: 200, headers: { "Content-Type": "application/json" } });

/**
 * Makes the page's `fetch` answer the next requests with the given bodies, one 200 JSON answer per request and in
 * this order. A request after the last body goes on to the mock worker, which answers the session as signed out;
 * the spy still counts it, and every test here checks the requests it sent, so one request too many does not pass.
 *
 * @param bodies - The bodies of the answers, in the order of the requests.
 * @returns The spy on `fetch`, whose calls are the requests the app sent.
 */
const answerInTurn = (...bodies: readonly unknown[]) => {
  const fetchSpy = vi.spyOn(globalThis, "fetch");
  for (const body of bodies) {
    fetchSpy.mockImplementationOnce(() => Promise.resolve(jsonAnswer(body)));
  }
  return fetchSpy;
};

const pathsOf = (fetchSpy: ReturnType<typeof answerInTurn>): readonly string[] =>
  fetchSpy.mock.calls.map(([input]) => new URL(input instanceof Request ? input.url : String(input)).pathname);

const newQueryClient = (): QueryClient => new QueryClient({ defaultOptions: { queries: { retry: false } } });

/**
 * Makes one answer that a test gives later, for a request that has to stay open while the test looks at the cache.
 *
 * @returns The promise of the answer, and the function that gives it.
 */
const heldAnswer = () => {
  let give: (answer: Response) => void = () => undefined;
  const answer = new Promise<Response>((resolve) => {
    give = resolve;
  });
  return {
    answer,
    give: (body: unknown): void => {
      give(jsonAnswer(body));
    },
  };
};

afterEach(() => {
  vi.restoreAllMocks();
});

test("the options ask the session route and give the validated answer", async () => {
  const fetchSpy = answerInTurn(signedIn);
  const options = sessionQueryOptions();

  const data = await newQueryClient().query(options);

  expect(data).toEqual(signedIn);
  expect(pathsOf(fetchSpy)).toEqual([sessionPath]);
  expect(options.queryKey).toEqual([sessionPath]);
});

test("an answer with a state outside the contract rejects with ApiValidationError", async () => {
  answerInTurn({ state: "Expired" });

  await expect(newQueryClient().query(sessionQueryOptions())).rejects.toBeInstanceOf(ApiValidationError);
});

test("a signed-out answer with only the state is valid data", async () => {
  answerInTurn(signedOut);

  await expect(newQueryClient().query(sessionQueryOptions())).resolves.toEqual(signedOut);
});

test("the options ask again when the tab is shown, not on reconnect, and never go stale by time", () => {
  expect(sessionQueryOptions()).toMatchObject({
    refetchOnWindowFocus: "always",
    refetchOnReconnect: false,
    staleTime: Infinity,
  });
});

test("the session is asked once: a second reader gets the first answer without a request", async () => {
  const fetchSpy = answerInTurn(signedIn);
  const client = newQueryClient();

  await client.query(sessionQueryOptions());
  const second = await client.query(sessionQueryOptions());

  expect(second).toEqual(signedIn);
  expect(pathsOf(fetchSpy)).toEqual([sessionPath]);
});

test("a session marked stale is asked again by the next reader", async () => {
  const fetchSpy = answerInTurn(signedIn, signedOut);
  const client = newQueryClient();
  await client.query(sessionQueryOptions());

  await markSessionStale(client);
  const next = await client.query(sessionQueryOptions());

  expect(next).toEqual(signedOut);
  expect(pathsOf(fetchSpy)).toEqual([sessionPath, sessionPath]);
});

test("markSessionStale keeps the last answer while the new request runs", async () => {
  const fetchSpy = answerInTurn(signedIn);
  const client = newQueryClient();
  const { queryKey } = sessionQueryOptions();
  await client.query(sessionQueryOptions());
  const stopReading = new QueryObserver(client, sessionQueryOptions()).subscribe(() => undefined);
  const held = heldAnswer();
  fetchSpy.mockImplementationOnce(() => held.answer);

  const marked = markSessionStale(client);
  await vi.waitFor(() => {
    expect(client.getQueryState(queryKey)?.fetchStatus).toBe("fetching");
  });
  const whileAsking = client.getQueryData(queryKey);
  held.give(signedOut);
  await marked;
  stopReading();

  expect(whileAsking).toEqual(signedIn);
  expect(client.getQueryData(queryKey)).toEqual(signedOut);
  expect(pathsOf(fetchSpy)).toEqual([sessionPath, sessionPath]);
});

test("askSessionAnew takes the answer away, asks once and keeps the last answer aside for the header", async () => {
  const fetchSpy = answerInTurn(signedIn, signedOut);
  const client = newQueryClient();
  const { queryKey } = sessionQueryOptions();
  await client.query(sessionQueryOptions());
  onTestFinished(new QueryObserver(client, sessionQueryOptions()).subscribe(() => undefined));
  expect(lastSessionOf(client)).toBeUndefined();

  askSessionAnew(client);

  expect(client.getQueryState(queryKey)).toMatchObject({ status: "pending", fetchStatus: "fetching" });
  expect(client.getQueryData(queryKey)).toBeUndefined();
  expect(lastSessionOf(client)).toEqual(signedIn);
  await expect.poll(() => client.getQueryData(queryKey)).toEqual(signedOut);
  expect(pathsOf(fetchSpy)).toEqual([sessionPath, sessionPath]);

  dropUserData(client);

  expect(lastSessionOf(client)).toBeUndefined();
});

test("askSessionAnew asks nothing before the first answer, so a first load sends one request", async () => {
  const fetchSpy = answerInTurn(signedIn);
  const client = newQueryClient();
  const first = client.query(sessionQueryOptions());

  askSessionAnew(client);

  await expect(first).resolves.toEqual(signedIn);
  expect(pathsOf(fetchSpy)).toEqual([sessionPath]);
});

test("askSessionAnew gives up a request that was sent before the page opened", async () => {
  const fetchSpy = answerInTurn(signedIn);
  const client = newQueryClient();
  const { queryKey } = sessionQueryOptions();
  await client.query(sessionQueryOptions());
  onTestFinished(new QueryObserver(client, sessionQueryOptions()).subscribe(() => undefined));
  const [early, late] = [heldAnswer(), heldAnswer()];
  fetchSpy.mockImplementationOnce(() => early.answer).mockImplementationOnce(() => late.answer);
  void markSessionStale(client);
  await expect.poll(() => pathsOf(fetchSpy)).toHaveLength(2);

  askSessionAnew(client);
  await expect.poll(() => pathsOf(fetchSpy)).toHaveLength(3);
  early.give(signedIn);
  await new Promise<void>((resolve) => void setTimeout(resolve, 50));

  expect(client.getQueryData(queryKey)).toBeUndefined();
  late.give(signedOut);
  await expect.poll(() => client.getQueryData(queryKey)).toEqual(signedOut);
});

test.each([
  ["a 401 without a problem", true, new ApiHttpError(401, undefined)],
  ["a 401 whose problem has no code the app knows", true, new ApiHttpError(401, { traceId: "00-trace-01" })],
  ["the code NotSignedIn", true, new ApiHttpError(401, { code: "NotSignedIn" })],
  ["a 401 with InvalidCredentials", false, new ApiHttpError(401, { code: "InvalidCredentials" })],
  ["a 403", false, new ApiHttpError(403, undefined)],
  ["a 403 with EmailNotVerified", false, new ApiHttpError(403, { code: "EmailNotVerified" })],
  ["a 500", false, new ApiHttpError(500, undefined)],
  ["a network error", false, new ApiNetworkError()],
  ["a plain error", false, new Error("401")],
  ["a value that is no error", false, { status: 401 }],
  ["nothing", false, undefined],
])("isSessionLostError for %s is %s", (_name, expected, error) => {
  expect(isSessionLostError(error)).toBe(expected);
});

test("the session answer and its state are the generated types", () => {
  expectTypeOf<SessionState>().toEqualTypeOf<"SignedIn" | "SignedOut">();
  expectTypeOf<SessionResponseDto["state"]>().toEqualTypeOf<SessionState>();
  expectTypeOf<SessionResponseDto["email"]>().toEqualTypeOf<string | null | undefined>();
});
