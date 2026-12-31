import type { Locator, Page } from "@playwright/test";
import {
  askForReset,
  mailSubjects,
  makeVerifiedAccount,
  newAddress,
  openMailLink,
  requestsTo,
  sendSignInForm,
  sessionStateOf,
  signIn,
  testPassword,
} from "./account.ts";
import { waitForMail } from "./caught-mail.ts";
import { expect, openGuardedContext, test } from "./fixtures.ts";

const accountPath = "/account";
const signInPath = "/sign-in";
const signInFromAccountPath = "/sign-in?returnTo=%2Faccount";
const resetPasswordPath = "/reset-password";
const resetPasswordRoute = "/api/account/reset-password";

const newPassword = "a new password of the test";
const otherPassword = "another password nobody saved";
const shortPassword = "too short";

const signedOut = "SignedOut";
const otherBrowserTimeoutMs = 10_000;
const noMailWaitMs = 3000;

const english = {
  inboxTitle: "Check your inbox",
  resetTitle: "Set a new password",
  newPassword: "New password",
  save: "Save the password",
  doneTitle: "Password changed",
  doneText: "Your new password is saved, and every device is signed out. Sign in with the new password.",
  goToSignIn: "Go to sign in",
  linkTitle: "This link does not work",
  linkInvalid: "The link was already used, is too old, or is incomplete. Ask for a new one.",
  passwordTooShort: "The password needs 12 characters or more.",
  wrongCredentials: "The e-mail address or the password is wrong. Check both and try again.",
  signInTitle: "Sign in",
  email: "E-mail address",
  account: "Account",
  signOut: "Sign out",
  signIn: "Sign in",
  signUp: "Sign up",
} as const;

const signedInResetTitle =
  "after a reset by a signed-in user the header shows the visitor's links and 'Go to sign in' opens the sign-in page";

const inboxText = (address: string): string =>
  `If ${address} has an account, we sent it a link to set a new password. The link works once and for a limited time.`;

const titleOf = (page: Page): Locator => page.getByRole("heading", { level: 1 });

const alertOf = (page: Page): Locator => page.getByRole("main").getByRole("alert");

/**
 * Asks for a reset link on the forgot-password page and sees the inbox view with its one sentence, which names the
 * address and is the same for every address.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address to ask for.
 */
const askAndSeeInbox = async (page: Page, address: string): Promise<void> => {
  await askForReset(page, address);

  await expect(titleOf(page)).toHaveText(english.inboxTitle);
  await expect(page.getByText(inboxText(address), { exact: true })).toBeVisible();
};

/**
 * Opens the link of the newest caught reset e-mail for an address and sees the form of the reset page, with no
 * fragment left in the address bar. The token of the link comes from the caught e-mail and from nowhere else.
 *
 * @param page - The page that opens the link.
 * @param address - The e-mail address the e-mail went to.
 */
const openResetLink = async (page: Page, address: string): Promise<void> => {
  await openMailLink(page, address, mailSubjects.resetPassword);

  await expect(page).toHaveURL(resetPasswordPath);
  expect(new URL(page.url()).hash).toBe("");
  await expect(titleOf(page)).toHaveText(english.resetTitle);
};

/**
 * Enters a password in the form of the reset page and presses "Save the password". It says nothing about the
 * answer: the test asserts on what the page shows.
 *
 * @param page - A page that shows the form of the reset page.
 * @param password - The password to enter.
 */
const sendNewPassword = async (page: Page, password: string): Promise<void> => {
  await page.getByLabel(english.newPassword, { exact: true }).fill(password);
  await page.getByRole("button", { name: english.save, exact: true }).click();
};

/**
 * Sets a new password as a user does who forgot the old one: the forgot-password form, the link of the caught
 * e-mail, the new password and the button. It ends when the page shows the done view.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address of the account.
 * @param password - The new password.
 */
const resetPassword = async (page: Page, address: string, password: string): Promise<void> => {
  await askAndSeeInbox(page, address);
  await openResetLink(page, address);
  await sendNewPassword(page, password);

  await expect(titleOf(page)).toHaveText(english.doneTitle);
};

/**
 * Waits until the backend answers that the browser of a page is signed out. There is no fixed wait: the session
 * answer is asked until it reads signed out, for ten seconds at most. The backend looks whether a password was reset
 * only for a cookie older than its stamp check interval, so a try inside the interval changes nothing, and a later
 * try meets the check.
 *
 * @param page - A page of the browser.
 */
const expectSignedOutSoon = async (page: Page): Promise<void> => {
  await expect
    .poll(() => sessionStateOf(page), { message: "the session of the other browser", timeout: otherBrowserTimeoutMs })
    .toBe(signedOut);
};

/**
 * Sees that the header shows the links of a visitor and no item of a signed-in user, and that the browser context
 * holds no cookie. Each line reads the page once, with no retry and no wait, so the check passes only when the
 * session of the browser has ended by the time it is called, and it does not depend on the stamp check interval of
 * the run.
 *
 * @param page - The page.
 */
