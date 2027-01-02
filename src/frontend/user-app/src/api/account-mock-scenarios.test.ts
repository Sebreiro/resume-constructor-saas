import { expect, test } from "vitest";
import {
  accountOperationNames,
  failedAccountProblem,
  invalidCallBody,
  mockPendingSignUpAddress,
  mockProviderAddress,
  refusedProblemTraceId,
  signedInSession,
  signedOutSession,
} from "./account-mock-scenarios";
import type { AccountCallAnswer, AccountOperationName } from "./account-mock-scenarios";
import { ApiHttpError, ApiNetworkError, ApiValidationError } from "./errors";
import { getGooglePendingSignUp, getSignInMethods, googleStart } from "./generated/endpoints/account/account";
import { GooglePendingSignUpResponseDto } from "./generated/model/google-pending-sign-up-response-dto.zod";
import { GoogleStartResponseDto } from "./generated/model/google-start-response-dto.zod";
import { SignInMethodsResponseDto } from "./generated/model/sign-in-methods-response-dto.zod";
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
  googleSignUp: ["POST", "/api/account/google/sign-up"],
  setPassword: ["POST", "/api/account/set-password"],
  removePassword: ["POST", "/api/account/remove-password"],
  googleUnlink: ["POST", "/api/account/google/unlink"],
};

const waysInRoute = "/api/account/sign-in-methods";

const passwordOnly = { hasPassword: true, hasGoogle: false } as const;

const googleOnly = { hasPassword: false, hasGoogle: true } as const;

const bothWays = { hasPassword: true, hasGoogle: true } as const;

const newPassword = { newPassword: "the words of a new password" } as const;

/**
 * The three calls that send no body.
 */
const callsWithoutRequestBody: readonly AccountOperationName[] = ["signOut", "removePassword", "googleUnlink"];

const pendingRoute = "/api/account/google/pending-sign-up";

const pendingBody = { state: "Pending", email: mockPendingSignUpAddress } as const;

const noPendingBody = { state: "None" } as const;

const acceptance = { acceptsDocuments: true, termsVersion: "a", privacyVersion: "b", language: "en" } as const;

const credentials = { email: "ada@example.test", password: "the words of the mock test" };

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
 * Sends one account call with the body a test does not care about: none for the three calls that have none, and the
 * credentials for every other call.
 *
 * @param operation - The operation to call.
 * @returns What the mock worker answered.
 */
const call = (operation: AccountOperationName): Promise<Answer> =>
  answerOf(send(operation, callsWithoutRequestBody.includes(operation) ? undefined : credentials));

const askSession = (): Promise<Answer> => answerOf(fetch("/api/account/session"));

const askPending = (): Promise<Answer> => answerOf(fetch(pendingRoute));

const askWaysIn = (): Promise<Answer> => answerOf(fetch(waysInRoute));

const waysInThroughTheApiModule = (): Promise<unknown> => getSignInMethods().catch((reason: unknown) => reason);

const pendingThroughTheApiModule = (): Promise<unknown> => getGooglePendingSignUp().catch((reason: unknown) => reason);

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

/**
 * The two calls a test sends both ways, by a plain request and through the api module: a call whose success has no
 * body, and the Google start, whose success has one. `accepted` is what the mock answers when it accepts the call.
 */
const sentBothWays = [
  {
    operation: "signIn",
    body: credentials,
    throughTheApiModule: signInThroughTheApiModule,
    accepted: { status: 204 },
  },
  {
    operation: "googleStart",
    body: startBody,
    throughTheApiModule: startThroughTheApiModule,
    accepted: { status: 200, body: { address: mockProviderAddress } },
  },
] as const;

test("with no mock applied the session is signed out", async () => {
  const answer = await askSession();

  expect(answer).toMatchObject({ status: 200, body: signedOutSession });
  expect(signedOutSession).toStrictEqual({ state: "SignedOut" });
});

