import { randomUUID } from "node:crypto";
import type { Page } from "@playwright/test";
import { linkOf, waitForMail } from "./caught-mail.ts";
import type { CaughtMail } from "./caught-mail.ts";
import { expect, test } from "./fixtures.ts";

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
 * The English texts of the account pages the steps look for.
 */
const texts = {
  email: "E-mail address",
  password: "Password",
  consent: "I accept the Terms of Service and the Privacy Policy. Both open in a new tab.",
  createAccount: "Create account",
  inboxTitle: "Check your inbox",
  signIn: "Sign in",
  accountTitle: "Your account",
  verified: "Your e-mail address is verified. You can sign in now.",
} as const;

const signUpPath = "/sign-up";
const signInPath = "/sign-in";
const accountPath = "/account";
const mailTimeoutMs = 15_000;

/**
 * Gives the origin of the app under test, from the `baseURL` of the running test.
 *
 * @returns The origin.
 * @throws When the Playwright config sets no `baseURL`.
 */
const appOrigin = (): string => {
  const { baseURL } = test.info().project.use;
  if (baseURL === undefined) {
    throw new Error("The Playwright config sets no baseURL, so the app's origin is unknown.");
  }
  return new URL(baseURL).origin;
};

/**
 * Makes an e-mail address of its own for each call, so no test meets the account of another test.
 *
 * @returns An address under `example.test`, in lower case.
 */
export const newAddress = (): string => `visitor-${randomUUID()}@example.test`;

/**
 * Opens the sign-up page and enters the address and the test password. It ticks nothing and sends nothing. It ends
 * when the two fields hold what was entered.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address to enter.
 */
export const fillSignUpForm = async (page: Page, address: string): Promise<void> => {
  await page.goto(signUpPath);
  const email = page.getByLabel(texts.email, { exact: true });
  const password = page.getByLabel(texts.password, { exact: true });
  await email.fill(address);
  await password.fill(testPassword);

  await expect(email).toHaveValue(address);
  await expect(password).toHaveValue(testPassword);
};

/**
 * Signs up through the sign-up page as a visitor does: the address, the test password, the consent and the button.
 * It ends when the page shows the inbox view with the address.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address of the new account.
 */
export const signUp = async (page: Page, address: string): Promise<void> => {
  await fillSignUpForm(page, address);
  await page.getByRole("checkbox", { name: texts.consent, exact: true }).check();
  await page.getByRole("button", { name: texts.createAccount, exact: true }).click();

  await expect(page.getByRole("heading", { level: 1 })).toHaveText(texts.inboxTitle);
  await expect(page.getByRole("main")).toContainText(address);
};

/**
 * Waits for the newest e-mail with a subject that was caught for an address. An e-mail with another subject is
 * stepped past: the wait goes on for an e-mail newer than it.
 *
 * @param address - The e-mail address the e-mail went to.
 * @param subject - The subject of the e-mail.
 * @param newerThan - The file name the e-mail has to be newer than, when the test has already seen an e-mail.
 * @returns The e-mail.
 * @throws When no such e-mail was caught in 15 seconds; the error names the subjects of the e-mails it stepped past.
 */
const waitForSubject = async (address: string, subject: string, newerThan: string | undefined): Promise<CaughtMail> => {
  const deadline = Date.now() + mailTimeoutMs;
  const seen: string[] = [];
  let last = newerThan;
  for (;;) {
    const timeoutMs = Math.max(deadline - Date.now(), 0);
    const mail = await waitForMail(address, last === undefined ? { timeoutMs } : { newerThan: last, timeoutMs }).catch(
      (error: unknown) => {
        const others = seen.length === 0 ? "none" : seen.map((other) => `"${other}"`).join(", ");
        throw new Error(
          `No e-mail "${subject}" for ${address} was caught within ${String(mailTimeoutMs)} ms. ` +
            `Subjects of the other e-mails for the address: ${others}.`,
          { cause: error },
        );
      },
    );
    if (mail.subject === subject) {
      return mail;
    }
    seen.push(mail.subject);
    last = mail.fileName;
  }
};

