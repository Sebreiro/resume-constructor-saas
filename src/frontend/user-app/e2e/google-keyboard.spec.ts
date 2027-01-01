import type { Page } from "@playwright/test";
import {
  appOrigin,
  continueWithGoogle,
  continueWithGoogleAs,
  expectAccountPage,
  expectFocusOn,
  googleResultTexts,
  googleSignUpPage,
  newAddress,
  passStandIn,
  reachableStops,
  requestsTo,
  standInPage,
  stopsThrough,
  tabReachesLinks,
  tabThrough,
  testPassword,
} from "./account.ts";
import type { FocusStop } from "./account.ts";
import { expect, test } from "./fixtures.ts";

const signInPath = "/sign-in";
const signUpPath = "/sign-up";

const signInRoute = "/api/account/sign-in";
const googleStartRoute = "/api/account/google/start";
const googleSignUpRoute = "/api/account/google/sign-up";

const wrongCredentials = "The e-mail address or the password is wrong. Check both and try again.";

const productName: FocusStop = { landmark: "banner", role: "link", name: "Resume Constructor" };
const languageSelect: FocusStop = { landmark: "banner", role: "combobox", name: "Language" };

const visitorHeader: readonly FocusStop[] = [
  productName,
  { landmark: "banner", role: "link", name: "Sign in" },
  { landmark: "banner", role: "link", name: "Sign up" },
  languageSelect,
];

const footer: readonly FocusStop[] = [
  { landmark: "contentinfo", role: "link", name: "Terms of Service" },
  { landmark: "contentinfo", role: "link", name: "Privacy Policy" },
];

const emailField: FocusStop = { landmark: "main", role: "textbox", name: "E-mail address" };
const passwordField: FocusStop = { landmark: "main", role: "textbox", name: "Password" };
const showPassword: FocusStop = { landmark: "main", role: "checkbox", name: "Show password" };
const signInButton: FocusStop = { landmark: "main", role: "button", name: "Sign in" };
const googleButton: FocusStop = { landmark: "main", role: "button", name: continueWithGoogle };
const consentBox: FocusStop = { landmark: "main", role: "checkbox", name: googleSignUpPage.consent };
const createAccount: FocusStop = { landmark: "main", role: "button", name: googleSignUpPage.createAccount };

const documentLinks: readonly FocusStop[] = [
  { landmark: "main", role: "link", name: "Terms of Service" },
  { landmark: "main", role: "link", name: "Privacy Policy" },
];

const signInStops: readonly FocusStop[] = [
  ...visitorHeader,
  emailField,
  passwordField,
  showPassword,
  signInButton,
  googleButton,
];

const signUpStops: readonly FocusStop[] = [
  ...visitorHeader,
  emailField,
  passwordField,
  showPassword,
  consentBox,
  ...documentLinks,
  createAccount,
  googleButton,
];

/**
 * Every stop of the consent page of a Google sign-up in its form state, in the reading order.
 */
const consentStops: readonly FocusStop[] = [
  ...visitorHeader,
  consentBox,
  ...documentLinks,
  createAccount,
  { landmark: "main", role: "link", name: googleSignUpPage.back },
  ...footer,
];

const accountTitle: FocusStop = { landmark: "main", role: "heading", name: "Your account" };

/**
 * Waits for the items of the header, which come with the session answer, so the tab order of the page is settled
 * before the first key.
 *
 * @param page - The page of the test.
 * @param stops - The stops of the page, in order.
 */
const expectHeader = async (page: Page, stops: readonly FocusStop[]): Promise<void> => {
  const header = page.getByRole("banner");
  for (const { role, name } of stops.filter(({ landmark }) => landmark === "banner")) {
    await expect(header.getByRole(role, { name, exact: true })).toBeVisible();
  }
};

/**
 * Opens a page of the app for a keyboard test, with the tab order settled before the first key. Focus starts at the
 * top of the page, because the page is loaded anew.
 *
 * @param page - The page of the test.
 * @param path - The path to open.
 * @param stops - The stops of the page, in order.
 * @returns The stops the Tab key reaches in the browser of the test.
 */
const openForKeyboard = async (
  page: Page,
  path: string,
  stops: readonly FocusStop[],
): Promise<readonly FocusStop[]> => {
  const reachesLinks = await tabReachesLinks(page);
  await page.goto(path);
  await expectHeader(page, stops);
  return reachableStops(stops, reachesLinks);
};

/**
 * Sees that the app moved no focus on a page that a redirect from the provider opened: the focused element is the
 * body of the document, as after any first load, and the first Tab stops on the first stop of the page. The test
 * has seen the page in its settled state before, so a late move of focus would have happened by then.
 *
 * @param page - The page of the test.
 * @param stops - The stops of the page the Tab key reaches, in order.
 */
const expectNoFocusMoved = async (page: Page, stops: readonly FocusStop[]): Promise<void> => {
  expect(await page.evaluate(() => document.activeElement === document.body), "focus is on no element").toBe(true);

  await tabThrough(page, stops.slice(0, 1));
};

/**
 * Walks with Tab from the top of a page to its submit button and then to "Continue with Google", which must be the
 * very next stop, and presses Enter on it. It ends on the page of the stand-in.
 *
 * @param page - A page opened with {@link openForKeyboard}.
 * @param stops - The stops of the page the Tab key reaches, in order.
 * @param submit - The submit button of the form of the page.
 */
