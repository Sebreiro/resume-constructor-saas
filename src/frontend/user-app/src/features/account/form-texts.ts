import type { FieldErrorCode, ProblemCode, RequestDisplayState } from "@/api";
import { passwordMaxLength, passwordMinLength } from "./field-checks";
import type { FieldError } from "./field-checks";

/**
 * A field of an account form, by the name of its member in the request body: the server names a field error by it.
 */
export type AccountField = "email" | "password" | "newPassword" | "acceptsDocuments";

/**
 * A page of the account feature, as the texts name it: the first part of the keys of its own texts.
 */
export type AccountPage = "signUp" | "signIn" | "forgot" | "reset" | "verify" | "account" | "googleSignUp" | "waysIn";

/**
 * The key of the text of a field error, in the `account` translation files.
 */
export type FieldErrorKey =
  | "fieldError.emailRequired"
  | "fieldError.emailInvalid"
  | "fieldError.passwordRequired"
  | "fieldError.passwordTooShort"
  | "fieldError.passwordTooLong"
  | "fieldError.consentRequired"
  | "fieldError.unknown";

/**
 * The key of the text of a problem a form knows, in the `account` translation files.
 */
export type ProblemKey =
  | "problem.rateLimited"
  | "problem.documentsChanged"
  | "problem.invalidCredentials"
  | "problem.emailNotVerified"
  | "problem.resetLinkInvalid"
  | "problem.verifyLinkInvalid"
  | "problem.lastSignInMethod"
  | "problem.passwordAlreadySet"
  | "problem.googleAlreadyConnected";

/**
 * The key of the text of a request that failed, in the shared (`common`) translation files.
 */
export type RequestKey = "request.failed" | "request.offline" | "request.timedOut" | "request.invalidResponse";

/**
 * The text of a field error, as a form passes it to the translation function of the `account` texts.
 */
export interface FieldErrorText {
  /** The key of the text. */
  readonly key: FieldErrorKey;

  /** The values the text takes: `min` or `max` for a length, and none otherwise. */
  readonly values: Readonly<Record<string, number>>;
}

/**
 * What a form shows for a request that went wrong, as keys: the text, and the trace id line when it has one. It
 * holds no text.
 */
export interface FormProblem {
  /** The key of the text and the translation files that hold it. */
  readonly text:
    | { readonly namespace: "account"; readonly key: ProblemKey }
    | { readonly namespace: "common"; readonly key: RequestKey };

  /** The values of the trace id line, the text `request.traceId` of the shared files; there is no line when absent. */
  readonly traceIdLine?: { readonly traceId: string };
}

/**
 * The field errors of a refused request, as one page reads them.
 */
export interface PageFieldErrors {
  /** The server's error of each field of the page that has one: the first the server named for the field. */
  readonly errors: Readonly<Partial<Record<AccountField, FieldError>>>;

  /** Whether the server named a field the page does not have, which no field of the page can show. */
  readonly hasOtherField: boolean;
}

const generalFieldKey = "fieldError.unknown";

const passwordKeys: Readonly<Record<FieldErrorCode, FieldErrorKey>> = {
  Required: "fieldError.passwordRequired",
  InvalidEmail: generalFieldKey,
  TooShort: "fieldError.passwordTooShort",
  TooLong: "fieldError.passwordTooLong",
  Invalid: generalFieldKey,
};

/**
 * The text of each field code on each field. Every code of the contract has an entry, so a new code fails the type
 * check here until it has a text; a code with no text of its own on a field shows the general field text.
 */
const fieldErrorKeys: Readonly<Record<AccountField, Readonly<Record<FieldErrorCode, FieldErrorKey>>>> = {
  email: {
    Required: "fieldError.emailRequired",
    InvalidEmail: "fieldError.emailInvalid",
    TooShort: generalFieldKey,
    TooLong: generalFieldKey,
    Invalid: generalFieldKey,
  },
  password: passwordKeys,
  newPassword: passwordKeys,
  acceptsDocuments: {
    Required: "fieldError.consentRequired",
    InvalidEmail: generalFieldKey,
    TooShort: generalFieldKey,
    TooLong: generalFieldKey,
    Invalid: generalFieldKey,
  },
};

