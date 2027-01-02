import { expect, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import {
  ApiHttpError,
  ApiNetworkError,
  ApiTimeoutError,
  ApiValidationError,
  FieldErrorCode,
  ProblemCode,
  toRequestDisplayState,
} from "@/api";
import type { RequestDisplayState } from "@/api";
import { I18nProvider, languages, setLanguage, useTranslation } from "@/shared/i18n";
import { checkConsent, checkEmail, checkNewPassword, checkSignInPassword } from "./field-checks";
import type { FieldError } from "./field-checks";
import { fieldErrorText, fieldErrorsOfPage, problemTextKey, toFormProblem } from "./form-texts";
import type { AccountField, AccountPage } from "./form-texts";

const fields = ["email", "password", "newPassword", "acceptsDocuments"] as const satisfies readonly AccountField[];

const pages = [
  "signUp",
  "signIn",
  "forgot",
  "reset",
  "verify",
  "account",
  "googleSignUp",
  "waysIn",
] as const satisfies readonly AccountPage[];

const generalFieldKey = "fieldError.unknown";

const passwordKeys = {
  Required: "fieldError.passwordRequired",
  TooShort: "fieldError.passwordTooShort",
  TooLong: "fieldError.passwordTooLong",
};

/**
 * The key of each field code that has a text of its own on a field. Every other code shows the general field text.
 */
const ownFieldKeys: Readonly<Record<AccountField, Readonly<Partial<Record<string, string>>>>> = {
  email: { Required: "fieldError.emailRequired", InvalidEmail: "fieldError.emailInvalid" },
  password: passwordKeys,
  newPassword: passwordKeys,
  acceptsDocuments: { Required: "fieldError.consentRequired" },
};

/**
 * A field code the app's copy of the contract does not hold, as a later server could send it.
 */
const laterFieldCode = "Reserved" as FieldErrorCode;

const fieldCodes = [...FieldErrorCode.options, laterFieldCode];

const fieldCases = fields.flatMap((field) => fieldCodes.map((code) => ({ field, code })));

/**
 * The key of each problem code that a form shows as a text of its own, on every page.
 */
const ownProblemKeys: Readonly<Partial<Record<ProblemCode, string>>> = {
  RateLimited: "problem.rateLimited",
  DocumentsChanged: "problem.documentsChanged",
  InvalidCredentials: "problem.invalidCredentials",
  EmailNotVerified: "problem.emailNotVerified",
  LastSignInMethod: "problem.lastSignInMethod",
  PasswordAlreadySet: "problem.passwordAlreadySet",
  GoogleAlreadyConnected: "problem.googleAlreadyConnected",
};

const linkKeys: Readonly<Partial<Record<AccountPage, string>>> = {
  reset: "problem.resetLinkInvalid",
  verify: "problem.verifyLinkInvalid",
};

const problemCases = pages.flatMap((page) => ProblemCode.options.map((code) => ({ page, code })));

/**
 * The problem codes of the ways to sign in that have no text of their own: the consent page of a Google sign-up
 * shows its ended view for the one there is. The other three have their texts, which the rows of the section "Ways
 * to sign in" show.
 */
const signInMethodCodes = ["GoogleSignUpExpired"] as const satisfies readonly ProblemCode[];

const signInMethodCases = pages.flatMap((page) => signInMethodCodes.map((code) => ({ page, code })));

/**
 * The problem codes of the library. No account route answers them, so no account page has a text for one.
 */
const libraryCodes = [
  "NotFound",
  "ItemChanged",
  "OrderChanged",
  "LastRole",
  "ListFull",
  "LibraryFull",
] as const satisfies readonly ProblemCode[];

const libraryCases = pages.flatMap((page) => libraryCodes.map((code) => ({ page, code })));

const traceId = "00-form-texts-trace-03";

/**
 * What a server may write into a problem and a screen must never show.
 */
const serverTexts = { title: "The account service failed.", detail: "AccountStore threw at line 87." };

/**
 * Makes the display state of a refused request: a problem with the server's own texts.
 *
 * @param code - The problem code; none for a problem without a code.
 * @param errors - The field errors of the problem, when it has some.
 * @param sentTraceId - The trace id the server sent; `null` for an answer without one.
 * @returns The display state the shared mapper of the api module gives for the answer.
 */
const problemOf = (
  code: ProblemCode | undefined,
  errors?: readonly ({ field: string } & FieldError)[],
  sentTraceId: string | null = traceId,
) =>
  toRequestDisplayState(
    new ApiHttpError(400, {
      ...serverTexts,
      status: 400,
      traceId: sentTraceId,
      ...(code === undefined ? {} : { code }),
      ...(errors === undefined ? {} : { errors: [...errors] }),
    }),
  );

const failedText = { namespace: "common", key: "request.failed" } as const;

/**
 * The failed text with the trace id line: what a form shows for a refused request it has no text of its own for,
 * when the server sent a trace id.
 */
const failedWithLine = { text: failedText, traceIdLine: { traceId } };

/**
 * A field error for a field no page of the feature has.
 */
const otherFieldError = { field: "language", code: "Invalid" } as const;

/**
 * Reads the texts of both namespaces through the hook the screens read them with.
 *
 * @returns The holder of the two translation functions.
 */
const readTexts = async () => {
  const { result } = await renderHook(() => ({ account: useTranslation("account").t, common: useTranslation().t }), {
    wrapper: I18nProvider,
  });
  return result;
};

test.for(fieldCases)("the field $field shows a text for the code $code", ({ field, code }) => {
  expect(fieldErrorText(field, { code }).key).toBe(ownFieldKeys[field][code] ?? generalFieldKey);
});

test("a failed check of the browser and the same field code of the server give the same text", () => {
  const checked: readonly (readonly [AccountPage, AccountField, FieldError | undefined])[] = [
    ["forgot", "email", checkEmail("")],
    ["signIn", "email", checkEmail("ada")],
    ["signIn", "password", checkSignInPassword("")],
    ["signUp", "password", checkNewPassword("short")],
    ["reset", "newPassword", checkNewPassword("a".repeat(200))],
    ["signUp", "acceptsDocuments", checkConsent(false)],
    ["googleSignUp", "acceptsDocuments", checkConsent(false)],
    ["waysIn", "newPassword", checkNewPassword("eleven char")],
  ];

  for (const [page, field, checkError = { code: laterFieldCode }] of checked) {
    const state = problemOf("ValidationFailed", [{ field, ...checkError }]);
    const serverError = fieldErrorsOfPage(state, page).errors[field];

    expect(checkError.code).not.toBe(laterFieldCode);
    expect(serverError).toEqual(checkError);
    expect(fieldErrorText(field, serverError ?? { code: laterFieldCode })).toEqual(fieldErrorText(field, checkError));
  }
});

test("a length text carries the server's limit when it has one and the app's constant otherwise", async () => {
  const texts = await readTexts();
  const textOf = (error: FieldError): string => {
    const { key, values } = fieldErrorText("newPassword", error);
    return texts.current.account(key, values);
  };

  expect(textOf({ code: "TooShort", limit: 14 })).toBe("The password needs 14 characters or more.");
  expect(textOf({ code: "TooShort" })).toBe("The password needs 12 characters or more.");
  expect(textOf({ code: "TooLong", limit: 64 })).toBe("The password can have 64 characters at most.");
  expect(textOf({ code: "TooLong" })).toBe("The password can have 128 characters at most.");
});

test("every field text is a text of the translation files, in both languages", async () => {
  const texts = await readTexts();

  for (const language of languages) {
    await setLanguage(language);
    for (const { field, code } of fieldCases) {
      const { key, values } = fieldErrorText(field, { code });
      const text = texts.current.account(key, values);

      expect(text).not.toBe(key);
      expect(text).not.toContain("{{");
    }
  }
});

test.for(problemCases)("on the page $page the problem code $code has its text or none", ({ page, code }) => {
  const expected = code === "LinkInvalid" ? linkKeys[page] : ownProblemKeys[code];

  expect(problemTextKey(code, page)).toBe(expected);
});

test.for(problemCases)(
  "on the page $page the code $code shows its text and no trace id line, or the failed text with the line",
  ({ page, code }) => {
    const key = problemTextKey(code, page);
    const expected = key === undefined ? failedWithLine : { text: { namespace: "account", key } };

    expect(toFormProblem(problemOf(code), page)).toStrictEqual(expected);
  },
);

test.for(signInMethodCases)(
  "on the page $page a refused request with the code $code shows the failed text with the trace id line",
  ({ page, code }) => {
    expect(problemTextKey(code, page)).toBeUndefined();
    expect(toFormProblem(problemOf(code), page)).toStrictEqual(failedWithLine);
  },
);

test.for(libraryCases)("the page $page gives no text of its own for a code of the library: $code", ({ page, code }) => {
  const state = problemOf(code);

  expect(state).toMatchObject({ kind: "problem", code });
  expect(problemTextKey(code, page)).toBeUndefined();
  expect(toFormProblem(state, page)).toStrictEqual(failedWithLine);
});

test.for([
  ["RateLimited", "signIn", "problem.rateLimited"],
  ["InvalidCredentials", "signIn", "problem.invalidCredentials"],
  ["RateLimited", "waysIn", "problem.rateLimited"],
  ["LastSignInMethod", "waysIn", "problem.lastSignInMethod"],
  ["PasswordAlreadySet", "waysIn", "problem.passwordAlreadySet"],
  ["GoogleAlreadyConnected", "waysIn", "problem.googleAlreadyConnected"],
] as const)("the code %s has a text on the page %s: that text shows, with no trace id line", ([code, page, key]) => {
  const state = problemOf(code);

  expect(state).toMatchObject({ kind: "problem", traceId });
  expect(toFormProblem(state, page)).toStrictEqual({ text: { namespace: "account", key } });
});

test.for([
  ["a code with no text on the page", problemOf("NotSignedIn", undefined, null)],
  ["a refused request with no field error", problemOf("ValidationFailed", undefined, null)],
  ["a field error of another page", problemOf("ValidationFailed", [otherFieldError], null)],
] as const)("%s shows the failed text without the trace id line when the server sent no trace id", ([, state]) => {
  expect(state.kind).toBe("problem");
  expect(toFormProblem(state, "signIn")).toStrictEqual({ text: failedText });
});

test("a problem code the app does not know gives the failed text with the trace id", () => {
  expect(toFormProblem(problemOf(undefined), "signIn")).toEqual({
    text: { namespace: "common", key: "request.failed" },
    traceIdLine: { traceId },
  });
});

test.for([
  ["failed", new ApiHttpError(500, undefined), "request.failed"],
  ["offline", new ApiNetworkError(), "request.offline"],
  ["timed-out", new ApiTimeoutError(), "request.timedOut"],
  ["invalid-response", new ApiValidationError([]), "request.invalidResponse"],
] as const)("the request kind %s gives its text and no trace id without one", ([kind, error, key]) => {
  const state = toRequestDisplayState(error);

  expect(state.kind).toBe(kind);
  expect(toFormProblem(state, "forgot")).toEqual({ text: { namespace: "common", key } });
});

test.for(["failed", "offline", "timed-out", "invalid-response"] as const)(
  "the request kind %s gives the trace id when the state has one",
  (kind) => {
    expect(toFormProblem({ kind, traceId }, "signUp")?.traceIdLine).toEqual({ traceId });
  },
);

test("no error gives no problem", () => {
  expect(toFormProblem({ kind: "none" }, "signUp")).toBeUndefined();
});

test("toFormProblem never gives the title or the detail of a problem", () => {
  const states: readonly RequestDisplayState[] = [
    problemOf("RateLimited"),
    problemOf(undefined),
    problemOf("ValidationFailed", [otherFieldError]),
    problemOf("NotSignedIn"),
  ];

  for (const state of states) {
    const shown = JSON.stringify(toFormProblem(state, "signUp"));

    expect(shown).not.toContain(serverTexts.title);
    expect(shown).not.toContain(serverTexts.detail);
  }
});

test("the field errors of the server are given by field, the first of a field first", () => {
  const state = problemOf("ValidationFailed", [
    { field: "password", code: "TooShort" },
    { field: "email", code: "InvalidEmail" },
    { field: "password", code: "Invalid" },
  ]);

  expect(fieldErrorsOfPage(state, "signUp")).toEqual({
    errors: { password: { code: "TooShort" }, email: { code: "InvalidEmail" } },
    hasOtherField: false,
  });
  expect(toFormProblem(state, "signUp")).toBeUndefined();
});

test("a field error for a field the page does not have becomes the failed text with the trace id line", () => {
  const state = problemOf("ValidationFailed", [
    { field: "email", code: "Required" },
    { field: "password", code: "Required" },
  ]);
  const withNoFieldOfThePage = problemOf("ValidationFailed", [otherFieldError]);

  expect(fieldErrorsOfPage(state, "forgot")).toEqual({ errors: { email: { code: "Required" } }, hasOtherField: true });
  expect(toFormProblem(state, "forgot")).toStrictEqual(failedWithLine);
  expect(fieldErrorsOfPage(withNoFieldOfThePage, "forgot")).toEqual({ errors: {}, hasOtherField: true });
  expect(toFormProblem(withNoFieldOfThePage, "forgot")).toStrictEqual(failedWithLine);
});

test("a refused request with no field error becomes the failed text with the trace id line", () => {
  const state = problemOf("ValidationFailed");

  expect(fieldErrorsOfPage(state, "signIn")).toEqual({ errors: {}, hasOtherField: false });
  expect(toFormProblem(state, "signIn")).toStrictEqual(failedWithLine);
});

test("the consent page of a Google sign-up has one field, the acceptance, and the texts of the sign-up form", () => {
  const ownError = { field: "acceptsDocuments", code: "Required" } as const;
  const state = problemOf("ValidationFailed", [ownError, { field: "email", code: "Required" }]);

  expect(fieldErrorsOfPage(state, "googleSignUp")).toEqual({
    errors: { acceptsDocuments: { code: "Required" } },
    hasOtherField: true,
  });
  expect(toFormProblem(state, "googleSignUp")).toStrictEqual(failedWithLine);
  expect(toFormProblem(problemOf("ValidationFailed", [ownError]), "googleSignUp")).toBeUndefined();
  expect(toFormProblem(problemOf("DocumentsChanged"), "googleSignUp")).toStrictEqual({
    text: { namespace: "account", key: "problem.documentsChanged" },
  });
  expect(problemTextKey("LinkInvalid", "googleSignUp")).toBeUndefined();
});

test("the section of the ways in has one field, the new password", () => {
  const ownError = { field: "newPassword", code: "TooShort", limit: 16 } as const;
  const alone = problemOf("ValidationFailed", [ownError]);
  const withAnother = problemOf("ValidationFailed", [{ field: "password", code: "Required" }, ownError]);

  expect(fieldErrorsOfPage(alone, "waysIn")).toEqual({
    errors: { newPassword: { code: "TooShort", limit: 16 } },
    hasOtherField: false,
  });
  expect(fieldErrorsOfPage(withAnother, "waysIn").hasOtherField).toBe(true);
  expect(toFormProblem(alone, "waysIn")).toBeUndefined();
  expect(toFormProblem(withAnother, "waysIn")).toStrictEqual(failedWithLine);
});

test("only a refused request holds field errors", () => {
  expect(fieldErrorsOfPage(problemOf("RateLimited"), "signIn")).toEqual({ errors: {}, hasOtherField: false });
  expect(fieldErrorsOfPage({ kind: "offline" }, "signIn")).toEqual({ errors: {}, hasOtherField: false });
});