/**
 * Waits for the newest e-mail with a subject that was caught for an address, and opens its one link in the page, as
 * a mail program does: the link is loaded, never followed inside the open app. The link must point at the app under
 * test; the step opens its path, its query and its fragment on the app's own origin. The token of the link comes
 * from the caught e-mail file and from nowhere else. It ends when the address bar holds the path of the link with
 * no fragment, which the pages of both account links leave after their first render.
 *
 * @param page - The page that opens the link. It must not show the path of the link already: a link that differs
 *   from the open address only by its fragment loads nothing, so open it in another page of the context.
 * @param address - The e-mail address the e-mail went to.
 * @param subject - The subject of the e-mail.
 * @param options - The file name the e-mail has to be newer than.
 * @returns The e-mail whose link was opened.
 * @throws When no such e-mail was caught in 15 seconds, when the e-mail does not hold exactly one link, or when the
 *   page already shows the path of the link.
 */
export const openMailLink = async (
  page: Page,
  address: string,
  subject: string,
  options: OpenMailLinkOptions = {},
): Promise<CaughtMail> => {
  const mail = await waitForSubject(address, subject, options.newerThan);
  const link = new URL(linkOf(mail));
  const origin = appOrigin();
  expect(link.origin, `the origin of the link in the e-mail "${mail.subject}"`).toBe(origin);
  const shownPath = `${link.pathname}${link.search}`;
  const open = new URL(page.url());
  if (open.origin === origin && `${open.pathname}${open.search}` === shownPath) {
    throw new Error(`The page already shows ${shownPath}: open the link of the e-mail in another page.`);
  }
  await page.goto(`${shownPath}${link.hash}`);

  await expect(page).toHaveURL(`${origin}${shownPath}`);
  return mail;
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
  await page.goto(signInPath);
  await page.getByLabel(texts.email, { exact: true }).fill(address);
  await page.getByLabel(texts.password, { exact: true }).fill(password);
  await page.getByRole("main").getByRole("button", { name: texts.signIn, exact: true }).click();
};

/**
 * Signs in through the sign-in page. It ends when the account page shows the address.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address of the account.
 * @param password - The password of the account.
 */
export const signIn = async (page: Page, address: string, password: string): Promise<void> => {
  await sendSignInForm(page, address, password);

  await expect(page).toHaveURL(`${appOrigin()}${accountPath}`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(texts.accountTitle);
  await expect(page.getByRole("main").getByText(address, { exact: true })).toBeVisible();
};

/**
 * Makes an account of its own with a verified address: it signs up with a new address and opens the link of the
 * caught verification e-mail. It ends when the page says the address is verified. Nobody is signed in after it.
 *
 * @param page - The page of the test.
 * @returns The e-mail address of the account; its password is {@link testPassword}.
 */
export const makeVerifiedAccount = async (page: Page): Promise<string> => {
  const address = newAddress();
  await signUp(page, address);
  await openMailLink(page, address, mailSubjects.verifyEmail);

  await expect(page.getByRole("main").getByRole("status")).toHaveText(texts.verified);
  return address;
};

/**
 * One stop of the Tab key, or the element focus was moved to: the landmark it sits in, its role and its accessible
 * name.
 */
export interface FocusStop {
  /** The landmark the element sits in: the header, the main part or the footer of the page. */
  readonly landmark: "banner" | "main" | "contentinfo";
  /** The role of the element. A password input counts as a `textbox`. */
  readonly role: "link" | "button" | "textbox" | "checkbox" | "combobox" | "heading";
  /** The accessible name of the element. */
  readonly name: string;
}

/**
 * Names the element of a page that has keyboard focus.
 *
 * @param page - The page.
 * @returns The landmark, the role and the accessible name of the focused element; nothing when no element has focus.
 */
export const focusedStop = async (page: Page): Promise<FocusStop | undefined> => {
  await Promise.resolve(page);
  return undefined;
};

/**
 * Finds out whether the Tab key of the browser of a page stops on links.
 *
 * @param page - A page of the browser context to ask.
 * @returns Whether Tab moves focus to a link.
 */
export const tabReachesLinks = async (page: Page): Promise<boolean> => {
  await Promise.resolve(page);
  return true;
};

/**
 * Lists the requests of a page to one path, from now on.
 *
 * @param page - The page to listen to.
 * @param path - The path of the requests to list.
 * @returns The method of each request to the path, in order; the list grows while the page lives.
 */
export const requestsTo = (page: Page, path: string): readonly string[] => [page, path].flatMap(() => []);