/**
 * The text of each problem code but the link code, on every page. Every code of the contract has an entry, so a new
 * code fails the type check here until it is decided. A code with `undefined` has no text of its own. A refused
 * request (`ValidationFailed`) shows its field errors, and a form never meets `NotSignedIn` or
 * `RequestHeaderMissing`. The last four codes belong to the ways to sign in. The first three have their texts,
 * which a row of the section "Ways to sign in" of the account page shows. The consent page of a Google sign-up
 * shows its ended view for `GoogleSignUpExpired` and no text of the code.
 */
const problemKeys: Readonly<Record<Exclude<ProblemCode, "LinkInvalid">, ProblemKey | undefined>> = {
  ValidationFailed: undefined,
  InvalidCredentials: "problem.invalidCredentials",
  NotSignedIn: undefined,
  EmailNotVerified: "problem.emailNotVerified",
  DocumentsChanged: "problem.documentsChanged",
  RateLimited: "problem.rateLimited",
  RequestHeaderMissing: undefined,
  LastSignInMethod: "problem.lastSignInMethod",
  PasswordAlreadySet: "problem.passwordAlreadySet",
  GoogleAlreadyConnected: "problem.googleAlreadyConnected",
  GoogleSignUpExpired: undefined,
};

/**
 * The text of the link code on each page: the reset page and the verification page each have their own, and no
 * other page opens a link.
 */
const linkProblemKeys: Readonly<Record<AccountPage, ProblemKey | undefined>> = {
  signUp: undefined,
  signIn: undefined,
  forgot: undefined,
  reset: "problem.resetLinkInvalid",
  verify: "problem.verifyLinkInvalid",
  account: undefined,
  googleSignUp: undefined,
  waysIn: undefined,
};

const requestKeys: Readonly<Record<"failed" | "offline" | "timed-out" | "invalid-response", RequestKey>> = {
  failed: "request.failed",
  offline: "request.offline",
  "timed-out": "request.timedOut",
  "invalid-response": "request.invalidResponse",
};

/**
 * The fields of each page, by the names of the members of its request body.
 */
const pageFields: Readonly<Record<AccountPage, readonly AccountField[]>> = {
  signUp: ["email", "password", "acceptsDocuments"],
  signIn: ["email", "password"],
  forgot: ["email"],
  reset: ["newPassword"],
  verify: ["email"],
  account: [],
  googleSignUp: ["acceptsDocuments"],
  waysIn: ["newPassword"],
};

const noFieldErrors: PageFieldErrors = { errors: {}, hasOtherField: false };

/**
 * A display state that holds an error: every kind but `none`.
 */
type ErrorState = Exclude<RequestDisplayState, { readonly kind: "none" }>;

/**
 * Builds the problem of a shared request text: the text, and the trace id line when the state holds a trace id.
 * It is the one place of the feature that builds a trace id line.
 *
 * @param key - The key of the request text.
 * @param state - The display state of the request's error.
 * @returns The keys of the problem.
 */
const requestProblem = (key: RequestKey, { traceId }: ErrorState): FormProblem => {
  const text = { namespace: "common", key } as const;
  return traceId === undefined ? { text } : { text, traceIdLine: { traceId } };
};

/**
 * Builds the failed text for a request the page has no text of its own for: a problem code with no text on the
 * page, a refused request with no field error, and a field error for a field the page does not have. The trace id
 * line is under it when the server sent a trace id.
 *
 * @param state - The display state of the request's error.
 * @returns The keys of the problem.
 */
const failedProblem = (state: ErrorState): FormProblem => requestProblem("request.failed", state);

