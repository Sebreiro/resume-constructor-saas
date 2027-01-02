import { randomUUID } from "node:crypto";
import type { Locator, Page } from "@playwright/test";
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
 * The name of the button of the Google block, on the sign-in page and on the sign-up page, in English.
 */
export const continueWithGoogle = "Continue with Google";

/**
 * The page of the local stand-in for Google sign-in, which the backend of a run serves and the server of the app
 * forwards, so it opens on the app's own origin: the start of its path, and its texts, which are in English only.
 */
export const standInPage = {
  pathStart: "/dev/google-stand-in/",
  title: "Google stand-in (development only)",
  email: "E-mail address",
  verified: "The provider says this address is verified",
  subject: "Subject (optional)",
  continue: "Continue",
  cancel: "Cancel",
} as const;

/**
 * The English texts the sign-in page shows after a trip to Google that signed nobody in, one for each result code
 * of the page: a cancel at the provider, a trip that failed, an address the provider does not call verified, and an
 * address that has an account the Google account is not connected to.
 */
export const googleResultTexts = {
  cancelled: "The Google sign-in was cancelled. Nothing was changed.",
  failed: "The sign-in with Google did not work. Try again.",
  emailNotVerified: [
    "Google does not confirm the e-mail address of this Google account, so it cannot be used here.",
    "Verify the address at Google, or use an e-mail address and a password.",
  ].join(" "),
  accountExists: [
    "An account with the e-mail address of this Google account already exists,",
    "and this Google account is not connected to it.",
    "Sign in with your password, or reset it, and then connect Google on the account page.",
  ].join(" "),
} as const;

/**
 * The English texts the Google row of the account page shows after a trip to Google that started on "Connect
 * Google", one for each result code of the page: a connect that went well, a cancel at the provider, a trip that
 * failed, and a Google account that is connected to another account.
 */
export const connectResultTexts = {
  connected: "Google is connected. You can now sign in with Google. Your other devices are signed out.",
  cancelled: googleResultTexts.cancelled,
  failed: "Google could not be connected. Try again.",
  googleInUse: [
    "This Google account is already connected to another Resume Constructor account.",
    "Disconnect it there first, or choose another Google account.",
  ].join(" "),
} as const;

/**
 * The consent page of a Google sign-up: its path and the English texts a test looks for. The label of the consent
 * box and the name of the button are the ones of the sign-up form.
 */
export const googleSignUpPage = {
  path: "/sign-up/google",
  title: "Sign up with Google",
  consent: "I accept the Terms of Service and the Privacy Policy. Both open in a new tab.",
  createAccount: "Create account",
  consentRequired: "Accept the terms and the privacy policy to create an account.",
  ended: [
    "There is no Google sign-up to finish here: it was already finished, or it waited too long.",
    "Start again from the sign-up page.",
  ].join(" "),
  back: "Back to sign up",
} as const;

/**
 * The section "Ways to sign in" of the account page: the English texts a test looks for. `password` and `google`
 * are the names of its two rows.
 */
export const waysInSection = {
  title: "Ways to sign in",
  password: "Password",
  google: "Google",
  passwordSet: "Set",
  passwordNotSet: "Not set",
  googleConnected: "Connected",
  googleNotConnected: "Not connected",
  newPassword: "New password",
  addPassword: "Add a password",
  removePassword: "Remove password",
  passwordOnly: "The password is your only way to sign in. Connect Google first, and then you can remove it.",
  passwordAdded: "Your password is saved. You can now sign in with it. Your other devices are signed out.",
  passwordRemoved: "Your password is removed. From now on, sign in with Google. Your other devices are signed out.",
  connectGoogle: "Connect Google",
  disconnectGoogle: "Disconnect Google",
  googleOnly: "Google is your only way to sign in. Add a password first, and then you can disconnect it.",
  googleDisconnected:
    "Google is disconnected. From now on, sign in with your password. Your other devices are signed out.",
} as const;

/**
 * What a test answers on the page of the stand-in, in {@link passStandIn}.
 */
export interface StandInAnswer {
  /** The e-mail address the provider reports. */
  readonly email: string;

  /** Whether the provider says the address is verified. The page has the box ticked; it is left so when absent. */
  readonly verified?: boolean;

  /** The subject, which is the id of the Google account. The stand-in makes one of its own when absent. */
  readonly subject?: string;

  /** The button to press: "continue" when absent. */
  readonly action?: "continue" | "cancel";
}

/**
 * The English texts of the account pages the steps look for.
 */
