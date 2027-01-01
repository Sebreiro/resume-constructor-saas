import { expect, test } from "vitest";
import {
  accountOperationNames,
  failedAccountProblem,
  invalidCallBody,
  refusedProblemTraceId,
  signedInSession,
  signedOutSession,
} from "./account-mock-scenarios";
import * as scenarios from "./account-mock-scenarios";
import type { AccountCallAnswer, AccountOperationName } from "./account-mock-scenarios";
import { ApiHttpError, ApiNetworkError, ApiValidationError } from "./errors";
import { googleStart } from "./generated/endpoints/account/account";
import { GoogleStartResponseDto } from "./generated/model/google-start-response-dto.zod";
import { httpClient } from "./http-client";
import {
  applyAccountMock,
  resetMockScenarios,
  sentAccountRequests,
  startMockWorker,
  stopMockWorker,
} from "./mock-worker";

interface Answer {
  readonly status: number | "no answer";
  readonly type: string | null;
  readonly retryAfter: string | null;
  readonly body: unknown;
}

const routes: Readonly<Record<AccountOperationName, readonly [method: string, path: string]>> = {
  signUp: ["POST", "/api/account/sign-up"],
  verifyEmail: ["POST", "/api/account/verify-email"],
  resendVerification: ["POST", "/api/account/resend-verification"],
  signIn: ["POST", "/api/account/sign-in"],
  signOut: ["POST", "/api/account/sign-out"],
  forgotPassword: ["POST", "/api/account/forgot-password"],
  resetPassword: ["POST", "/api/account/reset-password"],
  setLanguage: ["PUT", "/api/account/language"],
  googleStart: ["POST", "/api/account/google/start"],
};

const credentials = { email: "ada@example.test", password: "the words of the mock test" };

/**
 * The fixed address of the Google start mock, read through the module so this file loads before the name exists.
 */
const mockProviderAddress = String((scenarios as Readonly<Record<string, unknown>>)["mockProviderAddress"]);

const startBody = { purpose: "SignIn", returnTo: "/account" } as const;

/**
 * The calls that answer success with no body. The Google start is the one call whose success has a body.
 */
const callsWithoutAnswerBody = accountOperationNames.filter((operation) => operation !== "googleStart");

/**
 * Reads what the mock worker answered. A request that got no answer at all, as a request without a handler does,
 * is the answer `no answer`, so a test fails on what it expects and not on a rejected request.
 *
 * @param sending - The request.
 * @returns The status, the content type, the retry time and the JSON body of the answer; the body of an answer
 * without one is `undefined`.
 */
const answerOf = async (sending: Promise<Response>): Promise<Answer> => {
  const response = await sending.catch(() => undefined);
  if (response === undefined) {
    return { status: "no answer", type: null, retryAfter: null, body: undefined };
  }
  const text = await response.text();
  return {
    status: response.status,
    type: response.headers.get("Content-Type"),
    retryAfter: response.headers.get("Retry-After"),
    body: text === "" ? undefined : (JSON.parse(text) as unknown),
  };
};

/**
 * Sends one account call to the mock worker, as the app's transport would, without the api module around it.
 *
 * @param operation - The operation to call.
 * @param body - The JSON body, or nothing for a call without one.
 * @returns The request.
 */
