import type { Page } from "@playwright/test";
import { focusedStop, mailSubjects, newAddress, requestsTo, tabReachesLinks, testPassword } from "./account.ts";
import type { FocusStop } from "./account.ts";
import { waitForMail } from "./caught-mail.ts";
import { expect, test } from "./fixtures.ts";

const signUpPath = "/sign-up";
const forgotPasswordPath = "/forgot-password";
const forgotPasswordRoute = "/api/account/forgot-password";

const emailRequired = "Enter your e-mail address.";
const passwordRequired = "Enter a password.";

const languageSelect: FocusStop = { landmark: "banner", role: "combobox", name: "Language" };

const headerStops: readonly FocusStop[] = [
  { landmark: "banner", role: "link", name: "Resume Constructor" },
  { landmark: "banner", role: "link", name: "Sign in" },
  { landmark: "banner", role: "link", name: "Sign up" },
  languageSelect,
];

const footerStops: readonly FocusStop[] = [
  { landmark: "contentinfo", role: "link", name: "Terms of Service" },
  { landmark: "contentinfo", role: "link", name: "Privacy Policy" },
];

const emailField: FocusStop = { landmark: "main", role: "textbox", name: "E-mail address" };
const passwordField: FocusStop = { landmark: "main", role: "textbox", name: "Password" };
const consentBox: FocusStop = {
  landmark: "main",
  role: "checkbox",
  name: "I accept the Terms of Service and the Privacy Policy. Both open in a new tab.",
};
const createAccount: FocusStop = { landmark: "main", role: "button", name: "Create account" };
const sendAgain: FocusStop = { landmark: "main", role: "button", name: "Send the e-mail again" };
const inboxTitle: FocusStop = { landmark: "main", role: "heading", name: "Check your inbox" };

const signUpStops: readonly FocusStop[] = [
  ...headerStops,
  emailField,
  passwordField,
  { landmark: "main", role: "checkbox", name: "Show password" },
  consentBox,
  { landmark: "main", role: "link", name: "Terms of Service" },
  { landmark: "main", role: "link", name: "Privacy Policy" },
  createAccount,
  { landmark: "main", role: "link", name: "Sign in" },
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
 * Opens a page of the app for a keyboard test and waits for the account links of the header, which come with the
 * session answer, so the tab order is settled before the first key.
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
  await page.goto(path);
  await expect(page.getByRole("banner").getByRole("navigation").getByRole("link")).toHaveCount(2);
  return reachesLinks ? stops : stops.filter(({ role }) => role !== "link");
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
