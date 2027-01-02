import type * as MswModule from "msw";
import type { HttpHandler, RequestHandler } from "msw";
import type { ApiFieldError } from "./errors";
import type * as AccountMswModule from "./generated/mocks/account/account.msw";
import type { ProblemCodeOutput } from "./generated/model/problem-code.zod";

/**
 * The names of the thirteen account calls a mock can answer, as the contract names the operations. The session route,
 * the route of the pending Google sign-up and the route of the ways in are not among them: their answers are the
 * `session`, the `pendingSignUp` and the `waysIn` of an {@link AccountMock}.
 */
export const accountOperationNames = [
  "signUp",
  "verifyEmail",
  "resendVerification",
  "signIn",
  "signOut",
  "forgotPassword",
  "resetPassword",
  "setLanguage",
  "googleStart",
  "googleSignUp",
  "setPassword",
  "removePassword",
  "googleUnlink",
] as const;

/**
 * For component tests only. The name of one account call.
 */
export type AccountOperationName = (typeof accountOperationNames)[number];

/**
 * For component tests only. What the session route answers: `signed-in` answers {@link signedInSession},
 * `signed-in-as-another` answers {@link anotherSignedInSession}, the session of a second account, `signed-out`
 * answers {@link signedOutSession}, `loading` holds the request until the mocks are reset, and `failed` answers
 * {@link failedAccountProblem} with the status 500.
 *
 * The session follows the calls, as it does on the server: a sign-in or a Google sign-up that answers `ok` turns
 * `signed-out` into `signed-in`, and a sign-out or a password reset that answers `ok` turns either signed-in answer
 * into `signed-out`. So a test of a sign-in sets no session answer after the page is on the screen. A call with any
 * other answer changes nothing, and `loading` and `failed` stay as the test set them.
 */
export type AccountSessionMock = "signed-in" | "signed-in-as-another" | "signed-out" | "loading" | "failed";

/**
 * For component tests only. What the route of the pending Google sign-up answers: `pending` answers
 * {@link pendingGoogleSignUp}, with the fixed address {@link mockPendingSignUpAddress}; `none` answers
 * {@link noGoogleSignUp}; `loading` holds the request until the mocks are reset, and then answers as `none` does;
 * `failed` answers {@link failedAccountProblem} with the status 500; `offline` ends the request with a network
 * error; and `invalid-response` answers 200 with {@link invalidCallBody}.
 *
 * The answer follows the Google sign-up, as it does on the server: a Google sign-up that answers `ok` turns
 * `pending` into `none`, because the server ends the pending sign-up when it makes the account. A Google sign-up
 * with any other answer changes nothing, and every other value stays as the test set it.
 */
export type AccountPendingSignUpMock = "pending" | "none" | "loading" | "failed" | "offline" | "invalid-response";

/**
 * For component tests only. What the route of the ways in answers, which tells how the signed-in account can be
 * opened: `password-only` answers a password and no Google account, `google-only` a Google account and no
 * password, and `both` the two. `loading` holds the request until the mocks are reset, and then answers as
 * `password-only` does; `failed` answers {@link failedAccountProblem} with the status 500; `offline` ends the
 * request with a network error; and `invalid-response` answers 200 with {@link invalidCallBody}.
 *
 * The answer follows the three calls that change a way in, as it does on the server: a `setPassword` that answers
 * `ok` turns `google-only` into `both`, a `removePassword` that answers `ok` turns `both` into `google-only`, and a
 * `googleUnlink` that answers `ok` turns `both` into `password-only`. So a test of a change sets no ways-in answer
 * after the page is on the screen. A connect changes nothing here: it ends on the server, after a trip the mock
 * does not make, so a test of its result names the ways in itself. A call with any other answer changes
 * nothing, and every other value stays as the test set it: the mock does not refuse a call by itself, so a test
 * that wants the refusal of the server names it as the answer of the call.
 */
export type AccountWaysInMock =
  "password-only" | "google-only" | "both" | "loading" | "failed" | "offline" | "invalid-response";