test.each(callsWithoutAnswerBody)("with no mock applied %s answers success with no body", async (operation) => {
  const answer = await call(operation);

  expect(answer).toMatchObject({ status: 204, body: undefined });
});

test("the mock names thirteen calls, and the three calls that change a way in are among them", () => {
  expect(accountOperationNames).toHaveLength(13);
  expect(callsWithoutAnswerBody).toHaveLength(12);
  expect(callsWithoutAnswerBody).toEqual(expect.arrayContaining(["setPassword", "removePassword", "googleUnlink"]));
});

test("with no mock applied the ways-in route answers a password and no Google, which passes the schema", async () => {
  const answer = await askWaysIn();

  expect(answer).toMatchObject({ status: 200, type: "application/json" });
  expect(answer.body).toStrictEqual(passwordOnly);
  expect(SignInMethodsResponseDto.safeParse(answer.body).success).toBe(true);
});

test.each([
  ["password-only", passwordOnly],
  ["google-only", googleOnly],
  ["both", bothWays],
] as const)("the %s ways-in mock answers its two flags, also through the api module", async (waysIn, flags) => {
  await applyAccountMock({ waysIn });

  const answer = await askWaysIn();

  expect(answer.status).toBe(200);
  expect(answer.body).toStrictEqual(flags);
  await expect(waysInThroughTheApiModule()).resolves.toStrictEqual(flags);
});

test("the three failing ways-in mocks answer a 500 problem, no answer and a body outside the contract", async () => {
  await applyAccountMock({ waysIn: "failed" });
  const failed = await askWaysIn();
  await applyAccountMock({ waysIn: "offline" });
  const offline = await askWaysIn();
  const offlineInTheApp = await waysInThroughTheApiModule();
  await applyAccountMock({ waysIn: "invalid-response" });
  const invalid = await askWaysIn();

  expect(failed).toMatchObject({ status: 500, type: "application/problem+json", body: failedAccountProblem });
  expect(offline.status).toBe("no answer");
  expect(offlineInTheApp).toBeInstanceOf(ApiNetworkError);
  expect(invalid).toMatchObject({ status: 200, body: invalidCallBody });
  await expect(waysInThroughTheApiModule()).resolves.toBeInstanceOf(ApiValidationError);
});

test.each([
  { start: "google-only", operation: "setPassword", body: newPassword, end: bothWays },
  { start: "both", operation: "removePassword", body: undefined, end: googleOnly },
  { start: "both", operation: "googleUnlink", body: undefined, end: passwordOnly },
] as const)(
  "an accepted $operation changes the $start ways in, as the server does",
  async ({ start, operation, body, end }) => {
    await applyAccountMock({ waysIn: start });
    const accepted = await answerOf(send(operation, body));

    expect(accepted).toMatchObject({ status: 204, body: undefined });
    await expect(askWaysIn()).resolves.toMatchObject({ status: 200, body: end });
    expect(sentAccountRequests()).toStrictEqual([{ operation, body }]);
  },
);