const send = (operation: AccountOperationName, body?: unknown): Promise<Response> => {
  const [method, path] = routes[operation];
  return body === undefined
    ? fetch(path, { method })
    : fetch(path, { method, headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
};

/**
 * Sends one account call with the body a test does not care about: none for the sign-out, which has none, and the
 * credentials for every other call.
 *
 * @param operation - The operation to call.
 * @returns What the mock worker answered.
 */
const call = (operation: AccountOperationName): Promise<Answer> =>
  answerOf(send(operation, operation === "signOut" ? undefined : credentials));

const askSession = (): Promise<Answer> => answerOf(fetch("/api/account/session"));

/**
 * Tells whether a request is still open after a wait.
 *
 * @param sending - The request.
 * @param waitMs - The wait in milliseconds.
 * @returns `true` when the request has no answer yet.
 */
const stillOpenAfter = async (sending: Promise<unknown>, waitMs: number): Promise<boolean> => {
  let open = true;
  void sending.finally(() => {
    open = false;
  });
  await new Promise((resolve) => {
    setTimeout(resolve, waitMs);
  });
  return open;
};

const signInThroughTheApiModule = (): Promise<unknown> =>
  httpClient(routes.signIn[1], {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(credentials),
  }).then(
    () => "resolved",
    (reason: unknown) => reason,
  );

const startThroughTheApiModule = (): Promise<unknown> => googleStart(startBody).catch((reason: unknown) => reason);

test("with no mock applied the session is signed out", async () => {
  const answer = await askSession();

  expect(answer).toMatchObject({ status: 200, body: signedOutSession });
  expect(signedOutSession).toStrictEqual({ state: "SignedOut" });
});

test.each(callsWithoutAnswerBody)("with no mock applied %s answers success with no body", async (operation) => {
  const answer = await call(operation);

  expect(answer).toMatchObject({ status: 204, body: undefined });
});

test("the mock names nine calls, and the Google start is one of them", () => {
  expect(accountOperationNames).toHaveLength(9);
  expect(callsWithoutAnswerBody).toHaveLength(8);
});

test("with no mock applied the Google start answers the fixed address, which passes the generated schema", async () => {
  const answer = await answerOf(send("googleStart", startBody));

  expect(answer).toMatchObject({ status: 200, body: { address: mockProviderAddress } });
  expect(GoogleStartResponseDto.safeParse(answer.body).success).toBe(true);
  expect(new URL(mockProviderAddress).origin).not.toBe(window.location.origin);
});

test("the Google start of the api module resolves with the fixed address of the mock", async () => {
  await expect(startThroughTheApiModule()).resolves.toStrictEqual({ address: mockProviderAddress });
});

test.each([
  ["RateLimited", 429],
  ["RequestHeaderMissing", 400],
] as const)("the Google start mock answers the problem code %s with the status %i", async (code, status) => {
  await applyAccountMock({ calls: { googleStart: code } });

  const answer = await answerOf(send("googleStart", startBody));
  const failure = await startThroughTheApiModule();

  expect(answer).toMatchObject({
    status,
    type: "application/problem+json",
    body: { status, code, traceId: refusedProblemTraceId },
  });
  expect(failure).toBeInstanceOf(ApiHttpError);
  expect(failure).toMatchObject({ status, code });
});

test("the Google start mock answers field errors as a 400 with the code ValidationFailed", async () => {
  const errors = [{ field: "purpose", code: "Required" }] as const;
  await applyAccountMock({ calls: { googleStart: errors } });

  const answer = await answerOf(send("googleStart", {}));

  expect(answer).toMatchObject({ status: 400, body: { status: 400, code: "ValidationFailed", errors } });
});

test("a Google start mock that fails answers the 500 problem, and one that is offline a network error", async () => {
  await applyAccountMock({ calls: { googleStart: "failed" } });
  const failed = await answerOf(send("googleStart", startBody));
  await applyAccountMock({ calls: { googleStart: "offline" } });
  const offline = await startThroughTheApiModule();

  expect(failed).toMatchObject({ status: 500, type: "application/problem+json", body: failedAccountProblem });
  expect(offline).toBeInstanceOf(ApiNetworkError);
});

test("a Google start mock with an invalid response makes the call reject with the validation error", async () => {
  await applyAccountMock({ calls: { googleStart: "invalid-response" } });

  const answer = await answerOf(send("googleStart", startBody));
  const failure = await startThroughTheApiModule();

  expect(answer).toMatchObject({ status: 200, body: invalidCallBody });
  expect(failure).toBeInstanceOf(ApiValidationError);
});

test("a held Google start is released by the reset and then answers the fixed address", async () => {
  await applyAccountMock({ calls: { googleStart: "loading" } });
  const held = answerOf(send("googleStart", startBody));

  const openBefore = await stillOpenAfter(held, 300);
  const sentWhileOpen = sentAccountRequests();
  resetMockScenarios();

  expect(openBefore).toBe(true);
  expect(sentWhileOpen).toStrictEqual([{ operation: "googleStart", body: startBody }]);
  await expect(held).resolves.toMatchObject({ status: 200, body: { address: mockProviderAddress } });
});

test.each(["signed-in", "signed-out"] as const)("an accepted Google start leaves the session route %s", async (session) => {
  await applyAccountMock({ session });
  await send("googleStart", startBody);

  await expect(askSession()).resolves.toMatchObject({
    status: 200,
    body: session === "signed-in" ? signedInSession : signedOutSession,
  });
});

test("the signed-in session mock answers with a fixed address and language", async () => {
  await applyAccountMock({ session: "signed-in" });

  const answer = await askSession();

  expect(answer).toMatchObject({ status: 200, body: signedInSession });
  expect(signedInSession).toStrictEqual({ state: "SignedIn", email: "ada@example.test", language: "en" });
});

test("the signed-out session mock answers signed out after a signed-in one", async () => {
  await applyAccountMock({ session: "signed-in" });
  await applyAccountMock({ session: "signed-out" });

  await expect(askSession()).resolves.toMatchObject({ status: 200, body: signedOutSession });
});

test("the loading session mock holds the request until the reset", async () => {
  await applyAccountMock({ session: "loading" });
  const held = askSession();

  const openBefore = await stillOpenAfter(held, 300);
  resetMockScenarios();

  expect(openBefore).toBe(true);
  await expect(held).resolves.toMatchObject({ status: 200, body: signedOutSession });
});

test("the failed session mock answers a 500 problem with a trace id", async () => {
  await applyAccountMock({ session: "failed" });

  const answer = await askSession();

  expect(answer).toStrictEqual({
    status: 500,
    type: "application/problem+json",
    retryAfter: null,
    body: failedAccountProblem,
  });
  expect(failedAccountProblem.traceId.trim()).not.toBe("");
  expect(failedAccountProblem).not.toHaveProperty("code");
});

test("an accepted sign-in makes the session route answer signed in, as the server does", async () => {
  const before = await askSession();
  await send("signIn", credentials);

  const after = await askSession();

  expect(before.body).toStrictEqual(signedOutSession);
  expect(after).toMatchObject({ status: 200, body: signedInSession });
});

test.each(["signOut", "resetPassword"] as const)(
  "an accepted %s makes the session route answer signed out",
  async (operation) => {
    await applyAccountMock({ session: "signed-in" });
    await call(operation);

    await expect(askSession()).resolves.toMatchObject({ status: 200, body: signedOutSession });
  },
);

test.each([
  { session: "signed-out", operation: "signIn", answer: "InvalidCredentials", body: signedOutSession },
  { session: "signed-out", operation: "signIn", answer: "failed", body: signedOutSession },
  { session: "signed-out", operation: "signIn", answer: "offline", body: signedOutSession },
  { session: "signed-out", operation: "signIn", answer: "invalid-response", body: signedOutSession },
  { session: "signed-in", operation: "signOut", answer: "failed", body: signedInSession },
  { session: "signed-in", operation: "resetPassword", answer: "LinkInvalid", body: signedInSession },
  { session: "signed-in", operation: "signIn", answer: "ok", body: signedInSession },
  { session: "signed-out", operation: "signOut", answer: "ok", body: signedOutSession },
  { session: "signed-out", operation: "signUp", answer: "ok", body: signedOutSession },
  { session: "signed-in", operation: "setLanguage", answer: "ok", body: signedInSession },
] as const)(
  "a $operation that answers $answer leaves the session route $session",
  async ({ session, operation, answer, body }) => {
    await applyAccountMock({ session, calls: { [operation]: answer } });
    await call(operation);

    await expect(askSession()).resolves.toMatchObject({ status: 200, body });
  },
);

test("a session route that fails keeps failing after an accepted sign-in", async () => {
  await applyAccountMock({ session: "failed" });
  await send("signIn", credentials);

  await expect(askSession()).resolves.toMatchObject({ status: 500, body: failedAccountProblem });
});

test.each<{ readonly name: string; readonly undo: () => unknown }>([
  { name: "the reset", undo: resetMockScenarios },
  { name: "a later session mock", undo: () => applyAccountMock({ session: "signed-out" }) },
])("$name brings the session route back to signed out after an accepted sign-in", async ({ undo }) => {
  await send("signIn", credentials);
  const afterSignIn = await askSession();

  await undo();
  const afterUndo = await askSession();

  expect(afterSignIn.body).toStrictEqual(signedInSession);
  expect(afterUndo).toMatchObject({ status: 200, body: signedOutSession });
});

test.each([
  ["ValidationFailed", 400],
  ["InvalidCredentials", 401],
  ["NotSignedIn", 401],
  ["EmailNotVerified", 403],
  ["DocumentsChanged", 409],
  ["LinkInvalid", 400],
  ["RateLimited", 429],
  ["RequestHeaderMissing", 400],
] as const)("a call mock answers the problem code %s with the status %i", async (code, status) => {
  await applyAccountMock({ calls: { signIn: code } });

  const answer = await answerOf(send("signIn", credentials));

  expect(answer).toMatchObject({
    status,
    type: "application/problem+json",
    retryAfter: null,
    body: { status, code, traceId: refusedProblemTraceId },
  });
});

test("a call mock answers a problem code with its retry time in Retry-After", async () => {
  await applyAccountMock({ calls: { signIn: { code: "RateLimited", retryAfterSeconds: 600 } } });

  const answer = await answerOf(send("signIn", credentials));

  expect(answer).toMatchObject({ status: 429, retryAfter: "600", body: { code: "RateLimited" } });
});

test("a call mock answers field errors as a 400 with the code ValidationFailed", async () => {
  const errors = [
    { field: "newPassword", code: "TooShort", limit: 12 },
    { field: "token", code: "Required" },
  ] as const;
  await applyAccountMock({ calls: { resetPassword: errors } });

  const answer = await answerOf(send("resetPassword", { newPassword: "short" }));

  expect(answer).toMatchObject({
    status: 400,
    type: "application/problem+json",
    body: { status: 400, code: "ValidationFailed", errors },
  });
});

test("a call mock that fails answers a 500 problem with a trace id and no code the app knows", async () => {
  await applyAccountMock({ calls: { signUp: "failed" } });

  const answer = await answerOf(send("signUp", credentials));

  expect(answer).toMatchObject({ status: 500, type: "application/problem+json", body: failedAccountProblem });
});

test("a call mock that is offline makes the call reject with the network error of the api module", async () => {
  await applyAccountMock({ calls: { signIn: "offline" } });

  await expect(signInThroughTheApiModule()).resolves.toBeInstanceOf(ApiNetworkError);
});

test("a call mock with an invalid response makes the call reject with the validation error", async () => {
  await applyAccountMock({ calls: { signIn: "invalid-response" } });

  const answer = await answerOf(send("signIn", credentials));
  const failure = await signInThroughTheApiModule();

  expect(answer).toMatchObject({ status: 200, body: invalidCallBody });
  expect(failure).toBeInstanceOf(ApiValidationError);
});

test("a held call is released by the reset and then answers success", async () => {
  await applyAccountMock({ calls: { signIn: "loading" } });
  const held = answerOf(send("signIn", credentials));

  const openBefore = await stillOpenAfter(held, 300);
  const sentWhileOpen = sentAccountRequests();
  resetMockScenarios();

  expect(openBefore).toBe(true);
  expect(sentWhileOpen).toStrictEqual([{ operation: "signIn", body: credentials }]);
  await expect(held).resolves.toMatchObject({ status: 204 });
});

test("the bodies of the sent calls can be read back by operation name, and the reset empties the list", async () => {
  await applyAccountMock({ calls: { signUp: "failed" } });
  await send("signIn", credentials);
  await send("setLanguage", { language: "es" });
  await send("signOut");
  await send("signUp", { email: credentials.email });
  await send("googleStart", startBody);
  await askSession();

  const sent = sentAccountRequests();
  resetMockScenarios();

  expect(sent).toStrictEqual([
    { operation: "signIn", body: credentials },
    { operation: "setLanguage", body: { language: "es" } },
    { operation: "signOut", body: undefined },
    { operation: "signUp", body: { email: credentials.email } },
    { operation: "googleStart", body: startBody },
  ]);
  expect(sentAccountRequests()).toStrictEqual([]);
});

test("a second applyAccountMock replaces the first for what it names and keeps the rest", async () => {
  await applyAccountMock({ session: "signed-in", calls: { signIn: "InvalidCredentials", signUp: "failed" } });
  await applyAccountMock({ calls: { signIn: "ok" } });

  const statuses = await Promise.all([
    answerOf(send("signIn", credentials)),
    answerOf(send("signUp", credentials)),
    askSession(),
  ]);

  expect(statuses.map((answer) => answer.status)).toStrictEqual([204, 500, 200]);
  expect(statuses[2].body).toStrictEqual(signedInSession);
});

test("a stop of the worker answers a held call, and a mock without a running worker throws", async () => {
  const loading: AccountCallAnswer = "loading";
  await applyAccountMock({ calls: { forgotPassword: loading } });
  const held = answerOf(send("forgotPassword", credentials));
  const openBefore = await stillOpenAfter(held, 300);

  await stopMockWorker();
  const withoutWorker = await applyAccountMock({ session: "signed-in" }).then(
    () => "applied",
    (reason: unknown) => String(reason),
  );
  await startMockWorker();

  expect(openBefore).toBe(true);
  await expect(held).resolves.toMatchObject({ status: 204 });
  expect(withoutWorker).toContain("The mock worker is not running");
});