/**
 * For component tests only. What one account call answers.
 *
 * - `ok` answers 204 with no body, as the server does for every account call but one: the Google start answers 200
 *   with {@link mockProviderAddress} as its `address`.
 * - `loading` holds the request until the mocks are reset, and then answers as `ok` does.
 * - `failed` answers {@link failedAccountProblem} with the status 500: a problem with a trace id and no code.
 * - `offline` ends the request with a network error, so the call rejects with `ApiNetworkError`.
 * - `invalid-response` answers 200 with {@link invalidCallBody}, so the call rejects with `ApiValidationError`.
 * - A problem code answers a problem with that code, the status the server gives it and the trace id
 *   {@link refusedProblemTraceId}. The object form adds the retry time as the `Retry-After` header.
 * - A list of field errors answers 400 with the code `ValidationFailed` and the list as the problem's `errors`.
 *
 * A call that times out is not in the list: the mock worker cannot produce one in the time of a test.
 */
export type AccountCallAnswer =
  | "ok"
  | "loading"
  | "failed"
  | "offline"
  | "invalid-response"
  | ProblemCodeOutput
  | { readonly code: ProblemCodeOutput; readonly retryAfterSeconds?: number }
  | readonly ApiFieldError[];

/**
 * For component tests only. The state of the account API for a test: what the session route, the route of the
 * pending Google sign-up and the route of the ways in answer from now on, until an accepted call or a later mock
 * changes it, and what each named call answers. A member that is left out keeps what was in place before.
 */
export interface AccountMock {
  /** What the session route answers. */
  readonly session?: AccountSessionMock;

  /** What the route of the pending Google sign-up answers. */
  readonly pendingSignUp?: AccountPendingSignUpMock;

  /** What the route of the ways in answers. */
  readonly waysIn?: AccountWaysInMock;

  /** What each named call answers. */
  readonly calls?: Readonly<Partial<Record<AccountOperationName, AccountCallAnswer>>>;
}

/**
 * For component tests only. One account call the app sent to the mock worker.
 */
export interface SentAccountRequest {
  /** The operation that was called. */
  readonly operation: AccountOperationName;

  /** The JSON body of the request, or `undefined` for a call without one, as the sign-out is. */
  readonly body: unknown;
}

/**
 * The fixed body of the `signed-in` session mock, so the component tests see the same address and language on
 * every run.
 */
export const signedInSession = { state: "SignedIn", email: "ada@example.test", language: "en" } as const;

/**
 * The fixed body of the `signed-in-as-another` session mock: the session of a second account, for a test of a browser
 * that one person uses after the other.
 */
export const anotherSignedInSession = { state: "SignedIn", email: "lin@example.test", language: "en" } as const;

/**
 * The fixed body of the `signed-out` session mock: the state alone, as the server answers a visitor.
 */
export const signedOutSession = { state: "SignedOut" } as const;

/**
 * The bodies of the two session mocks that answer a signed-in user.
 */
const signedInSessions: Readonly<Partial<Record<AccountSessionMock, object>>> = {
  "signed-in": signedInSession,
  "signed-in-as-another": anotherSignedInSession,
};

/**
 * The trace id of every problem a call mock answers for a problem code or for field errors. A screen shows no trace
 * id for a problem whose code it knows, so a test can look for this value and expect not to find it.
 */
export const refusedProblemTraceId = "00-mock-trace-02";

/**
 * The problem-details body of the `failed` session mock and of the `failed` call answer. Its `title` and its
 * `detail` stand for server text a screen must never show; its `traceId` is the one value of the body a screen may
 * show. It has no code, so the app reads it as a failed request.
 */
export const failedAccountProblem = {
  type: "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  title: "The account service failed.",
  status: 500,
  detail: "AccountStore.FindByEmailAsync threw SqliteException at line 87.",
  traceId: "00-mock-trace-01",
} as const;

/**
 * The fixed body of the `invalid-response` call answer. No account call has an answer body of this shape in the
 * contract, so the api module refuses it.
 */
export const invalidCallBody = { answer: "outside the contract" } as const;

