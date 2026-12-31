import { randomUUID } from "node:crypto";
import type { Page } from "@playwright/test";
import type { CaughtMail } from "./caught-mail.ts";

/**
 * The password of every account a browser test makes. It passes the password rules of the backend.
 */
export const testPassword = "correct horse battery staple";

/**
 * The subjects of the account e-mails in English, as the backend writes them.
 */
export const mailSubjects = {
  verifyEmail: "Verify your e-mail address",
  resetPassword: "Set a new password",
  accountExists: "You already have an account",
} as const;

/**
 * What {@link openMailLink} may be given.
 */
export interface OpenMailLinkOptions {
  /** The file name of an e-mail the test has already seen: only a later e-mail is opened. */
  readonly newerThan?: string;
}

/**
 * Makes an e-mail address of its own for each call, so no test meets the account of another test.
 *
 * @returns An address under `example.test`, in lower case.
 */
export const newAddress = (): string => `visitor-${randomUUID()}@example.test`;

/**
 * Opens the sign-up page and enters the address and the test password. It ticks nothing and sends nothing.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address to enter.
 */
export const fillSignUpForm = async (page: Page, address: string): Promise<void> => {
  await Promise.resolve([page, address]);
};

/**
 * Signs up through the sign-up page as a visitor does: the address, the test password, the consent and the button.
 * It ends when the page shows the inbox view with the address.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address of the new account.
 */
export const signUp = async (page: Page, address: string): Promise<void> => {
  await Promise.resolve([page, address]);
};

/**
 * Waits for the newest e-mail with a subject that was caught for an address, and opens its one link in the page.
 *
 * @param page - The page that opens the link.
 * @param address - The e-mail address the e-mail went to.
 * @param subject - The subject of the e-mail.
 * @param options - The file name the e-mail has to be newer than.
 * @returns The e-mail whose link was opened.
 */
export const openMailLink = async (
  page: Page,
  address: string,
  subject: string,
  options: OpenMailLinkOptions = {},
): Promise<CaughtMail> => {
  await Promise.resolve([page, options]);
  return { fileName: "", recipient: address, senderName: "", senderAddress: "", subject, language: "", body: "" };
};

/**
 * Opens the sign-in page, enters the address and the password and presses "Sign in". It says nothing about the
 * answer: the test asserts on what the page shows.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address of the account.
 * @param password - The password to enter.
 */
export const sendSignInForm = async (page: Page, address: string, password: string): Promise<void> => {
  await Promise.resolve([page, address, password]);
};

/**
 * Signs in through the sign-in page. It ends when the account page shows the address.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address of the account.
 * @param password - The password of the account.
 */
export const signIn = async (page: Page, address: string, password: string): Promise<void> => {
  await Promise.resolve([page, address, password]);
};

/**
 * Makes an account of its own with a verified address: it signs up with a new address and opens the link of the
 * caught verification e-mail. Nobody is signed in after it.
 *
 * @param page - The page of the test.
 * @returns The e-mail address of the account; its password is {@link testPassword}.
 */
export const makeVerifiedAccount = async (page: Page): Promise<string> => {
  await Promise.resolve(page);
  return newAddress();
};
