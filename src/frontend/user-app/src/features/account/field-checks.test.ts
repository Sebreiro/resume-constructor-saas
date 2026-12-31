import { expect, test } from "vitest";
import {
  checkConsent,
  checkEmail,
  checkNewPassword,
  checkSignInPassword,
  passwordMaxLength,
  passwordMinLength,
} from "./field-checks";

const required = { code: "Required" } as const;

const invalidEmail = { code: "InvalidEmail" } as const;

/**
 * The part of a test address after its name: 13 characters.
 */
const host = "@example.test";

test("the lengths of a new password are 12 and 128", () => {
  expect([passwordMinLength, passwordMaxLength]).toEqual([12, 128]);
});

test.for([
  ["an empty text", "", required],
  ["spaces only", "  \t ", required],
  ["no @", "ada.example.test", invalidEmail],
  ["two @", `ada@home${host}`, invalidEmail],
  ["no text before the @", host, invalidEmail],
  ["no text after the @", "ada@", invalidEmail],
  ["no dot after the @", "ada@example", invalidEmail],
  ["a dot first after the @", "ada@.example.test", invalidEmail],
  ["a dot last after the @", `ada${host}.`, invalidEmail],
  ["a space inside", `ada lovelace${host}`, invalidEmail],
  ["a line break inside", `ada\nlovelace${host}`, invalidEmail],
  ["255 characters", `${"a".repeat(242)}${host}`, invalidEmail],
] as const)("an e-mail address with %s fails the check", ([, value, expected]) => {
  expect(checkEmail(value)).toEqual(expected);
});

test.for([
  ["a plain address", `ada${host}`],
  ["a plus sign", `ada+resumes${host}`],
  ["a subdomain", "ada@mail.example.test"],
  ["a dot before the @", `ada.lovelace${host}`],
  ["letters outside ASCII", "ana@correo.ejemplo.españa"],
  ["254 characters", `${"a".repeat(241)}${host}`],
  ["blanks around it", `  ada${host} \n`],
  ["254 characters and blanks around them", ` ${"a".repeat(241)}${host} `],
] as const)("an e-mail address with %s passes the check, judged after trimming", ([, value]) => {
  expect(checkEmail(value)).toBeUndefined();
});

test.for([
  ["an empty password", "", required],
  ["one space", " ", { code: "TooShort", limit: 12 }],
  ["11 characters", "a".repeat(11), { code: "TooShort", limit: 12 }],
  ["129 characters", "a".repeat(129), { code: "TooLong", limit: 128 }],
] as const)("a new password that is %s fails the check", ([, value, expected]) => {
  expect(checkNewPassword(value)).toEqual(expected);
});

test.for([
  ["12 characters", "a".repeat(12)],
  ["12 spaces", " ".repeat(12)],
  ["128 characters", "a".repeat(128)],
  ["11 characters and a space after them", `${"a".repeat(11)} `],
] as const)("a new password of %s passes the check", ([, value]) => {
  expect(checkNewPassword(value)).toBeUndefined();
});

test("a sign-in password is only not empty", () => {
  expect(checkSignInPassword("")).toEqual(required);
  expect([" ", "a", "a".repeat(11), "a".repeat(129)].map(checkSignInPassword)).toEqual([
    undefined,
    undefined,
    undefined,
    undefined,
  ]);
});

test("the consent must be ticked", () => {
  expect(checkConsent(false)).toEqual(required);
  expect(checkConsent(true)).toBeUndefined();
});