const texts = {
  email: "E-mail address",
  password: "Password",
  consent: googleSignUpPage.consent,
  createAccount: googleSignUpPage.createAccount,
  inboxTitle: "Check your inbox",
  signIn: "Sign in",
  signUp: "Sign up",
  signOut: "Sign out",
  sendLink: "Send the link",
  account: "Account",
  accountTitle: "Your account",
  resumesTitle: "Your resumes",
  verified: [
    "Your e-mail address is verified. You can sign in now.",
    "If a second e-mail from us has arrived, open its link first to set your password.",
  ].join(" "),
} as const;

const signUpPath = "/sign-up";
const signInPath = "/sign-in";
const accountPath = "/account";
const resumesPath = "/resumes";
const forgotPasswordPath = "/forgot-password";
const sessionRoute = "/api/account/session";
const mailTimeoutMs = 15_000;

/**
 * Gives the origin of the app under test, from the `baseURL` of the running test.
 *
 * @returns The origin.
 * @throws When the Playwright config sets no `baseURL`.
 */
export const appOrigin = (): string => {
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
 * no fragment, which the pages of both account links leave as soon as they have read the link.
 *
 * @param page - The page that opens the link. It may show the path of the link already, as when a user pastes the
 *   link into a tab that shows the page: such a link loads nothing, and the open page takes the link.
 * @param address - The e-mail address the e-mail went to.
 * @param subject - The subject of the e-mail.
 * @param options - The file name the e-mail has to be newer than.
 * @returns The e-mail whose link was opened.
 * @throws When no such e-mail was caught in 15 seconds, or when the e-mail does not hold exactly one link.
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
  await submitSignInForm(page, address, password);
};

/**
 * Enters the address and the password in the sign-in form of the open page and presses "Sign in". It opens nothing,
 * so the address of the page keeps what it carries, such as the page to go back to. It says nothing about the
 * answer: the test asserts on what the page shows.
 *
 * @param page - A page that shows the sign-in page.
 * @param address - The e-mail address of the account.
 * @param password - The password to enter.
 */
export const submitSignInForm = async (page: Page, address: string, password: string): Promise<void> => {
  await page.getByLabel(texts.email, { exact: true }).fill(address);
  await page.getByLabel(texts.password, { exact: true }).fill(password);
  await page.getByRole("main").getByRole("button", { name: texts.signIn, exact: true }).click();
};

/**
 * Signs out with the button "Sign out" of the page header. It ends when the header shows the links of a visitor,
 * "Sign in" and "Sign up". It says nothing about the page the user is on afterwards: the test asserts on it.
 *
 * @param page - A page of a signed-in user.
 */
export const signOut = async (page: Page): Promise<void> => {
  const header = page.getByRole("banner");
  await header.getByRole("button", { name: texts.signOut, exact: true }).click();

  await expect(header.getByRole("link", { name: texts.signIn, exact: true })).toBeVisible();
  await expect(header.getByRole("link", { name: texts.signUp, exact: true })).toBeVisible();
};

/**
 * Sees that the page is the account page of an account: the address of the page, its title, and the e-mail address
 * of the account in the main part of the page.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address of the account.
 */