/**
 * For component tests only. The address the `ok` answer of the Google start holds, where the server answers the
 * page of the sign-in provider. It is an absolute address of another origin that no test ever loads: a test of a
 * screen stands in for the function that leaves for the provider and expects this value there.
 */
export const mockProviderAddress = "https://provider.example.test/authorize?state=mock-state";

/**
 * For component tests only. The address of the pending Google sign-up the `pending` mock answers: the address that
 * came from Google, which the consent page shows. It differs from the address of the signed-in session mock, so a
 * test tells the two apart.
 */
export const mockPendingSignUpAddress = "grace@example.test";

/**
 * The fixed body of the `pending` mock of the pending Google sign-up.
 */
export const pendingGoogleSignUp = { state: "Pending", email: mockPendingSignUpAddress } as const;

/**
 * The fixed body of the `none` mock of the pending Google sign-up: the state alone.
 */
export const noGoogleSignUp = { state: "None" } as const;

/**
 * The bodies of the three ways-in mocks that answer the ways in.
 */
const waysInBodies = {
  "password-only": { hasPassword: true, hasGoogle: false },
  "google-only": { hasPassword: false, hasGoogle: true },
  both: { hasPassword: true, hasGoogle: true },
} as const;

/**
 * The account mock the worker starts with and returns to at every reset: the session is signed out, no Google
 * sign-up is pending, the account has a password and no Google account, and every call answers success, so a test
 * of a screen that does not care about the account needs no setup.
 */
export const defaultAccountMock: AccountMock = {
  session: "signed-out",
  pendingSignUp: "none",
  waysIn: "password-only",
  calls: {
    signUp: "ok",
    verifyEmail: "ok",
    resendVerification: "ok",
    signIn: "ok",
    signOut: "ok",
    forgotPassword: "ok",
    resetPassword: "ok",
    setLanguage: "ok",
    googleStart: "ok",
    googleSignUp: "ok",
    setPassword: "ok",
    removePassword: "ok",
    googleUnlink: "ok",
  },
};

/**
 * The status the server gives each problem code. It is the one place of the mocks that knows them.
 */
const statusOfProblemCode: Readonly<Record<ProblemCodeOutput, number>> = {
  ValidationFailed: 400,
  InvalidCredentials: 401,
  NotSignedIn: 401,
  EmailNotVerified: 403,
  DocumentsChanged: 409,
  LinkInvalid: 400,
  RateLimited: 429,
  RequestHeaderMissing: 400,
  LastSignInMethod: 409,
  PasswordAlreadySet: 409,
  GoogleAlreadyConnected: 409,
  GoogleSignUpExpired: 409,
  NotFound: 404,
  ItemChanged: 409,
  OrderChanged: 409,
  LastRole: 409,
  ListFull: 409,
  LibraryFull: 409,
};

interface MockTools {
  readonly http: typeof MswModule.http;
  readonly HttpResponse: typeof MswModule.HttpResponse;
  readonly generated: typeof AccountMswModule;
}

type AnswerTools = Pick<MockTools, "HttpResponse">;

type CallHandlerFactory = (onRequest?: (info: { readonly request: Request }) => Promise<void>) => HttpHandler;

/**
 * For component tests only. An answer of a mock that is no success: a failed request of each kind, a problem code or
 * a list of field errors.
 */
export type RefusingAnswer = Exclude<AccountCallAnswer, "ok" | "loading">;

/**
 * How an accepted call changes what the session route answers: from each of the named states to the other, and
 * nothing from any other state. A call that is not in the list never changes the session.
 */
const sessionChanges: Readonly<
  Partial<
    Record<AccountOperationName, { readonly from: readonly AccountSessionMock[]; readonly to: AccountSessionMock }>
  >
> = {
  signIn: { from: ["signed-out"], to: "signed-in" },
  googleSignUp: { from: ["signed-out"], to: "signed-in" },
  signOut: { from: ["signed-in", "signed-in-as-another"], to: "signed-out" },
  resetPassword: { from: ["signed-in", "signed-in-as-another"], to: "signed-out" },
};