const lengthValues = ({ code, limit }: FieldError): FieldErrorText["values"] => {
  if (code === "TooShort") {
    return { min: limit ?? passwordMinLength };
  }
  return code === "TooLong" ? { max: limit ?? passwordMaxLength } : {};
};

/**
 * Picks the text of a field error, for a check of the browser and for a field error of the server alike. A length
 * text carries the limit of the error when it has one, which is the server's own number, and the app's constant
 * otherwise. A code with no text of its own on the field, and a code the app does not know, show the general field
 * text.
 *
 * @param field - The field the error belongs to.
 * @param error - The broken rule, as codes.
 * @returns The key of the text in the `account` files, and its values.
 */
export const fieldErrorText = (field: AccountField, error: FieldError): FieldErrorText => {
  const keys: Readonly<Partial<Record<string, FieldErrorKey>>> = fieldErrorKeys[field];
  return { key: keys[error.code] ?? generalFieldKey, values: lengthValues(error) };
};

/**
 * Picks the text of a problem code on a page. The link code has one text on the reset page and another on the
 * verification page; every other code has the same text on every page.
 *
 * @param code - The problem code of the server's answer.
 * @param page - The page that shows the problem.
 * @returns The key of the text in the `account` files, or nothing for a code the page has no text for.
 */
export const problemTextKey = (code: ProblemCode, page: AccountPage): ProblemKey | undefined =>
  code === "LinkInvalid" ? linkProblemKeys[page] : problemKeys[code];

/**
 * Reads the field errors of a refused request for one page. Only a request the server refused for its values holds
 * field errors; every other state gives none.
 *
 * @param state - The display state of the request's error.
 * @param page - The page that sent the request.
 * @returns The first error of each field of the page, and whether the server named a field the page does not have.
 */
export const fieldErrorsOfPage = (state: RequestDisplayState, page: AccountPage): PageFieldErrors => {
  if (state.kind !== "problem" || state.code !== "ValidationFailed") {
    return noFieldErrors;
  }
  const named = state.fieldErrors.map(({ field, ...error }) => ({
    own: pageFields[page].find((name) => name === field),
    error,
  }));
  const errors: Partial<Record<AccountField, FieldError>> = {};
  for (const { own, error } of named) {
    if (own !== undefined) {
      errors[own] ??= error;
    }
  }
  return { errors, hasOtherField: named.some(({ own }) => own === undefined) };
};

const refusedProblem = (state: ErrorState, page: AccountPage): FormProblem | undefined => {
  const { errors, hasOtherField } = fieldErrorsOfPage(state, page);
  return hasOtherField || Object.keys(errors).length === 0 ? failedProblem(state) : undefined;
};

/**
 * Turns the display state of a request's error into what the form message shows, as keys. A problem code the page
 * has a text for gives that text and never a trace id line. A refused request gives nothing when every field error
 * belongs to a field of the page, because the fields show them, and the failed text otherwise: with no field error
 * at all, and with a field error for a field the page does not have. A problem code with no text on the page gives
 * the failed text too. Each of the four request kinds gives its shared text; a problem code the app does not know
 * arrives as the failed kind and is shown so. Wherever the result is one of the four request texts, the failed text
 * of a problem among them, it has the trace id line when the state holds a trace id, and no line otherwise. The
 * result never holds the title or the detail of a problem: the display state holds neither.
 *
 * @param state - The display state of the request's error.
 * @param page - The page that shows the message.
 * @returns The keys of the problem, or nothing when the form message shows no problem.
 */
export const toFormProblem = (state: RequestDisplayState, page: AccountPage): FormProblem | undefined => {
  if (state.kind === "none") {
    return undefined;
  }
  if (state.kind !== "problem") {
    return requestProblem(requestKeys[state.kind], state);
  }
  if (state.code === "ValidationFailed") {
    return refusedProblem(state, page);
  }
  const key = problemTextKey(state.code, page);
  return key === undefined ? failedProblem(state) : { text: { namespace: "account", key } };
};
