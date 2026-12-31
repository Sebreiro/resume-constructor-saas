import { QueryClientProvider, useMutation, useQuery } from "@tanstack/react-query";
import type { ReactNode } from "react";
import { expect, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import { ApiHttpError, applyAccountMock, sessionQueryOptions, useSetLanguage, useSignIn } from "@/api";
import type { AccountCallAnswer } from "@/api";
import { queryClient } from "./query-client";

const sessionKey = sessionQueryOptions().queryKey;

/**
 * The error of a request the server answered with 401 and no problem code: the session is lost.
 */
const lostSession = new ApiHttpError(401, undefined);

/**
 * How long a test waits before it counts the session answers, so an answer to a request that should not have been
 * sent would have arrived.
 */
const arrivalMs = 100;

const withAppClient = ({ children }: { readonly children: ReactNode }) => (
  <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
);

/**
 * Reads the session through the app's query client, as a screen does, from an empty cache, and waits for the
 * signed-in answer. While the reader is mounted, a session that is marked stale is asked again at once.
 *
 * @returns The result of the reader.
 */
const readSession = async () => {
  await applyAccountMock({ session: "signed-in" });
  queryClient.clear();
  const { result } = await renderHook(() => useQuery(sessionQueryOptions()), { wrapper: withAppClient });
  await expect.poll(() => result.current.data?.state).toBe("SignedIn");

  return result;
};

const sessionState = () => queryClient.getQueryState(sessionKey);

/**
 * Counts the answers the session route gave since the cache was emptied: one for the first request, and one more
 * for every time the session was asked again.
 *
 * @returns The count.
 */
const sessionAnswers = (): number | undefined => sessionState()?.dataUpdateCount;

/**
 * Reads the count of the session answers after a short wait.
 *
 * @returns The count.
 */
const sessionAnswersAfterWait = async (): Promise<number | undefined> => {
  await new Promise((resolve) => {
    setTimeout(resolve, arrivalMs);
  });
  return sessionAnswers();
};

/**
 * Runs a call of the app's query client that rejects with an error, as a call of a screen does.
 *
 * @param error - What the call rejects with.
 * @returns A promise that settles when the call has rejected.
 */
const failCall = async (error: Error): Promise<void> => {
  const { result } = await renderHook(() => useMutation({ mutationFn: () => Promise.reject(error) }), {
    wrapper: withAppClient,
  });

  await expect(result.current.mutateAsync()).rejects.toBe(error);
};

test("a call that fails with a 401 and no known code makes the app ask the session again, once", async () => {
  await readSession();
  expect(sessionAnswers()).toBe(1);

  await failCall(lostSession);

  await expect.poll(sessionAnswers).toBe(2);
  expect(await sessionAnswersAfterWait()).toBe(2);
  expect(sessionState()?.fetchStatus).toBe("idle");
});

test("a query that fails with a 401 and no known code does the same", async () => {
  await readSession();

  await expect(
    queryClient.query({ queryKey: ["a query that fails"], queryFn: () => Promise.reject(lostSession) }),
  ).rejects.toBe(lostSession);

  await expect.poll(sessionAnswers).toBe(2);
  expect(await sessionAnswersAfterWait()).toBe(2);
});

test("a call the server answers with 'not signed in' makes the app ask the session again", async () => {
  await readSession();
  await applyAccountMock({ calls: { setLanguage: "NotSignedIn" } });
  const { result } = await renderHook(() => useSetLanguage(), { wrapper: withAppClient });

  await expect(result.current.mutateAsync({ data: { language: "es" } })).rejects.toMatchObject({
    status: 401,
    code: "NotSignedIn",
  });

  await expect.poll(sessionAnswers).toBe(2);
});

test.for<{ readonly name: string; readonly answer: AccountCallAnswer; readonly rejection: object }>([
  {
    name: "a 401 with the code of a wrong address or password",
    answer: "InvalidCredentials",
    rejection: { status: 401, code: "InvalidCredentials" },
  },
  { name: "a 403", answer: "EmailNotVerified", rejection: { status: 403 } },
  { name: "a 500", answer: "failed", rejection: { status: 500 } },
  { name: "a network error", answer: "offline", rejection: { name: "ApiNetworkError" } },
])("$name asks nothing", async ({ answer, rejection }) => {
  await readSession();
  await applyAccountMock({ calls: { signIn: answer } });
  const { result } = await renderHook(() => useSignIn(), { wrapper: withAppClient });

  await expect(
    result.current.mutateAsync({ data: { email: "ada@example.test", password: "the password of Ada" } }),
  ).rejects.toMatchObject(rejection);

  expect(await sessionAnswersAfterWait()).toBe(1);
  expect(sessionState()).toMatchObject({ fetchStatus: "idle", isInvalidated: false });
});

test("a session request that fails with a 401 itself is not asked again", async () => {
  await readSession();

  await expect(
    queryClient.query({ ...sessionQueryOptions(), queryFn: () => Promise.reject(lostSession), staleTime: 0 }),
  ).rejects.toBe(lostSession);

  expect(await sessionAnswersAfterWait()).toBe(1);
  expect(sessionState()).toMatchObject({ fetchStatus: "idle", errorUpdateCount: 1 });
});

test("while the session is asked again, the last answer stays", async () => {
  const session = await readSession();
  await applyAccountMock({ session: "loading" });

  await failCall(lostSession);

  await expect.poll(() => sessionState()?.fetchStatus).toBe("fetching");
  expect(session.current.data).toEqual({ state: "SignedIn", email: "ada@example.test", language: "en" });
  expect(sessionState()).toMatchObject({ status: "success", isInvalidated: true, dataUpdateCount: 1 });
});

test("the query client still repeats no query", () => {
  expect(queryClient.getDefaultOptions().queries?.retry).toBe(false);
});