/**
 * How an accepted call changes what the route of the ways in answers: from the one state to the other, and nothing
 * from any other state. A call that is not in the list never changes the ways in.
 */
const waysInChanges: Readonly<
  Partial<Record<AccountOperationName, { readonly from: AccountWaysInMock; readonly to: AccountWaysInMock }>>
> = {
  setPassword: { from: "google-only", to: "both" },
  removePassword: { from: "both", to: "google-only" },
  googleUnlink: { from: "both", to: "password-only" },
};

const firstSession: AccountSessionMock = "signed-out";

/**
 * What the session route answers now. The one handler of the session route reads it when a request arrives, so a
 * call the mock worker accepted changes the answer of the next session request with no new handler.
 */
let sessionNow: AccountSessionMock = firstSession;

/**
 * For component tests only. Tells what the session route answers now, for a mock of another part of the API whose
 * answer depends on who is signed in.
 *
 * @returns The session of the account mock.
 */
export const mockedSession = (): AccountSessionMock => sessionNow;

const firstPendingSignUp: AccountPendingSignUpMock = "none";

/**
 * What the route of the pending Google sign-up answers now. Its one handler reads it when a request arrives, as
 * the handler of the session route reads {@link sessionNow}.
 */
let pendingSignUpNow: AccountPendingSignUpMock = firstPendingSignUp;

const firstWaysIn = "password-only" satisfies AccountWaysInMock;

/**
 * What the route of the ways in answers now. Its one handler reads it when a request arrives, as the handler of the
 * session route reads {@link sessionNow}.
 */
let waysInNow: AccountWaysInMock = firstWaysIn;

const sentRequests: SentAccountRequest[] = [];

const openRequests = new Set<() => void>();

const holdUntilReleased = (): Promise<void> =>
  new Promise((release) => {
    openRequests.add(release);
  });

/**
 * For component tests only. Answers every request an account mock holds: a held session request answers signed
 * out, and a held call answers success. The mock worker calls it when the mocks are reset and before it stops,
 * because the stop of the MSW worker waits until every request the worker took has its answer.
 */
export const releaseHeldAccountRequests = (): void => {
  const releases = [...openRequests];
  openRequests.clear();
  releases.forEach((release) => {
    release();
  });
};

/**
 * For component tests only. Reads the account calls the mock handlers took since the last reset, in the order they
 * arrived. A call is in the list before it gets its answer, so a held call is there too. The session request is
 * not a call and is not in the list.
 *
 * @returns A copy of the list.
 */
export const recordedAccountRequests = (): readonly SentAccountRequest[] => [...sentRequests];

/**
 * For component tests only. Empties the list of the sent account calls, answers every held account request and
 * makes the session route answer signed out, the route of the pending Google sign-up answer none and the route of
 * the ways in answer a password alone again.
 */
export const resetAccountMockState = (): void => {
  sentRequests.length = 0;
  sessionNow = firstSession;
  pendingSignUpNow = firstPendingSignUp;
  waysInNow = firstWaysIn;
  releaseHeldAccountRequests();
};

/**
 * Changes what the session route answers after a call the mock worker accepted, as {@link sessionChanges} says,
 * ends a pending Google sign-up after an accepted Google sign-up, and changes what the route of the ways in answers,
 * as {@link waysInChanges} says.
 *
 * @param operation - The accepted call.
 */
const followAcceptedCall = (operation: AccountOperationName): void => {
  const change = sessionChanges[operation];
  if (change?.from.includes(sessionNow) === true) {
    sessionNow = change.to;
  }
  if (operation === "googleSignUp" && pendingSignUpNow === "pending") {
    pendingSignUpNow = "none";
  }
  const waysInChange = waysInChanges[operation];
  if (waysInChange?.from === waysInNow) {
    waysInNow = waysInChange.to;
  }
};

const record = async (operation: AccountOperationName, request: Request): Promise<void> => {
  const text = await request.clone().text();
  sentRequests.push({ operation, body: text === "" ? undefined : (JSON.parse(text) as unknown) });
};

