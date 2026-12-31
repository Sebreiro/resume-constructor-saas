import type { RequestHandler } from "msw";
import type { ApiFieldError } from "./errors";
import type { ProblemCodeOutput } from "./generated/model/problem-code.zod";

/**
 * The names of the account calls a mock can answer, as the contract names the operations.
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
] as const;

/**
 * For component tests only. The name of one account call.
 */
export type AccountOperationName = (typeof accountOperationNames)[number];

/**
 * For component tests only. What the session route answers.
 */
export type AccountSessionMock = "signed-in" | "signed-out" | "loading" | "failed";

/**
 * For component tests only. What one account call answers.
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
 * For component tests only. The state of the account API for a test.
 */
export interface AccountMock {
  /** What the session route answers. */
  readonly session?: AccountSessionMock;

  /** What each named call answers. */
  readonly calls?: Readonly<Partial<Record<AccountOperationName, AccountCallAnswer>>>;
}

/**
 * For component tests only. One account call the app sent.
 */
export interface SentAccountRequest {
  /** The operation that was called. */
  readonly operation: AccountOperationName;

  /** The JSON body of the request, or `undefined` for a call without one. */
  readonly body: unknown;
}

/**
 * The fixed body of the `signed-in` session mock.
 */
export const signedInSession = { state: "SignedIn", email: "ada@example.test", language: "en" } as const;

/**
 * The fixed body of the `signed-out` session mock.
 */
export const signedOutSession = { state: "SignedOut" } as const;

/**
 * The trace id of a refused call.
 */
export const refusedProblemTraceId = "00-mock-trace-02";

/**
 * The problem-details body of a failed account request.
 */
export const failedAccountProblem = {
  type: "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  title: "The account service failed.",
  status: 500,
  detail: "AccountStore.FindByEmailAsync threw SqliteException at line 87.",
  traceId: "00-mock-trace-01",
} as const;

/**
 * The fixed body of the `invalid-response` answer.
 */
export const invalidCallBody = { answer: "outside the contract" } as const;

/**
 * Builds the handlers of an account mock. Not built yet: it builds none.
 *
 * @returns No handler.
 */
export const createAccountMockHandlers: (mock: AccountMock) => Promise<readonly RequestHandler[]> = () =>
  Promise.resolve([]);
