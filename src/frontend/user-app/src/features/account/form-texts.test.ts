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

const pages = ["signUp", "signIn", "forgot", "reset", "verify", "account"] as const satisfies readonly AccountPage[];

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
};

const linkKeys: Readonly<Partial<Record<AccountPage, string>>> = {
  reset: "problem.resetLinkInvalid",
  verify: "problem.verifyLinkInvalid",
};

const problemCases = pages.flatMap((page) => ProblemCode.options.map((code) => ({ page, code })));

/**
 * The problem codes of the ways to sign in. No form of the app calls a route that answers one of them yet, so none
 * has a text of its own.
 */
const signInMethodCodes = [
  "LastSignInMethod",
  "PasswordAlreadySet",
  "GoogleAlreadyConnected",
  "GoogleSignUpExpired",
] as const satisfies readonly ProblemCode[];

const signInMethodCases = pages.flatMap((page) => signInMethodCodes.map((code) => ({ page, code })));

const traceId = "00-form-texts-trace-03";

/**
 * What a server may write into a problem and a screen must never show.
 */
const serverTexts = { title: "The account service failed.", detail: "AccountStore threw at line 87." };

const problemOf = (code: ProblemCode | undefined, errors?: readonly ({ field: string } & FieldError)[]) =>
  toRequestDisplayState(
    new ApiHttpError(400, {
      ...serverTexts,
      status: 400,
      traceId,
      ...(code === undefined ? {} : { code }),
      ...(errors === undefined ? {} : { errors: [...errors] }),
    }),
  );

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
  "on the page $page toFormProblem shows the code $code as its text, or as the failed text, with no trace id",
  ({ page, code }) => {
    const key = problemTextKey(code, page);
    const expected = key === undefined ? { namespace: "common", key: "request.failed" } : { namespace: "account", key };

    expect(toFormProblem(problemOf(code), page)).toEqual({ text: expected });
  },
);

test.for(signInMethodCases)(
  "on the page $page a refused request with the code $code shows the failed text",
  ({ page, code }) => {
    expect(problemTextKey(code, page)).toBeUndefined();
    expect(toFormProblem(problemOf(code), page)).toEqual({ text: { namespace: "common", key: "request.failed" } });
  },
);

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
    problemOf("ValidationFailed", [{ field: "language", code: "Invalid" }]),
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

test("a field error for a field the page does not have becomes the failed text", () => {
  const state = problemOf("ValidationFailed", [
    { field: "email", code: "Required" },
    { field: "password", code: "Required" },
  ]);

  expect(fieldErrorsOfPage(state, "forgot")).toEqual({ errors: { email: { code: "Required" } }, hasOtherField: true });
  expect(toFormProblem(state, "forgot")).toEqual({ text: { namespace: "common", key: "request.failed" } });
});

test("a refused request with no field error becomes the failed text", () => {
  const state = problemOf("ValidationFailed");

  expect(fieldErrorsOfPage(state, "signIn")).toEqual({ errors: {}, hasOtherField: false });
  expect(toFormProblem(state, "signIn")).toEqual({ text: { namespace: "common", key: "request.failed" } });
});

test("only a refused request holds field errors", () => {
  expect(fieldErrorsOfPage(problemOf("RateLimited"), "signIn")).toEqual({ errors: {}, hasOtherField: false });
  expect(fieldErrorsOfPage({ kind: "offline" }, "signIn")).toEqual({ errors: {}, hasOtherField: false });
});