test.each([
  { start: "google-only", operation: "setPassword", answer: "PasswordAlreadySet", status: 409, kept: googleOnly },
  { start: "google-only", operation: "setPassword", answer: "RateLimited", status: 429, kept: googleOnly },
  { start: "google-only", operation: "setPassword", answer: "failed", status: 500, kept: googleOnly },
  { start: "google-only", operation: "setPassword", answer: "offline", status: "no answer", kept: googleOnly },
  { start: "google-only", operation: "setPassword", answer: "invalid-response", status: 200, kept: googleOnly },
  { start: "both", operation: "removePassword", answer: "LastSignInMethod", status: 409, kept: bothWays },
  { start: "both", operation: "removePassword", answer: "failed", status: 500, kept: bothWays },
  { start: "both", operation: "removePassword", answer: "offline", status: "no answer", kept: bothWays },
  { start: "both", operation: "setPassword", answer: "ok", status: 204, kept: bothWays },
  { start: "password-only", operation: "setPassword", answer: "ok", status: 204, kept: passwordOnly },
  { start: "password-only", operation: "removePassword", answer: "ok", status: 204, kept: passwordOnly },
  { start: "google-only", operation: "removePassword", answer: "ok", status: 204, kept: googleOnly },
  { start: "both", operation: "signOut", answer: "ok", status: 204, kept: bothWays },
  { start: "both", operation: "googleUnlink", answer: "LastSignInMethod", status: 409, kept: bothWays },
  { start: "both", operation: "googleUnlink", answer: "offline", status: "no answer", kept: bothWays },
  { start: "google-only", operation: "googleUnlink", answer: "ok", status: 204, kept: googleOnly },
  { start: "password-only", operation: "googleUnlink", answer: "ok", status: 204, kept: passwordOnly },
] as const)(
  "a $operation that answers $answer leaves the $start ways in as they were",
  async ({ start, operation, answer, status, kept }) => {
    await applyAccountMock({ waysIn: start, calls: { [operation]: answer } });

    const answered = await call(operation);

    expect(answered.status).toBe(status);
    await expect(askWaysIn()).resolves.toMatchObject({ status: 200, body: kept });
  },
);

test("the two password calls answer their own refusals with the status 409 and the code", async () => {
  await applyAccountMock({ calls: { setPassword: "PasswordAlreadySet", removePassword: "LastSignInMethod" } });

  const refusals = await Promise.all([call("setPassword"), call("removePassword")]);

  expect(refusals.map(({ status, type }) => [status, type])).toStrictEqual([
    [409, "application/problem+json"],
    [409, "application/problem+json"],
  ]);
  expect(refusals.map(({ body }) => body)).toMatchObject([
    { code: "PasswordAlreadySet", traceId: refusedProblemTraceId },
    { code: "LastSignInMethod", traceId: refusedProblemTraceId },
  ]);
});

test("the set-password mock answers field errors for the new password", async () => {
  const errors = [{ field: "newPassword", code: "TooShort", limit: 12 }] as const;
  await applyAccountMock({ calls: { setPassword: errors } });

  const refused = await answerOf(send("setPassword", { newPassword: "short" }));

  expect(refused).toMatchObject({ status: 400, body: { status: 400, code: "ValidationFailed", errors } });
  expect(sentAccountRequests()).toStrictEqual([{ operation: "setPassword", body: { newPassword: "short" } }]);
});

test("a held set-password changes nothing, and the reset answers it and brings the first ways in back", async () => {
  await applyAccountMock({ waysIn: "google-only", calls: { setPassword: "loading" } });
  const held = answerOf(send("setPassword", newPassword));
  await expect.poll(sentAccountRequests).toHaveLength(1);

  const openBefore = await stillOpenAfter(held, 300);
  const waysWhileOpen = await askWaysIn();
  await applyAccountMock({ waysIn: "failed" });
  const failing = await askWaysIn();
  resetMockScenarios();

  expect(openBefore).toBe(true);
  expect(waysWhileOpen.body).toStrictEqual(googleOnly);
  expect(failing.status).toBe(500);
  await expect(held).resolves.toMatchObject({ status: 204 });
  await expect(askWaysIn()).resolves.toMatchObject({ status: 200, body: passwordOnly });
});

test("a ways-in mock leaves the session route and the pending route as they were", async () => {
  await applyAccountMock({ session: "signed-in", pendingSignUp: "pending" });
  await applyAccountMock({ waysIn: "both" });

  const answers = await Promise.all([askWaysIn(), askSession(), askPending()]);

  expect(answers.map(({ body }) => body)).toStrictEqual([bothWays, signedInSession, pendingBody]);
});

test("with no mock applied the pending sign-up route answers that there is none", async () => {
  const answer = await askPending();

  expect(answer).toMatchObject({ status: 200, body: noPendingBody });
  expect(answer.body).toStrictEqual({ state: "None" });
  expect(GooglePendingSignUpResponseDto.safeParse(answer.body).success).toBe(true);
});