export const expectAccountPage = async (page: Page, address: string): Promise<void> => {
  await expect(page).toHaveURL(`${appOrigin()}${accountPath}`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(texts.accountTitle);
  await expect(page.getByRole("main").getByText(address, { exact: true })).toBeVisible();
};

/**
 * Sees that the page is the one a user is on after a sign-in, and after a sign-up that signs in, when no return
 * address names another page: the address of the list of the resumes, its title, and the button "Sign out", which the
 * header shows to a signed-in user only.
 *
 * @param page - The page of the test.
 */
export const expectResumesPage = async (page: Page): Promise<void> => {
  await expect(page).toHaveURL(`${appOrigin()}${resumesPath}`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(texts.resumesTitle);
  await expect(page.getByRole("banner").getByRole("button", { name: texts.signOut, exact: true })).toBeVisible();
};

/**
 * Goes to the account page with the link of the header, as a user does after a sign-in. It ends when the account page
 * shows the address of the account.
 *
 * @param page - A page of a signed-in user.
 * @param address - The e-mail address of the account.
 */
export const goToAccount = async (page: Page, address: string): Promise<void> => {
  await page.getByRole("banner").getByRole("link", { name: texts.account, exact: true }).press("Enter");

  await expectAccountPage(page, address);
};

/**
 * Signs in through the sign-in page. It ends on the list of the resumes, as {@link expectResumesPage} sees it; a test
 * that needs the account page goes there with {@link goToAccount}.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address of the account.
 * @param password - The password of the account.
 */
export const signIn = async (page: Page, address: string, password: string): Promise<void> => {
  await sendSignInForm(page, address, password);

  await expectResumesPage(page);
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
 * Answers the page of the stand-in for Google sign-in, which a press on "Continue with Google" opens. It waits for
 * the page by its title, types the address into the field by its label, sets the box of the verified address and
 * the subject when the test gives them, and presses "Continue" or "Cancel". It ends with the press: the test waits
 * for the page the app shows next.
 *
 * @param page - The page of the test, which is on its way to the page of the stand-in or already shows it.
 * @param answer - The address, and when the test sets them the verified box, the subject and the button.
 */
export const passStandIn = async (page: Page, answer: StandInAnswer): Promise<void> => {
  await expect(page.getByRole("heading", { level: 1, name: standInPage.title, exact: true })).toBeVisible();
  await page.getByLabel(standInPage.email, { exact: true }).fill(answer.email);
  if (answer.verified !== undefined) {
    await page.getByRole("checkbox", { name: standInPage.verified, exact: true }).setChecked(answer.verified);
  }
  if (answer.subject !== undefined) {
    await page.getByLabel(standInPage.subject, { exact: true }).fill(answer.subject);
  }
  const button = answer.action === "cancel" ? standInPage.cancel : standInPage.continue;

  await page.getByRole("button", { name: button, exact: true }).click();
};

/**
 * Makes a whole trip to Google from the open page: it presses "Continue with Google" in the main part of the page
 * and answers the page of the stand-in with {@link passStandIn}. It ends with the press on the stand-in's button:
 * the test waits for the page the app shows next, and asserts on it.
 *
 * @param page - A page that shows the sign-in page or the sign-up page.
 * @param answer - The address, and when the test sets them the verified box, the subject and the button.
 */
export const continueWithGoogleAs = async (page: Page, answer: StandInAnswer): Promise<void> => {
  await page.getByRole("main").getByRole("button", { name: continueWithGoogle, exact: true }).click();

  await passStandIn(page, answer);
};

/**
 * Signs up with Google as a visitor does: on the sign-up page it makes the trip to Google with the address, which
 * the provider calls verified, and on the consent page it ticks the consent box and presses "Create account". The
 * address must have no account with a verified address and no Google account of another subject. It ends on the list
 * of the resumes, as {@link expectResumesPage} sees it, so the browser is signed in after it.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address the provider reports, which becomes the address of the account.
 */
export const signUpWithGoogle = async (page: Page, address: string): Promise<void> => {
  await page.goto(signUpPath);
  await continueWithGoogleAs(page, { email: address });
  await expect(page).toHaveURL(`${appOrigin()}${googleSignUpPage.path}`);
  const main = page.getByRole("main");
  await expect(main.getByText(address, { exact: true })).toBeVisible();
  await main.getByRole("checkbox", { name: googleSignUpPage.consent, exact: true }).check();
  await main.getByRole("button", { name: googleSignUpPage.createAccount, exact: true }).click();

  await expectResumesPage(page);
};

/**
 * Finds the heading of the section "Ways to sign in" of the account page, which takes focus after a change.
 *
 * @param page - A page that shows the account page.
 * @returns The heading of level 2.
 */
export const waysInHeading = (page: Page): Locator =>
  page.getByRole("heading", { level: 2, name: waysInSection.title, exact: true });

/**
 * Finds the group of one row of the section "Ways to sign in" of the account page. A test finds the state value,
 * the control and the message of a row inside its group, because the page holds one message for each row.
 *
 * @param page - A page that shows the account page.
 * @param row - The row: the password or Google.
 * @returns The group named by the name of the row, inside the section.
 */
export const wayInGroup = (page: Page, row: "password" | "google"): Locator =>
  page
    .getByRole("region", { name: waysInSection.title, exact: true })
    .getByRole("group", { name: waysInSection[row], exact: true });

/**
 * Gives the account of the open account page a password, as its user does: the password in the field of the
 * Password row, and the button "Add a password". The account must have no password. It ends when the row shows
 * "Set" and its message holds the result.
 *
 * @param page - A page that shows the account page of a signed-in user.
 * @param password - The password to add.
 */
export const addPassword = async (page: Page, password: string): Promise<void> => {
  const group = wayInGroup(page, "password");
  await group.getByLabel(waysInSection.newPassword, { exact: true }).fill(password);
  await group.getByRole("button", { name: waysInSection.addPassword, exact: true }).click();

  await expect(group.getByText(waysInSection.passwordSet, { exact: true })).toBeVisible();
  await expect(group.getByRole("status")).toHaveText(waysInSection.passwordAdded);
};

/**
 * Makes a whole trip to Google from the account page, as a user who connects a Google account does: it presses
 * "Connect Google" in the Google row and answers the page of the stand-in with {@link passStandIn}. The account
 * must have no Google account. It ends with the press on the stand-in's button: the test waits for the account
 * page the server sends the browser back to, and asserts on what its Google row shows.
 *
 * @param page - A page that shows the account page of a signed-in user.
 * @param answer - The address, and when the test sets them the verified box, the subject and the button.
 */
export const connectGoogle = async (page: Page, answer: StandInAnswer): Promise<void> => {
  await wayInGroup(page, "google").getByRole("button", { name: waysInSection.connectGoogle, exact: true }).click();

  await passStandIn(page, answer);
};

/**
 * Asks for a link to set a new password, through the forgot-password page: the address and the button "Send the
 * link". It ends when the page shows the inbox view with the address. The page shows that view for every address,
 * with an account or without one.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address to ask for.
 */
export const askForReset = async (page: Page, address: string): Promise<void> => {
  await page.goto(forgotPasswordPath);
  await page.getByLabel(texts.email, { exact: true }).fill(address);
  await page.getByRole("button", { name: texts.sendLink, exact: true }).click();

  await expect(page.getByRole("heading", { level: 1 })).toHaveText(texts.inboxTitle);
  await expect(page.getByRole("main")).toContainText(address);
};

/**
 * Asks the backend for the session of the browser context of a page, with one `GET /api/account/session` sent by
 * `fetch` from the page. So the request carries the cookies of the context and passes the guard of the context, and
 * the app on the page learns nothing of the answer.
 *
 * @param page - A page of the context, which shows a page of the app.
 * @returns The `state` of the answer, `SignedIn` or `SignedOut`; for an answer with no state, the text `HTTP` and
 *   the status of the answer.
 */
export const sessionStateOf = (page: Page): Promise<string> =>
  page.evaluate(async (route) => {
    const response = await fetch(route, { cache: "no-store" });
    const answer: unknown = await response.json().catch(() => undefined);
    const hasState = typeof answer === "object" && answer !== null && "state" in answer;
    return hasState && typeof answer.state === "string" ? answer.state : `HTTP ${String(response.status)}`;
  }, sessionRoute);

/**
 * One stop of the Tab key, or the element focus was moved to: the landmark it sits in, its role and its accessible
 * name.
 */
export interface FocusStop {
  /** The landmark the element sits in: the header, the main part or the footer of the page. */
  readonly landmark: "banner" | "main" | "contentinfo";
  /** The role of the element. A password input counts as a `textbox`. */
  readonly role: "link" | "button" | "textbox" | "checkbox" | "combobox" | "group" | "heading";
  /** The accessible name of the element. */
  readonly name: string;
}

/**
 * What {@link focusedStop} reads from the focused element: the members of a {@link FocusStop}, as the page has them.
 * The landmark is `none` for an element that sits in none of the three.
 */
export type FocusedElement = { readonly [Member in keyof FocusStop]: string };

const landmarks = ["banner", "main", "contentinfo"] as const;
const snapshotTimeoutMs = 1000;

/**
 * The first line of the accessibility snapshot of one element: a dash, the role, and the name in double quotes when
 * the element has one.
 */
const snapshotLine = /^- (?<role>[a-z]+)(?: (?<name>"(?:[^"\\]|\\.)*"))?/u;

/**
 * Reads the text between the double quotes of a name of an accessibility snapshot.
 *
 * @param quoted - The name with its quotes; nothing for an element without a name.
 * @returns The name, or an empty text.
 */
const unquoted = (quoted: string | undefined): string => {
  const name: unknown = quoted === undefined ? "" : JSON.parse(quoted);
  return typeof name === "string" ? name : "";
};

/**
 * Names the element of a page that has keyboard focus, as a user of a screen reader meets it: the role and the
 * accessible name come from the accessibility snapshot of the element, and the landmark is the one of the header,
 * the main part and the footer that holds it. A test compares the answer with the stop it expects, so a wrong
 * element shows with its own role and name in the failure.
 *
 * @param page - The page.
 * @returns The landmark, the role and the accessible name of the focused element; nothing when no element has
 *   focus. When the snapshot does not start with a role, the role is the whole first line of the snapshot.
 */
export const focusedStop = async (page: Page): Promise<FocusedElement | undefined> => {
  const focused = page.locator(":focus");
  const snapshot = await focused.ariaSnapshot({ timeout: snapshotTimeoutMs }).catch(() => undefined);
  if (snapshot === undefined) {
    return undefined;
  }
  const [line = ""] = snapshot.split("\n");
  const parts = snapshotLine.exec(line)?.groups;
  const holdsFocus = await Promise.all(
    landmarks.map(async (landmark) => (await page.getByRole(landmark).locator(":focus").count()) > 0),
  );
  return {
    landmark: landmarks.find((_, index) => holdsFocus[index] === true) ?? "none",
    role: parts?.["role"] ?? line,
    name: unquoted(parts?.["name"]),
  };
};

/**
 * Finds out whether the Tab key of the browser of a page stops on links. Most browsers do; Safari does not unless
 * its user turns that on, and a WebKit build may follow Safari. The answer is a setting of the browser and not of
 * the app, so it is read on an empty page with one link, which asks no server for anything. A keyboard test leaves
 * the links out of the stops it expects in a browser that answers no. The answer is added to the report of the
 * running test as the annotation "Tab stops on links", so a run shows which tests walked without the links.
 *
 * @param page - A page of the browser context to ask.
 * @returns Whether Tab moves focus to a link.
 */
export const tabReachesLinks = async (page: Page): Promise<boolean> => {
  const probe = await page.context().newPage();
  await probe.setContent('<a href="#link">A link</a>');
  await probe.keyboard.press("Tab");
  const reachesLink = await probe.evaluate(() => document.activeElement instanceof HTMLAnchorElement);
  await probe.close();
  test.info().annotations.push({ type: "Tab stops on links", description: reachesLink ? "yes" : "no" });
  return reachesLink;
};

/**
 * Gives the stops the Tab key reaches in a browser.
 *
 * @param stops - Every stop of the Tab key, in order.
 * @param reachesLinks - Whether the Tab key of the browser stops on links, as {@link tabReachesLinks} answers.
 * @returns All the stops, or all but the links in a browser whose Tab key does not stop on links.
 */
export const reachableStops = (stops: readonly FocusStop[], reachesLinks: boolean): readonly FocusStop[] =>
  reachesLinks ? stops : stops.filter(({ role }) => role !== "link");

/**
 * Gives a part of the stops of a page: the stops after one stop, up to and with another.
 *
 * @param stops - The stops of the page, in order.
 * @param last - The last stop of the part.
 * @param after - The stop the part starts after; the part starts at the first stop when it is left out.
 * @returns The part.
 * @throws When the page has no such stop, so a walk over a part never passes by walking nothing.
 */
export const stopsThrough = (stops: readonly FocusStop[], last: FocusStop, after?: FocusStop): readonly FocusStop[] => {
  const start = after === undefined ? 0 : stops.indexOf(after) + 1;
  const part = stops.slice(start, stops.indexOf(last) + 1);
  if (part.length === 0 || (after !== undefined && start === 0)) {
    throw new Error(`The stops hold no part that ends on the ${last.role} "${last.name}".`);
  }
  return part;
};

/**
 * Sees that keyboard focus is on one element, read from the focused element by its landmark, role and name.
 *
 * @param page - The page of the test.
 * @param stop - The element that must have focus.
 */
export const expectFocusOn = async (page: Page, stop: FocusStop): Promise<void> => {
  await expect.poll(() => focusedStop(page), `focus on the ${stop.role} "${stop.name}"`).toEqual(stop);
};

/**
 * Presses Tab once for each stop and sees focus arrive on it.
 *
 * @param page - The page of the test.
 * @param stops - The stops to walk, in order, from where focus is; only those the browser reaches, as
 *   {@link reachableStops} gives them.
 */
export const tabThrough = async (page: Page, stops: readonly FocusStop[]): Promise<void> => {
  for (const stop of stops) {
    await page.keyboard.press("Tab");

    await expectFocusOn(page, stop);
  }
};

/**
 * Lists the requests of a page to one path, from now on.
 *
 * @param page - The page to listen to.
 * @param path - The path of the requests to list.
 * @returns The method of each request to the path, in order; the list grows while the page lives.
 */
export const requestsTo = (page: Page, path: string): readonly string[] => {
  const methods: string[] = [];
  page.on("request", (request) => {
    if (new URL(request.url()).pathname === path) {
      methods.push(request.method());
    }
  });
  return methods;
};
