import type { Browser, BrowserContext, Locator, Page } from "@playwright/test";
import {
  focusedStop,
  makeVerifiedAccount,
  requestsTo,
  signIn,
  signOut,
  submitSignInForm,
  testPassword,
} from "./account.ts";
import type { FocusStop } from "./account.ts";
import { expect, openGuardedContext, test } from "./fixtures.ts";

const accountPath = "/account";
const signInPath = "/sign-in";
const signInFromAccountPath = "/sign-in?returnTo=%2Faccount";
const termsPath = "/terms";
const signInRoute = "/api/account/sign-in";

const sessionCookieName = "rc_session";
const sessionLifetimeMs = 30 * 24 * 60 * 60 * 1000;
const clockSlackMs = 5000;
const savedLanguageKey = "resume-constructor.language";

const english = {
  code: "en",
  accountTitle: "Your account",
  signInTitle: "Sign in",
  termsTitle: "Terms of Service",
  account: "Account",
  signOut: "Sign out",
  signIn: "Sign in",
  signUp: "Sign up",
} as const;

const termsTitle: FocusStop = { landmark: "main", role: "heading", name: english.termsTitle };

const titleOf = (page: Page): Locator => page.getByRole("heading", { level: 1 });

const addressOn = (page: Page, address: string): Locator => page.getByRole("main").getByText(address, { exact: true });

/**
 * Sees that a page shows the account page of one account: the address of the page, the title and the e-mail address
 * of the account.
 *
 * @param page - The page.
 * @param address - The e-mail address of the account.
 */
const expectAccountPage = async (page: Page, address: string): Promise<void> => {
  await expect(page).toHaveURL(accountPath);
  await expect(titleOf(page)).toHaveText(english.accountTitle);
  await expect(addressOn(page, address)).toBeVisible();
};

/**
 * Sees that a page shows the sign-in page a visitor is sent to from the account page: the address of the page
 * carries the account page as the page to go back to, and the title is the one of the sign-in page.
 *
 * @param page - The page.
 */
const expectSentToSignIn = async (page: Page): Promise<void> => {
  await expect(page).toHaveURL(signInFromAccountPath);
  await expect(titleOf(page)).toHaveText(english.signInTitle);
};

/**
 * Sees that the header of a page shows the items of a signed-in user, "Account" and "Sign out", and none of a
 * visitor.
 *
 * @param page - The page.
 */
const expectSignedInHeader = async (page: Page): Promise<void> => {
  const header = page.getByRole("banner");
  await expect(header.getByRole("link", { name: english.account, exact: true })).toBeVisible();
  await expect(header.getByRole("button", { name: english.signOut, exact: true })).toBeVisible();
  await expect(header.getByRole("link", { name: english.signIn, exact: true })).toHaveCount(0);
};

/**
 * Sees that the header of a page shows the links of a visitor, "Sign in" and "Sign up", and no item of a signed-in
 * user.
 *
 * @param page - The page.
 */
const expectVisitorHeader = async (page: Page): Promise<void> => {
  const header = page.getByRole("banner");
  await expect(header.getByRole("link", { name: english.signIn, exact: true })).toBeVisible();
  await expect(header.getByRole("link", { name: english.signUp, exact: true })).toBeVisible();
  await expect(header.getByRole("link", { name: english.account, exact: true })).toHaveCount(0);
  await expect(header.getByRole("button", { name: english.signOut, exact: true })).toHaveCount(0);
};

/**
 * Makes a verified account of its own and signs in through the page.
 *
 * @param page - The page of the test.
 * @returns The e-mail address of the account.
 */
const signInAsNewUser = async (page: Page): Promise<string> => {
  const address = await makeVerifiedAccount(page);
  await signIn(page, address, testPassword);
  return address;
};

/**
 * Closes the browser of a page and opens it again, as a user does who comes back later: the storage state of the
 * context of the page is kept in memory, that context is closed, and a new guarded context starts from the state.
 * The state holds the cookies that outlive the browser and the local storage, and it is written to no file.
 *
 * @param page - A page of the context to close.
 * @param browser - The browser of the test.
 * @returns The new context; the caller closes it.
 */
