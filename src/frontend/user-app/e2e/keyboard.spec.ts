import type { Page } from "@playwright/test";
import {
  continueWithGoogle,
  focusedStop,
  mailSubjects,
  makeVerifiedAccount,
  newAddress,
  requestsTo,
  signIn,
  tabReachesLinks,
  testPassword,
  wayInGroup,
  waysInSection,
} from "./account.ts";
import type { FocusStop } from "./account.ts";
import { waitForMail } from "./caught-mail.ts";
import { expect, test } from "./fixtures.ts";

const startPath = "/";
const signUpPath = "/sign-up";
const signInPath = "/sign-in";
const accountPath = "/account";
const termsPath = "/terms";
const forgotPasswordPath = "/forgot-password";
const forgotPasswordRoute = "/api/account/forgot-password";

const emailRequired = "Enter your e-mail address.";
const passwordRequired = "Enter a password.";

const languageSelect: FocusStop = { landmark: "banner", role: "combobox", name: "Language" };

const productName: FocusStop = { landmark: "banner", role: "link", name: "Resume Constructor" };

const headerStops: readonly FocusStop[] = [
  productName,
  { landmark: "banner", role: "link", name: "Sign in" },
  { landmark: "banner", role: "link", name: "Sign up" },
  languageSelect,
];

const signedInHeaderStops: readonly FocusStop[] = [
  productName,
  { landmark: "banner", role: "link", name: "Account" },
  { landmark: "banner", role: "button", name: "Sign out" },
  languageSelect,
];

const termsLink: FocusStop = { landmark: "contentinfo", role: "link", name: "Terms of Service" };

const footerStops: readonly FocusStop[] = [
  termsLink,
  { landmark: "contentinfo", role: "link", name: "Privacy Policy" },
];

const termsTitle: FocusStop = { landmark: "main", role: "heading", name: "Terms of Service" };

const emailField: FocusStop = { landmark: "main", role: "textbox", name: "E-mail address" };
const passwordField: FocusStop = { landmark: "main", role: "textbox", name: "Password" };
const consentBox: FocusStop = {
  landmark: "main",
  role: "checkbox",
  name: "I accept the Terms of Service and the Privacy Policy. Both open in a new tab.",
};
const showPassword: FocusStop = { landmark: "main", role: "checkbox", name: "Show password" };
const createAccount: FocusStop = { landmark: "main", role: "button", name: "Create account" };
const googleButton: FocusStop = { landmark: "main", role: "button", name: continueWithGoogle };
const sendAgain: FocusStop = { landmark: "main", role: "button", name: "Send the e-mail again" };
const inboxTitle: FocusStop = { landmark: "main", role: "heading", name: "Check your inbox" };

const signUpStops: readonly FocusStop[] = [
  ...headerStops,
  emailField,
  passwordField,
  showPassword,
  consentBox,
  { landmark: "main", role: "link", name: "Terms of Service" },
  { landmark: "main", role: "link", name: "Privacy Policy" },
  createAccount,
  googleButton,
  { landmark: "main", role: "link", name: "Sign in" },
  ...footerStops,
];

const signInStops: readonly FocusStop[] = [
  ...headerStops,
  emailField,
  passwordField,
  showPassword,
  { landmark: "main", role: "button", name: "Sign in" },
  googleButton,
  { landmark: "main", role: "link", name: "Forgot your password?" },
  { landmark: "main", role: "link", name: "Sign up" },
  ...footerStops,
];

const removePassword: FocusStop = { landmark: "main", role: "button", name: waysInSection.removePassword };

const connectGoogleButton: FocusStop = { landmark: "main", role: "button", name: waysInSection.connectGoogle };

/**
 * The stops of the account page of an account whose only way in is its password: the button of the Password row is
 * unavailable there, and stays a stop. The button of the Google row, "Connect Google", comes after it.
 */
const accountStops: readonly FocusStop[] = [
  ...signedInHeaderStops,
  removePassword,
  connectGoogleButton,
  ...footerStops,
];

const forgotPasswordStops: readonly FocusStop[] = [
  ...headerStops,
  emailField,
  { landmark: "main", role: "button", name: "Send the link" },
  { landmark: "main", role: "link", name: "Back to sign in" },
  ...footerStops,
];

/**
 * Gives the stops the Tab key reaches in a browser.
 *
 * @param stops - Every stop of the Tab key, in order.
 * @param reachesLinks - Whether the Tab key of the browser stops on links.
 * @returns All the stops, or all but the links in a browser whose Tab key does not stop on links.
 */