const refusedProblem = (code: ProblemCodeOutput, errors?: readonly ApiFieldError[]) => ({
  type: "https://tools.ietf.org/html/rfc9110#section-15.5",
  title: "The account request was refused.",
  status: statusOfProblemCode[code],
  detail: "AccountEndpoints refused the request; the server log has the reason.",
  code,
  ...(errors === undefined ? {} : { errors }),
  traceId: refusedProblemTraceId,
});

const problemResponse = (tools: AnswerTools, problem: { readonly status: number }, retryAfterSeconds?: number) =>
  tools.HttpResponse.json(problem, {
    status: problem.status,
    headers: {
      "Content-Type": "application/problem+json",
      ...(retryAfterSeconds === undefined ? {} : { "Retry-After": String(retryAfterSeconds) }),
    },
  });

/**
 * For component tests only. Builds the response of an answer that is no success, for the mocks of every part of the
 * API: a problem has the status the server gives its code.
 *
 * @param tools - The response class of MSW.
 * @param answer - The answer.
 * @returns The response.
 */
export const responseOf = (tools: AnswerTools, answer: RefusingAnswer): Response => {
  if (answer === "failed") {
    return problemResponse(tools, failedAccountProblem);
  }
  if (answer === "offline") {
    return tools.HttpResponse.error();
  }
  if (answer === "invalid-response") {
    return tools.HttpResponse.json(invalidCallBody, { status: 200 });
  }
  if (typeof answer === "string") {
    return problemResponse(tools, refusedProblem(answer));
  }
  if ("code" in answer) {
    return problemResponse(tools, refusedProblem(answer.code), answer.retryAfterSeconds);
  }
  return problemResponse(tools, refusedProblem("ValidationFailed", answer));
};

const callHandlerFactories = (
  generated: typeof AccountMswModule,
): Readonly<Record<AccountOperationName, CallHandlerFactory>> => ({
  signUp: generated.getSignUpMockHandler,
  verifyEmail: generated.getVerifyEmailMockHandler,
  resendVerification: generated.getResendVerificationMockHandler,
  signIn: generated.getSignInMockHandler,
  signOut: generated.getSignOutMockHandler,
  forgotPassword: generated.getForgotPasswordMockHandler,
  resetPassword: generated.getResetPasswordMockHandler,
  setLanguage: generated.getSetLanguageMockHandler,
  googleStart: (onRequest) =>
    generated.getGoogleStartMockHandler(async (info) => {
      await onRequest?.(info);
      return { address: mockProviderAddress };
    }),
  googleSignUp: generated.getGoogleSignUpMockHandler,
  setPassword: generated.getSetPasswordMockHandler,
  removePassword: generated.getRemovePasswordMockHandler,
  googleUnlink: generated.getGoogleUnlinkMockHandler,
});

/**
 * Builds the handler of one call. The generated handler always answers success, which is 204 for every call but the
 * Google start and the fixed address for that one, so `ok` and `loading` use it with a function that runs before
 * its answer, and every other answer is a handler of its own on the generated handler's method and path. Either way
 * the call is written down before it is answered. A call that answers `ok` also changes what the session route
 * answers, before its own answer leaves; a held call changes nothing, because it is answered only when the mocks
 * are reset.
 *
 * @param tools - MSW and the generated account mocks.
 * @param operation - The call.
 * @param answer - What the call answers.
 * @returns The handler.
 */
const callHandler = (tools: MockTools, operation: AccountOperationName, answer: AccountCallAnswer): HttpHandler => {
  const generatedHandler = callHandlerFactories(tools.generated)[operation];
  if (answer === "ok" || answer === "loading") {
    return generatedHandler(async ({ request }) => {
      await record(operation, request);
      if (answer === "loading") {
        await holdUntilReleased();
        return;
      }
      followAcceptedCall(operation);
    });
  }
  const { method, path } = generatedHandler().info;
  const route = method === "PUT" ? tools.http.put : tools.http.post;
  return route(path, async ({ request }) => {
    await record(operation, request);
    return responseOf(tools, answer);
  });
};

