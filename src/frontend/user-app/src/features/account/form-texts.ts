import type { ProblemCode, RequestDisplayState } from "@/api";
import type { FieldError } from "./field-checks";

/** A field of an account form. */
export type AccountField = "email" | "password" | "newPassword" | "acceptsDocuments";

/** A page of the account feature. */
export type AccountPage = "signUp" | "signIn" | "forgot" | "reset" | "verify" | "account";

/** The key of a field text. */
export type FieldErrorKey =
  | "fieldError.emailRequired"
  | "fieldError.emailInvalid"
  | "fieldError.passwordRequired"
  | "fieldError.passwordTooShort"
  | "fieldError.passwordTooLong"
  | "fieldError.consentRequired"
  | "fieldError.unknown";

/** The key of a problem text. */
export type ProblemKey =
  | "problem.rateLimited"
  | "problem.documentsChanged"
  | "problem.invalidCredentials"
  | "problem.emailNotVerified"
  | "problem.resetLinkInvalid"
  | "problem.verifyLinkInvalid";

/** The key of a request text. */
export type RequestKey = "request.failed" | "request.offline" | "request.timedOut" | "request.invalidResponse";

/** The text of a field error. */
export interface FieldErrorText {
  /** The key. */
  readonly key: FieldErrorKey;

  /** The values. */
  readonly values: Readonly<Record<string, number>>;
}

/** What a form shows for a request that went wrong. */
export interface FormProblem {
  /** The text. */
  readonly text:
    | { readonly namespace: "account"; readonly key: ProblemKey }
    | { readonly namespace: "common"; readonly key: RequestKey };

  /** The values of the trace id line. */
  readonly traceIdLine?: { readonly traceId: string };
}

/** The field errors of a page. */
export interface PageFieldErrors {
  /** The errors, by field. */
  readonly errors: Readonly<Partial<Record<AccountField, FieldError>>>;

  /** Whether the server named another field. */
  readonly hasOtherField: boolean;
}

/**
 * Not written yet.
 *
 * @param field - The field.
 * @param error - The error.
 * @returns The general text.
 */
export const fieldErrorText = (field: AccountField, error: FieldError): FieldErrorText => ({
  key: "fieldError.unknown",
  values: { field: field.length, code: error.code.length },
});

/**
 * Not written yet.
 *
 * @param code - The code.
 * @param page - The page.
 * @returns Nothing.
 */
export const problemTextKey = (code: ProblemCode, page: AccountPage): ProblemKey | undefined =>
  code.length === page.length ? undefined : undefined;

/**
 * Not written yet.
 *
 * @param state - The display state.
 * @param page - The page.
 * @returns Nothing.
 */
export const fieldErrorsOfPage = (state: RequestDisplayState, page: AccountPage): PageFieldErrors => ({
  errors: {},
  hasOtherField: state.kind.length === page.length,
});

/**
 * Not written yet.
 *
 * @param state - The display state.
 * @param page - The page.
 * @returns Nothing.
 */
export const toFormProblem = (state: RequestDisplayState, page: AccountPage): FormProblem | undefined =>
  state.kind.length === page.length ? undefined : undefined;