const reachableStops = (stops: readonly FocusStop[], reachesLinks: boolean): readonly FocusStop[] =>
  reachesLinks ? stops : stops.filter(({ role }) => role !== "link");

/**
 * Opens a page of the app and waits for every stop of the header the test expects. The account items of the header
 * come with the session answer, so the tab order is settled before the first key. Focus starts at the top of the
 * page, because the page is loaded anew.
 *
 * @param page - The page of the test.
 * @param path - The path to open.
 * @param stops - Every stop of the Tab key on the page, in order.
 */
const openSettled = async (page: Page, path: string, stops: readonly FocusStop[]): Promise<void> => {
  await page.goto(path);
  const header = page.getByRole("banner");
  for (const { role, name } of stops.filter(({ landmark }) => landmark === "banner")) {
    await expect(header.getByRole(role, { name, exact: true })).toBeVisible();
  }
};

/**
 * Opens a page of the app for a keyboard test, with the tab order settled before the first key.
 *
 * @param page - The page of the test.
 * @param path - The path to open.
 * @param stops - Every stop of the Tab key on the page, in order.
 * @returns The stops the Tab key reaches in the browser of the test: all of them, or all but the links in a browser
 *   whose Tab key does not stop on links.
 */
const openForKeyboard = async (
  page: Page,
  path: string,
  stops: readonly FocusStop[],
): Promise<readonly FocusStop[]> => {
  const reachesLinks = await tabReachesLinks(page);
  await openSettled(page, path, stops);
  return reachableStops(stops, reachesLinks);
};

/**
 * Sees that keyboard focus is on one element, read from the focused element by its landmark, role and name.
 *
 * @param page - The page of the test.
 * @param stop - The element that must have focus.
 */
const expectFocusOn = async (page: Page, stop: FocusStop): Promise<void> => {
  await expect.poll(() => focusedStop(page), `focus on the ${stop.role} "${stop.name}"`).toEqual(stop);
};

/**
 * Presses Tab once for each stop and sees focus arrive on it.
 *
 * @param page - The page of the test.
 * @param stops - The stops to walk, in order, from where focus is.
 */
const tabThrough = async (page: Page, stops: readonly FocusStop[]): Promise<void> => {
  for (const stop of stops) {
    await page.keyboard.press("Tab");

    await expectFocusOn(page, stop);
  }
};

/**
 * Gives a part of the stops of a page: the stops after one stop, up to and with another.
 *
 * @param stops - The stops of the page, in order.
 * @param last - The last stop of the part.
 * @param after - The stop the part starts after; the part starts at the first stop when it is left out.
 * @returns The part.
 */
const stopsThrough = (stops: readonly FocusStop[], last: FocusStop, after?: FocusStop): readonly FocusStop[] =>
  stops.slice(after === undefined ? 0 : stops.indexOf(after) + 1, stops.indexOf(last) + 1);

/**
 * Puts keyboard focus on a link from code in a browser whose Tab key does not stop on links, where no key of the
 * test reaches the link; it does nothing in a browser whose Tab key stops on links, where the walk before it has
 * already arrived on the link by Tab. So what follows the link, such as Enter on it, is proved in every browser,
 * and the arrival by Tab only where the annotation "Tab stops on links" of the test says yes.
 *
 * @param page - The page of the test.
 * @param link - The link.
 * @param reachesLinks - Whether the Tab key of the browser stops on links.
 */
const focusWhereTabSkipsLinks = async (page: Page, link: FocusStop, reachesLinks: boolean): Promise<void> => {
  if (!reachesLinks) {
    await page.getByRole(link.landmark).getByRole(link.role, { name: link.name, exact: true }).focus();
  }
};

test("a sign-up with the keyboard alone", async ({ page }) => {
  const address = newAddress();
  const stops = await openForKeyboard(page, signUpPath, signUpStops);

  await tabThrough(page, stopsThrough(stops, emailField));
  await page.keyboard.type(address);
  await tabThrough(page, stopsThrough(stops, passwordField, emailField));
  await page.keyboard.type(testPassword);
  await tabThrough(page, stopsThrough(stops, consentBox, passwordField));
  await page.keyboard.press("Space");
  await expect(page.getByRole("checkbox", { name: consentBox.name, exact: true })).toBeChecked();
  await tabThrough(page, stopsThrough(stops, createAccount, consentBox));
  await page.keyboard.press("Enter");

  await expectFocusOn(page, inboxTitle);
  await expect(page.getByRole("main")).toContainText(address);
  expect((await waitForMail(address)).subject).toBe(mailSubjects.verifyEmail);
});

