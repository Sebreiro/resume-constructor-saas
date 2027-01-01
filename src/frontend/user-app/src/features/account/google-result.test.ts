import { expect, test } from "vitest";
import { googleResultCodes, googleResultLook, readGoogleResult } from "./google-result";

/**
 * The six names the contract project of the backend pins in `GoogleResultCodes`, in its order.
 */
const contractCodes = [
  "cancelled",
  "failed",
  "email-not-verified",
  "account-exists",
  "google-in-use",
  "connected",
] as const;

const signInCodes = ["cancelled", "failed", "email-not-verified", "account-exists"] as const;

const accountCodes = ["cancelled", "failed", "google-in-use", "connected"] as const;

test("the codes of the app are exactly the six names the contract project pins", () => {
  expect(googleResultCodes).toEqual(contractCodes);
});

test.for(signInCodes)("the sign-in page reads its code %s", (code) => {
  expect(readGoogleResult(code, "signIn")).toBe(code);
});

test.for(["google-in-use", "connected"])("the sign-in page does not read %s, a code of the account page", (code) => {
  expect(readGoogleResult(code, "signIn")).toBeUndefined();
});

test.for(accountCodes)("the account page reads its code %s", (code) => {
  expect(readGoogleResult(code, "account")).toBe(code);
});

test.for(["email-not-verified", "account-exists"])(
  "the account page does not read %s, a code of the sign-in page",
  (code) => {
    expect(readGoogleResult(code, "account")).toBeUndefined();
  },
);

test.for([
  { name: "an unknown text", value: "nonsense" },
  { name: "an empty text", value: "" },
  { name: "a code with a capital letter", value: "Cancelled" },
  { name: "a code in capital letters", value: "FAILED" },
  { name: "a code with a blank before it", value: " failed" },
  { name: "a code inside markup", value: "<b>failed</b>" },
  { name: "the name of a member of every object", value: "constructor" },
  { name: "a number", value: 7 },
  { name: "a list that holds a code", value: ["failed"] },
  { name: "null", value: null },
  { name: "no value", value: undefined },
])("$name is a code of neither page", ({ value }) => {
  expect(readGoogleResult(value, "signIn")).toBeUndefined();
  expect(readGoogleResult(value, "account")).toBeUndefined();
});

test("a cancel is a notice, a connect is a success, and the other four codes are problems", () => {
  expect(contractCodes.map((code) => [code, googleResultLook(code, "signIn").kind])).toEqual([
    ["cancelled", "notice"],
    ["failed", "problem"],
    ["email-not-verified", "problem"],
    ["account-exists", "problem"],
    ["google-in-use", "problem"],
    ["connected", "success"],
  ]);
});

test("every code has a text key of its own", () => {
  expect(contractCodes.map((code) => googleResultLook(code, "signIn").key)).toEqual([
    "googleResult.cancelled",
    "googleResult.failed",
    "googleResult.emailNotVerified",
    "googleResult.accountExists",
    "googleResult.googleInUse",
    "googleResult.connected",
  ]);
});

test("on the account page a failed trip is a problem with a text of its own; every other code reads the same", () => {
  expect(googleResultLook("failed", "account")).toEqual({ key: "googleResult.connectFailed", kind: "problem" });
  for (const code of ["cancelled", "google-in-use", "connected"] as const) {
    expect(googleResultLook(code, "account")).toEqual(googleResultLook(code, "signIn"));
  }
});