const startTripByKeyboard = async (page: Page, stops: readonly FocusStop[], submit: FocusStop): Promise<void> => {
  await tabThrough(page, stopsThrough(stops, submit));
  await tabThrough(page, [googleButton]);
  await page.keyboard.press("Enter");

  await expect(page.getByRole("heading", { level: 1, name: standInPage.title, exact: true })).toBeVisible();
  const address = new URL(page.url());
  expect(address.origin).toBe(appOrigin());
  expect(address.pathname.startsWith(standInPage.pathStart)).toBe(true);
};

/**
 * Waits for the consent page in its form state after a trip to Google: its address, the e-mail address the provider
 * reported, the box not ticked, and the items of the header.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address the provider reported.
 */
const expectConsentPage = async (page: Page, address: string): Promise<void> => {
  await expect(page).toHaveURL(`${appOrigin()}${googleSignUpPage.path}`);
  await expect(page.getByRole("main").getByText(address, { exact: true })).toBeVisible();
  await expect(page.getByRole("checkbox", { name: consentBox.name, exact: true })).not.toBeChecked();
  await expectHeader(page, consentStops);
};

/**
 * Makes a trip to Google from the sign-up page with a new address, to the consent page in its form state. Focus is
 * at the top of the page afterwards, because the redirect loads the page anew.
 *
 * @param page - The page of the test.
 * @returns The stops of the consent page the Tab key reaches in the browser of the test, in order.
 */
const openConsentPage = async (page: Page): Promise<readonly FocusStop[]> => {
  const address = newAddress();
  const reachesLinks = await tabReachesLinks(page);
  await page.goto(signUpPath);
  await continueWithGoogleAs(page, { email: address });
  await expectConsentPage(page, address);
  return reachableStops(consentStops, reachesLinks);
};

test("on the sign-in page Tab reaches Continue with Google after the submit button, and Enter starts the trip", async ({
  page,
}) => {
  const stops = await openForKeyboard(page, signInPath, signInStops);

  await startTripByKeyboard(page, stops, signInButton);
});

test("on the sign-up page Tab reaches Continue with Google after the submit button, and Enter starts the trip", async ({
  page,
}) => {
  const stops = await openForKeyboard(page, signUpPath, signUpStops);

  await startTripByKeyboard(page, stops, createAccount);
});

test("Enter in a field of the sign-in form never starts a Google trip", async ({ page }) => {
  const signIns = requestsTo(page, signInRoute);
  const starts = requestsTo(page, googleStartRoute);
  const stops = await openForKeyboard(page, signInPath, signInStops);
  await tabThrough(page, stopsThrough(stops, emailField));
  await page.keyboard.type(newAddress());
  await tabThrough(page, [passwordField]);
  await page.keyboard.type(testPassword);

  await page.keyboard.press("Enter");

  await expect(page.getByRole("main").getByText(wrongCredentials, { exact: true })).toBeVisible();
  await expect(page).toHaveURL(`${appOrigin()}${signInPath}`);
  expect(signIns).toEqual(["POST"]);
  expect(starts).toEqual([]);
});

test("a Google sign-up with the keyboard alone", async ({ page }) => {
  const address = newAddress();
  const signUps = requestsTo(page, googleSignUpRoute);
  const reachesLinks = await tabReachesLinks(page);
  await page.goto(signUpPath);
  await expectHeader(page, signUpStops);
  await startTripByKeyboard(page, reachableStops(signUpStops, reachesLinks), createAccount);

  await passStandIn(page, { email: address });

  const stops = reachableStops(consentStops, reachesLinks);
  await expectConsentPage(page, address);
  await expectNoFocusMoved(page, stops);

  await tabThrough(page, stopsThrough(stops, consentBox, stops[0]));
  await page.keyboard.press("Space");
  await expect(page.getByRole("checkbox", { name: consentBox.name, exact: true })).toBeChecked();
  await tabThrough(page, stopsThrough(stops, createAccount, consentBox));
  await page.keyboard.press("Enter");

  await expectAccountPage(page, address);
  await expectFocusOn(page, accountTitle);
  expect(signUps).toEqual(["POST"]);
});

test("Enter on the consent box without the tick sends nothing and shows a new alert each time", async ({ page }) => {
  const signUps = requestsTo(page, googleSignUpRoute);
  const stops = await openConsentPage(page);
  const alert = page.getByRole("main").getByRole("alert");
  await tabThrough(page, stopsThrough(stops, consentBox));

  await page.keyboard.press("Enter");

  await expect(alert).toHaveText(googleSignUpPage.consentRequired);
  await expectFocusOn(page, consentBox);
  const firstAlert = await alert.elementHandle();

  await page.keyboard.press("Enter");

  await expect.poll(() => firstAlert.evaluate((node) => node.isConnected)).toBe(false);
  await expect(alert).toHaveText(googleSignUpPage.consentRequired);
  await expectFocusOn(page, consentBox);
  await expect(page.getByRole("checkbox", { name: consentBox.name, exact: true })).not.toBeChecked();
  await expect(page).toHaveURL(`${appOrigin()}${googleSignUpPage.path}`);
  expect(signUps).toEqual([]);
});

test("the tab order of the consent page follows the reading order", async ({ page }) => {
  const stops = await openConsentPage(page);

  await tabThrough(page, stops);
});

test("the page after a refused trip moved no focus", async ({ page }) => {
  const stops = await openForKeyboard(page, signInPath, signInStops);

  await continueWithGoogleAs(page, { email: newAddress(), verified: false });

  await expect(page.getByRole("main").getByText(googleResultTexts.emailNotVerified, { exact: true })).toBeVisible();
  await expect(page).toHaveURL(`${appOrigin()}${signInPath}`);
  await expectHeader(page, signInStops);
  await expectNoFocusMoved(page, stops);
});
