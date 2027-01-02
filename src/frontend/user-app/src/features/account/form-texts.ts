import type { FieldErrorCode, ProblemCode, RequestDisplayState } from "@/api";
import { fieldErrorsOfPage as readFieldErrors, toFormProblem as toPageProblem } from "@/shared/forms";
import type { FieldError, FormProblem as PageProblem, PageFieldErrors as FieldErrorsOfFields } from "@/shared/forms";
import { passwordMaxLength, passwordMinLength } from "./field-checks";

export type { RequestKey } from "@/shared/forms";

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
 * The text of a field error, as a form passes it to the translation function of the `account` texts.
 */
export interface FieldErrorText {
  /** The key of the text. */
  readonly key: FieldErrorKey;

  /** The values the text takes: `min` or `max` for a length, and none otherwise. */
  readonly values: Readonly<Record<string, number>>;
}

/**
 * A text of the account pages for a problem, as its key and the translation files that hold it.
 */
interface AccountText {
  /** The translation files of the account pages. */
  readonly namespace: "account";

  /** The key of the text. */
  readonly key: ProblemKey;
}

/**
 * What an account form shows for a request that went wrong, as keys: the text, from the `account` files or from the
 * shared ones, and the trace id line when it has one. It holds no text.
 */
export type FormProblem = PageProblem<AccountText>;

/**
 * The field errors of a refused request, as one account page reads them.
 */
export type PageFieldErrors = FieldErrorsOfFields<AccountField>;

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
 * `RequestHeaderMissing`. Four codes belong to the ways to sign in. The first three of them have their texts,
 * which a row of the section "Ways to sign in" of the account page shows. The consent page of a Google sign-up
 * shows its ended view for `GoogleSignUpExpired` and no text of the code. The last six codes belong to the library:
 * no account route answers them.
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
  NotFound: undefined,
  ItemChanged: undefined,
  OrderChanged: undefined,
  LastRole: undefined,
  ListFull: undefined,
  LibraryFull: undefined,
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

/**
 * The fields of each page, by the names of the members of its request body.
 */
export const pageFields: Readonly<Record<AccountPage, readonly AccountField[]>> = {
  signUp: ["email", "password", "acceptsDocuments"],
  signIn: ["email", "password"],
  forgot: ["email"],
  reset: ["newPassword"],
  verify: ["email"],
  account: [],
  googleSignUp: ["acceptsDocuments"],
  waysIn: ["newPassword"],
};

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
 * Reads the field errors of a refused request for one account page, as the shared form parts read them.
 *
 * @param state - The display state of the request's error.
 * @param page - The page that sent the request.
 * @returns The first error of each field of the page, and whether the server named a field the page does not have.
 */
export const fieldErrorsOfPage = (state: RequestDisplayState, page: AccountPage): PageFieldErrors =>
  readFieldErrors(state, pageFields[page]);

/**
 * Turns the display state of a request's error into what the form message of an account page shows, as keys, by the
 * rule of the shared form parts: the page's own text of a problem code, or one of the shared request texts with the
 * trace id line when the state holds a trace id, or nothing when the fields of the page show the errors.
 *
 * @param state - The display state of the request's error.
 * @param page - The page that shows the message.
 * @returns The keys of the problem, or nothing when the form message shows no problem.
 */
export const toFormProblem = (state: RequestDisplayState, page: AccountPage): FormProblem | undefined =>
  toPageProblem(state, {
    fields: pageFields[page],
    problemText: (code): AccountText | undefined => {
      const key = problemTextKey(code, page);
      return key === undefined ? undefined : { namespace: "account", key };
    },
  });