test("the pending mock answers the fixed address, which passes the generated schema", async () => {
  await applyAccountMock({ pendingSignUp: "pending" });

  const answer = await askPending();

  expect(answer).toMatchObject({ status: 200, body: pendingBody });
  expect(GooglePendingSignUpResponseDto.safeParse(answer.body).success).toBe(true);
  expect(mockPendingSignUpAddress).toBe("grace@example.test");
  await expect(pendingThroughTheApiModule()).resolves.toStrictEqual(pendingBody);
});

test.each<{ readonly name: string; readonly undo: () => unknown }>([
  { name: "the reset", undo: resetMockScenarios },
  { name: "a later pending mock", undo: () => applyAccountMock({ pendingSignUp: "none" }) },
])("$name brings the pending sign-up route back to none", async ({ undo }) => {
  await applyAccountMock({ pendingSignUp: "pending" });
  const before = await askPending();

  await undo();

  expect(before.body).toStrictEqual(pendingBody);
  await expect(askPending()).resolves.toMatchObject({ status: 200, body: noPendingBody });
});

test("the failed pending mock answers a 500 problem with a trace id", async () => {
  await applyAccountMock({ pendingSignUp: "failed" });

  await expect(askPending()).resolves.toMatchObject({
    status: 500,
    type: "application/problem+json",
    body: failedAccountProblem,
  });
});

test("the offline pending mock ends the request, and the invalid one answers a body outside the contract", async () => {
  await applyAccountMock({ pendingSignUp: "offline" });
  const offline = await pendingThroughTheApiModule();
  await applyAccountMock({ pendingSignUp: "invalid-response" });
  const invalid = await askPending();

  expect(offline).toBeInstanceOf(ApiNetworkError);
  expect(invalid).toMatchObject({ status: 200, body: invalidCallBody });
  await expect(pendingThroughTheApiModule()).resolves.toBeInstanceOf(ApiValidationError);
});

test("a pending mock leaves the session route as it was, and a session mock the pending route", async () => {
  await applyAccountMock({ pendingSignUp: "pending" });
  await applyAccountMock({ session: "signed-in" });

  await expect(askPending()).resolves.toMatchObject({ status: 200, body: pendingBody });
  await expect(askSession()).resolves.toMatchObject({ status: 200, body: signedInSession });
});

test("an accepted Google sign-up signs in and ends the pending sign-up, as the server does", async () => {
  await applyAccountMock({ pendingSignUp: "pending" });
  const accepted = await answerOf(send("googleSignUp", acceptance));

  expect(accepted).toMatchObject({ status: 204, body: undefined });
  await expect(askSession()).resolves.toMatchObject({ status: 200, body: signedInSession });
  await expect(askPending()).resolves.toMatchObject({ status: 200, body: noPendingBody });
  expect(sentAccountRequests()).toStrictEqual([{ operation: "googleSignUp", body: acceptance }]);
});

test.each([
  ["failed", { status: 500, body: failedAccountProblem }],
  ["offline", { status: "no answer" }],
  ["invalid-response", { status: 200, body: invalidCallBody }],
  ["DocumentsChanged", { status: 409, body: { code: "DocumentsChanged", traceId: refusedProblemTraceId } }],
  ["GoogleSignUpExpired", { status: 409, body: { code: "GoogleSignUpExpired", traceId: refusedProblemTraceId } }],
  ["RateLimited", { status: 429, body: { code: "RateLimited" } }],
] as const)(
  "a Google sign-up mock that answers %s signs nobody in and keeps the pending sign-up",
  async (answer, expected) => {
    await applyAccountMock({ pendingSignUp: "pending", calls: { googleSignUp: answer } });

    const refused = await answerOf(send("googleSignUp", acceptance));

    expect(refused).toMatchObject(expected);
    await expect(askSession()).resolves.toMatchObject({ status: 200, body: signedOutSession });
    await expect(askPending()).resolves.toMatchObject({ status: 200, body: pendingBody });
  },
);