const expectVisitorAtOnce = async (page: Page): Promise<void> => {
  const header = page.getByRole("banner");
  expect(await header.getByRole("link", { name: english.signIn, exact: true }).count()).toBe(1);
  expect(await header.getByRole("link", { name: english.signUp, exact: true }).count()).toBe(1);
  expect(await header.getByRole("link", { name: english.account, exact: true }).count()).toBe(0);
  expect(await header.getByRole("button", { name: english.signOut, exact: true }).count()).toBe(0);
  expect(await page.context().cookies()).toEqual([]);
};

/**
 * Sees that no e-mail is caught for an address, by watching the mail folder of the run for three seconds. It is the
 * one fixed wait of the browser tests, for an e-mail that must not come. Nothing on the page and nothing in an
 * answer tells that no e-mail was written, which is the rule under test, so a test can only watch the folder for a
 * while. An e-mail for an account is caught in under a second.
 *
 * @param address - The e-mail address.
 */
const expectNoMailFor = async (address: string): Promise<void> => {
  await expect(waitForMail(address, { timeoutMs: noMailWaitMs })).rejects.toThrow(`No e-mail for ${address}`);
};

test("a user who forgot the password sets a new one with the link of the e-mail", async ({ page }) => {
  const address = await makeVerifiedAccount(page);

  await askAndSeeInbox(page, address);
  await openResetLink(page, address);
  await sendNewPassword(page, newPassword);

  await expect(titleOf(page)).toHaveText(english.doneTitle);
  await expect(page.getByText(english.doneText, { exact: true })).toBeVisible();
  await expect(page).toHaveURL(resetPasswordPath);

  await signIn(page, address, newPassword);

  await expect(page).toHaveURL(accountPath);
  await expect(page.getByRole("main").getByText(address, { exact: true })).toBeVisible();
});

test("the old password no longer signs in", async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  await resetPassword(page, address, newPassword);

  await sendSignInForm(page, address, testPassword);

  await expect(alertOf(page)).toHaveText(english.wrongCredentials);
  await expect(page).toHaveURL(signInPath);
  expect(await sessionStateOf(page)).toBe(signedOut);
});

/**
 * The used link is opened in the tab that still shows the done view of the reset page, as when a user pastes it
 * there: the page takes the link and shows its form again.
 */
test("the reset link works once", async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  await resetPassword(page, address, newPassword);
  await expect(page).toHaveURL(resetPasswordPath);

  await openResetLink(page, address);
  await sendNewPassword(page, otherPassword);

  await expect(titleOf(page)).toHaveText(english.linkTitle);
  await expect(alertOf(page)).toHaveText(english.linkInvalid);

  await sendSignInForm(page, address, otherPassword);

  await expect(alertOf(page)).toHaveText(english.wrongCredentials);

  await signIn(page, address, newPassword);

  await expect(page).toHaveURL(accountPath);
});

/**
 * The other browser signs in and then stays idle until the first browser shows the done view: its page makes no move
 * and the test sends nothing through it. A request of it that met a stamp check while the old password still held
 * would write its cookie anew and put its next check off.
 */
test("a reset ends the session of another browser", async ({ page, browser }) => {
  const address = await makeVerifiedAccount(page);
  const second = await openGuardedContext(browser);
  try {
    const other = await second.newPage();
    await signIn(other, address, testPassword);

    await resetPassword(page, address, newPassword);

    await expectSignedOutSoon(other);

    await other.goto(accountPath);

    await expect(other).toHaveURL(signInFromAccountPath);
    await expect(titleOf(other)).toHaveText(english.signInTitle);
    expect(await second.cookies()).toEqual([]);
  } finally {
    await second.close();
  }
});

test(signedInResetTitle, async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  await signIn(page, address, testPassword);

  await resetPassword(page, address, newPassword);

  await expectVisitorAtOnce(page);

  await page.getByRole("main").getByRole("link", { name: english.goToSignIn, exact: true }).click();

  await expect(page).toHaveURL(signInPath);
  await expect(titleOf(page)).toHaveText(english.signInTitle);
  await expect(page.getByLabel(english.email, { exact: true })).toBeVisible();
  expect(await sessionStateOf(page)).toBe(signedOut);
  await expect(page).toHaveURL(signInPath);
});

test("forgot-password shows the same result for an address with no account, and no e-mail is caught for it", async ({
  page,
}) => {
  const address = newAddress();

  await askAndSeeInbox(page, address);

  await expectNoMailFor(address);
});

test("a new password that is too short is refused on the page and the link still works afterwards", async ({
  page,
}) => {
  const address = await makeVerifiedAccount(page);
  await askAndSeeInbox(page, address);
  await openResetLink(page, address);
  const sent = requestsTo(page, resetPasswordRoute);

  await sendNewPassword(page, shortPassword);

  await expect(page.getByText(english.passwordTooShort, { exact: true })).toBeVisible();
  await expect(page.getByLabel(english.newPassword, { exact: true })).toBeFocused();
  await expect(titleOf(page)).toHaveText(english.resetTitle);
  expect(sent).toEqual([]);

  await sendNewPassword(page, newPassword);

  await expect(titleOf(page)).toHaveText(english.doneTitle);
  expect(sent).toEqual(["POST"]);

  await signIn(page, address, newPassword);

  await expect(page).toHaveURL(accountPath);
});