const openBrowserAgain = async (page: Page, browser: Browser): Promise<BrowserContext> => {
  const storageState = await page.context().storageState();
  await page.context().close();
  return openGuardedContext(browser, { storageState });
};

test("a user is still signed in after the browser was closed and opened again", async ({ page, browser }) => {
  const address = await signInAsNewUser(page);

  const second = await openBrowserAgain(page, browser);
  try {
    const reopened = await second.newPage();
    const signIns = requestsTo(reopened, signInRoute);
    await reopened.goto(accountPath);

    await expectAccountPage(reopened, address);
    await expectSignedInHeader(reopened);
    expect(signIns).toEqual([]);
  } finally {
    await second.close();
  }
});

test("the second context is guarded", async ({ page, browser, foreignRequests }) => {
  const address = await signInAsNewUser(page);

  const second = await openBrowserAgain(page, browser);
  try {
    const reopened = await second.newPage();
    await reopened.goto(accountPath);

    await expectAccountPage(reopened, address);
    expect(foreignRequests).toEqual([]);
  } finally {
    await second.close();
  }
});

test("the session cookie is HttpOnly, SameSite=Lax, on the path / and lives about 30 days", async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  const before = Date.now();
  await signIn(page, address, testPassword);

  const cookies = await page.context().cookies();
  const after = Date.now();

  expect(cookies.map(({ name }) => name)).toEqual([sessionCookieName]);
  const [cookie] = cookies;
  expect(cookie).toMatchObject({ httpOnly: true, sameSite: "Lax", path: "/", domain: "localhost" });
  const expiresMs = (cookie?.expires ?? 0) * 1000;
  expect(expiresMs).toBeGreaterThanOrEqual(before + sessionLifetimeMs - clockSlackMs);
  expect(expiresMs).toBeLessThanOrEqual(after + sessionLifetimeMs + clockSlackMs);
});

test("the browser's storage holds no token", async ({ page }) => {
  await signInAsNewUser(page);

  const stored = await page.evaluate(() => {
    const entriesOf = (storage: Storage): [string, string | null][] =>
      Object.keys(storage).map((key) => [key, storage.getItem(key)]);
    return { local: entriesOf(window.localStorage), session: entriesOf(window.sessionStorage) };
  });

  expect(stored).toEqual({ local: [[savedLanguageKey, english.code]], session: [] });
});

test("a visitor who opens /account is sent to sign-in and brought back after signing in", async ({ page }) => {
  const address = await makeVerifiedAccount(page);

  await page.goto(accountPath);

  await expectSentToSignIn(page);
  await expectVisitorHeader(page);

  await submitSignInForm(page, address, testPassword);

  await expectAccountPage(page, address);
  await expectSignedInHeader(page);
});

test("a user signs out on the account page and can no longer open it", async ({ page }) => {
  const address = await signInAsNewUser(page);

  await signOut(page);

  await expectSentToSignIn(page);
  expect(await page.context().cookies()).toEqual([]);

  await page.goto(accountPath);

  await expectSentToSignIn(page);
  await expectVisitorHeader(page);

  await page.goBack();

  await expectSentToSignIn(page);
  await expect(addressOn(page, address)).toHaveCount(0);
});

test("a user signs out from a public page and stays there", async ({ page }) => {
  await signInAsNewUser(page);
  await page.getByRole("contentinfo").getByRole("link", { name: english.termsTitle, exact: true }).click();
  await expect(page).toHaveURL(termsPath);
  await expectSignedInHeader(page);

  await signOut(page);

  await expectVisitorHeader(page);
  await expect(page).toHaveURL(termsPath);
  await expect(titleOf(page)).toHaveText(english.termsTitle);
  await expect.poll(() => focusedStop(page), "focus on the title of the page").toEqual(termsTitle);
  expect(await page.context().cookies()).toEqual([]);

  await page.goBack();

  await expectSentToSignIn(page);
});

test("a signed-in user who opens the sign-in page is sent to the account page", async ({ page }) => {
  const address = await signInAsNewUser(page);

  await page.goto(signInPath);

  await expectAccountPage(page, address);
  await expectSignedInHeader(page);
});