test("the Google sign-up mock answers field errors and a retry time as every call mock does", async () => {
  const errors = [{ field: "acceptsDocuments", code: "Required" }] as const;
  await applyAccountMock({ calls: { googleSignUp: errors } });
  const refused = await answerOf(send("googleSignUp", { ...acceptance, acceptsDocuments: false }));
  await applyAccountMock({ calls: { googleSignUp: { code: "RateLimited", retryAfterSeconds: 600 } } });
  const limited = await answerOf(send("googleSignUp", acceptance));

  expect(refused).toMatchObject({ status: 400, body: { status: 400, code: "ValidationFailed", errors } });
  expect(limited).toMatchObject({ status: 429, retryAfter: "600", body: { code: "RateLimited" } });
});

test("a held Google sign-up changes nothing until the reset answers it", async () => {
  await applyAccountMock({ pendingSignUp: "pending", calls: { googleSignUp: "loading" } });
  const held = answerOf(send("googleSignUp", acceptance));
  await expect.poll(sentAccountRequests).toHaveLength(1);

  const openBefore = await stillOpenAfter(held, 300);
  const pendingWhileOpen = await askPending();
  resetMockScenarios();

  expect(openBefore).toBe(true);
  expect(pendingWhileOpen.body).toStrictEqual(pendingBody);
  await expect(held).resolves.toMatchObject({ status: 204 });
  await expect(askSession()).resolves.toMatchObject({ status: 200, body: signedOutSession });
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
  const problem = { status, type: "application/problem+json", body: { status, code, traceId: refusedProblemTraceId } };
  await applyAccountMock({ calls: { googleStart: code } });

  const failure = await startThroughTheApiModule();

  await expect(answerOf(send("googleStart", startBody))).resolves.toMatchObject(problem);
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

test.each(["signed-in", "signed-out"] as const)(
  "an accepted Google start leaves the session route %s",
  async (session) => {
    await applyAccountMock({ session });
    await send("googleStart", startBody);

    await expect(askSession()).resolves.toMatchObject({
      status: 200,
      body: session === "signed-in" ? signedInSession : signedOutSession,
    });
  },
);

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

test.each([
  { route: "session", mock: { session: "loading" }, ask: askSession, body: signedOutSession },
  { route: "pending sign-up", mock: { pendingSignUp: "loading" }, ask: askPending, body: noPendingBody },
  { route: "ways-in", mock: { waysIn: "loading" }, ask: askWaysIn, body: passwordOnly },
] as const)("the loading $route mock holds the request until the reset", async ({ mock, ask, body }) => {
  await applyAccountMock(mock);
  const held = ask();

  const openBefore = await stillOpenAfter(held, 300);
  resetMockScenarios();

  expect(openBefore).toBe(true);
  await expect(held).resolves.toMatchObject({ status: 200, body });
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

test.for(sentBothWays)(
  "a $operation mock with an invalid response makes the call reject with the validation error",
  async ({ operation, body, throughTheApiModule }) => {
    await applyAccountMock({ calls: { [operation]: "invalid-response" } });

    const answer = await answerOf(send(operation, body));
    const failure = await throughTheApiModule();

    expect(answer).toMatchObject({ status: 200, body: invalidCallBody });
    expect(failure).toBeInstanceOf(ApiValidationError);
  },
);

test.for(sentBothWays)(
  "a held $operation is released by the reset and then answers as an accepted call does",
  async ({ operation, body, accepted }) => {
    await applyAccountMock({ calls: { [operation]: "loading" } });
    const held = answerOf(send(operation, body));
    await expect.poll(sentAccountRequests).toHaveLength(1);

    const openBefore = await stillOpenAfter(held, 300);
    const sentWhileOpen = sentAccountRequests();
    resetMockScenarios();

    expect(openBefore).toBe(true);
    expect(sentWhileOpen).toStrictEqual([{ operation, body }]);
    await expect(held).resolves.toMatchObject(accepted);
  },
);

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
  await expect.poll(sentAccountRequests).toHaveLength(1);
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