/**
 * Builds the handler of the session route. It answers what the session is when the request arrives, and not what
 * it was when the handler was built, so one handler serves every session a test sets and every change an accepted
 * call makes.
 *
 * @param tools - MSW and the generated account mocks.
 * @returns The handler.
 */
const sessionHandler = (tools: MockTools): HttpHandler =>
  tools.http.get(tools.generated.getGetSessionMockHandler().info.path, async () => {
    const session = sessionNow;
    if (session === "failed") {
      return problemResponse(tools, failedAccountProblem);
    }
    if (session === "loading") {
      await holdUntilReleased();
    }
    return tools.HttpResponse.json(signedInSessions[session] ?? signedOutSession, { status: 200 });
  });

/**
 * Builds the handler of the route of the pending Google sign-up. It answers what the mock says when the request
 * arrives, and not what it said when the handler was built, as the handler of the session route does. A held
 * request answers that no sign-up is pending once it is released.
 *
 * @param tools - MSW and the generated account mocks.
 * @returns The handler.
 */
const pendingSignUpHandler = (tools: MockTools): HttpHandler =>
  tools.http.get(tools.generated.getGetGooglePendingSignUpMockHandler().info.path, async () => {
    const pending = pendingSignUpNow;
    if (pending === "failed" || pending === "offline" || pending === "invalid-response") {
      return responseOf(tools, pending);
    }
    if (pending === "loading") {
      await holdUntilReleased();
    }
    return tools.HttpResponse.json(pending === "pending" ? pendingGoogleSignUp : noGoogleSignUp, { status: 200 });
  });

/**
 * Builds the handler of the route of the ways in. It answers what the mock says when the request arrives, and not
 * what it said when the handler was built, as the handler of the session route does. A held request answers a
 * password alone once it is released.
 *
 * @param tools - MSW and the generated account mocks.
 * @returns The handler.
 */
const waysInHandler = (tools: MockTools): HttpHandler =>
  tools.http.get(tools.generated.getGetSignInMethodsMockHandler().info.path, async () => {
    const waysIn = waysInNow;
    if (waysIn === "failed" || waysIn === "offline" || waysIn === "invalid-response") {
      return responseOf(tools, waysIn);
    }
    if (waysIn === "loading") {
      await holdUntilReleased();
    }
    return tools.HttpResponse.json(waysInBodies[waysIn === "loading" ? firstWaysIn : waysIn], { status: 200 });
  });

/**
 * For component tests only. Puts an account mock in place and builds its MSW handlers: one for the session route
 * when the mock names a session, one for the route of the pending Google sign-up and one for the route of the ways
 * in when the mock names their answers, and one for each call it names. A session, a pending answer or a ways-in
 * answer the mock names is what its route answers from then on; whatever the mock leaves out gets no handler and
 * keeps what was in place before. MSW and the generated mocks are loaded with dynamic imports, so the production
 * bundle carries no mock code.
 *
 * @param mock - The state of the account API.
 * @returns The handlers: the session's first, then the one of the pending sign-up, the one of the ways in, and the
 * calls'.
 */
export const createAccountMockHandlers = async (mock: AccountMock): Promise<readonly RequestHandler[]> => {
  const [generated, { HttpResponse, http }] = await Promise.all([
    import("./generated/mocks/account/account.msw"),
    import("msw"),
  ]);
  const tools: MockTools = { HttpResponse, http, generated };
  sessionNow = mock.session ?? sessionNow;
  pendingSignUpNow = mock.pendingSignUp ?? pendingSignUpNow;
  waysInNow = mock.waysIn ?? waysInNow;
  const sessionHandlers = mock.session === undefined ? [] : [sessionHandler(tools)];
  const pendingHandlers = mock.pendingSignUp === undefined ? [] : [pendingSignUpHandler(tools)];
  const waysInHandlers = mock.waysIn === undefined ? [] : [waysInHandler(tools)];
  const callHandlers = accountOperationNames.flatMap((operation) => {
    const answer = mock.calls?.[operation];
    return answer === undefined ? [] : [callHandler(tools, operation, answer)];
  });
  return [...sessionHandlers, ...pendingHandlers, ...waysInHandlers, ...callHandlers];
};