test("the tab order of the sign-up page", async ({ page }) => {
  const stops = await openForKeyboard(page, signUpPath, signUpStops);

  await tabThrough(page, stops);
});

test("the tab order of the sign-in page", async ({ page }) => {
  const stops = await openForKeyboard(page, signInPath, signInStops);

  await tabThrough(page, stops);
});

test("after a failed submit focus is on the first field with an error", async ({ page }) => {
  const stops = await openForKeyboard(page, signUpPath, signUpStops);
  await tabThrough(page, stopsThrough(stops, createAccount));

  await page.keyboard.press("Enter");

  await expectFocusOn(page, emailField);
  await expect(page.getByText(emailRequired, { exact: true })).toBeVisible();

  await page.keyboard.type(newAddress());
  await page.keyboard.press("Enter");

  await expectFocusOn(page, passwordField);
  await expect(page.getByText(passwordRequired, { exact: true })).toBeVisible();
});

test("Enter in the empty forgot-password field shows a new alert each time", async ({ page }) => {
  const sent = requestsTo(page, forgotPasswordRoute);
  const stops = await openForKeyboard(page, forgotPasswordPath, forgotPasswordStops);
  const alert = page.getByRole("main").getByRole("alert");
  await tabThrough(page, stopsThrough(stops, emailField));

  await page.keyboard.press("Enter");

  await expect(alert).toHaveText(emailRequired);
  await expectFocusOn(page, emailField);
  const firstAlert = await alert.elementHandle();

  await page.keyboard.press("Enter");

  await expect.poll(() => firstAlert.evaluate((node) => node.isConnected)).toBe(false);
  await expect(alert).toHaveText(emailRequired);
  await expectFocusOn(page, emailField);
  expect(sent).toEqual([]);

  await page.keyboard.type(newAddress());
  await page.keyboard.press("Enter");

  await expectFocusOn(page, inboxTitle);
  expect(sent).toEqual(["POST"]);
});

test("Tab never stops on a title", async ({ page }) => {
  const stops = await openForKeyboard(page, forgotPasswordPath, forgotPasswordStops);
  await tabThrough(page, stopsThrough(stops, emailField));
  await page.keyboard.type(newAddress());
  await page.keyboard.press("Enter");
  await expectFocusOn(page, inboxTitle);

  await page.keyboard.press("Tab");

  await expectFocusOn(page, sendAgain);

  await page.keyboard.press("Shift+Tab");

  await expectFocusOn(page, languageSelect);

  await page.keyboard.press("Tab");

  await expectFocusOn(page, sendAgain);
});

test("Tab reaches the header items in their order", async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  const reachesLinks = await tabReachesLinks(page);
  await openSettled(page, startPath, headerStops);

  await tabThrough(page, reachableStops(headerStops, reachesLinks));

  await signIn(page, address, testPassword);
  await openSettled(page, startPath, signedInHeaderStops);

  await tabThrough(page, reachableStops(signedInHeaderStops, reachesLinks));
});

test("a signed-in user reaches a footer link by Tab, and Enter opens the document in the same tab", async ({
  page,
}) => {
  const address = await makeVerifiedAccount(page);
  await signIn(page, address, testPassword);
  const reachesLinks = await tabReachesLinks(page);
  await openSettled(page, accountPath, accountStops);
  await expect(page.getByRole("main").getByText(address, { exact: true })).toBeVisible();
  await expect(
    wayInGroup(page, "password").getByRole(removePassword.role, { name: removePassword.name }),
  ).toBeVisible();
  const pageLoad = await page.evaluate(() => performance.timeOrigin);

  await tabThrough(page, reachableStops(stopsThrough(accountStops, termsLink), reachesLinks));
  await focusWhereTabSkipsLinks(page, termsLink, reachesLinks);

  await expectFocusOn(page, termsLink);

  await page.keyboard.press("Enter");

  await expect(page).toHaveURL(termsPath);
  await expectFocusOn(page, termsTitle);
  await expect(page.getByRole("banner").getByRole("button", { name: "Sign out", exact: true })).toBeVisible();
  expect(page.context().pages()).toHaveLength(1);
  expect(await page.evaluate(() => performance.timeOrigin)).toBe(pageLoad);
});
