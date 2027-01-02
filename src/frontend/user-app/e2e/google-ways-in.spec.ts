import type { Locator, Page } from "@playwright/test";
import {
  addPassword,
  appOrigin,
  connectGoogle,
  connectResultTexts,
  continueWithGoogleAs,
  expectAccountPage,
  expectResumesPage,
  goToAccount,
  googleSignUpPage,
  makeVerifiedAccount,
  newAddress,
  requestsTo,
  sendSignInForm,
  sessionStateOf,
  signIn,
  signOut,
  signUpWithGoogle,
  testPassword,
  wayInGroup,
  waysInHeading,
  waysInSection,
} from "./account.ts";
import { expect, openGuardedContext, test } from "./fixtures.ts";

const removePasswordRoute = "/api/account/remove-password";
const unlinkRoute = "/api/account/google/unlink";

const signInPath = "/sign-in";
const accountPath = "/account";
const signInFromAccountPath = "/sign-in?returnTo=%2Faccount";

/**
 * The longest the test of the other browser waits for the backend to end that browser's session. The backend of a
 * run looks once a second whether the ways into an account changed since a cookie was written, so the first
 * request after that second meets the check.
 */
const otherBrowserTimeoutMs = 10_000;

/**
 * The button that removes a way in and the sentence under it while that way is the last one, for each row.
 */
const lastWayIn = {
  password: { button: waysInSection.removePassword, sentence: waysInSection.passwordOnly },
  google: { button: waysInSection.disconnectGoogle, sentence: waysInSection.googleOnly },
} as const;

/**
 * The text of the server's refusal to remove the last way in.
 */
const lastWayInRefusal = "This is your only way to sign in, so it cannot be removed. Add another way first.";

const wrongCredentials = "The e-mail address or the password is wrong. Check both and try again.";

/**
 * The password a test adds to an account that came through Google. It passes the password rules of the backend and
 * is not the password of the accounts the other steps make.
 */
const addedPassword = "a second way in, added later";

/**
 * Sees the Password row of an account with no password: "Not set", the empty field of the add-password form and
 * its button, and no "Remove password".
 *
 * @param page - A page that shows the account page.
 */
const expectNoPassword = async (page: Page): Promise<void> => {
  const group = wayInGroup(page, "password");

  await expect(group.getByText(waysInSection.passwordNotSet, { exact: true })).toBeVisible();
  await expect(group.getByLabel(waysInSection.newPassword, { exact: true })).toHaveValue("");
  await expect(group.getByRole("button", { name: waysInSection.addPassword, exact: true })).toBeVisible();
  await expect(group.getByRole("button", { name: waysInSection.removePassword, exact: true })).toHaveCount(0);
};

/**
 * Finds the one button of the Google row by its name.
 *
 * @param page - A page that shows the account page.
 * @param name - The name of the button: "Connect Google" or "Disconnect Google".
 * @returns The button inside the group of the row.
 */
const googleButton = (page: Page, name: string): Locator =>
  wayInGroup(page, "google").getByRole("button", { name, exact: true });

/**
 * Sees a row whose way in is the last one of the account: its button is unavailable, it is described by the
 * sentence that says what to do first, and that sentence is on the page.
 *
 * @param page - A page that shows the account page.
 * @param row - The row of the last way in.
 */
const expectLastWayIn = async (page: Page, row: keyof typeof lastWayIn): Promise<void> => {
  const group = wayInGroup(page, row);
  const { button, sentence } = lastWayIn[row];
  const control = group.getByRole("button", { name: button, exact: true });

  await expect(control).toHaveAttribute("aria-disabled", "true");
  await expect(control).toHaveAccessibleDescription(sentence);
  await expect(group.getByText(sentence, { exact: true })).toBeVisible();
};

/**
 * Sees that the browser is signed in: the header shows the items of a signed-in user, and the backend answers the
 * session of the browser as signed in.
 *
 * @param page - A page of the app.
 * @param when - When the test looks, for the message of a failure.
 */
const expectSignedIn = async (page: Page, when: string): Promise<void> => {
  const header = page.getByRole("banner");

  await expect(header.getByRole("link", { name: "Account", exact: true }), `the header ${when}`).toBeVisible();
  await expect(header.getByRole("button", { name: "Sign out", exact: true }), `the header ${when}`).toBeVisible();
  expect(await sessionStateOf(page), `the session ${when}`).toBe("SignedIn");
};

test("after a Google sign-up the account has Google and no password", async ({ page }) => {
  const address = newAddress();
  await signUpWithGoogle(page, address);
  await goToAccount(page, address);

  await expect(waysInHeading(page)).toBeVisible();
  await expectNoPassword(page);
  await expect(wayInGroup(page, "google").getByText(waysInSection.googleConnected, { exact: true })).toBeVisible();
});

test("a Google account adds a password and signs in with it", async ({ page }) => {
  const address = newAddress();
  const group = wayInGroup(page, "password");
  await signUpWithGoogle(page, address);
  await goToAccount(page, address);
  await expectNoPassword(page);

  await group.getByLabel(waysInSection.newPassword, { exact: true }).fill(addedPassword);
  await page.keyboard.press("Enter");

  await expect(group.getByText(waysInSection.passwordSet, { exact: true })).toBeVisible();
  await expect(group.getByRole("status")).toHaveText(waysInSection.passwordAdded);
  await expect(waysInHeading(page)).toBeFocused();
  await expect(group.getByRole("button", { name: waysInSection.removePassword, exact: true })).toBeVisible();

  await signOut(page);
  await signIn(page, address, addedPassword);
  await goToAccount(page, address);

  await expect(group.getByText(waysInSection.passwordSet, { exact: true })).toBeVisible();

  await page.reload();

  await expectAccountPage(page, address);
  await expect(group.getByText(waysInSection.passwordSet, { exact: true })).toBeVisible();
  await expect(wayInGroup(page, "google").getByText(waysInSection.googleConnected, { exact: true })).toBeVisible();
});

test("an added password can be removed again while Google is connected", async ({ page }) => {
  const address = newAddress();
  const group = wayInGroup(page, "password");
  const remove = group.getByRole("button", { name: waysInSection.removePassword, exact: true });
  await signUpWithGoogle(page, address);
  await goToAccount(page, address);
  await addPassword(page, addedPassword);
  await expect(remove).toHaveAttribute("aria-disabled", "false");

  await remove.click();

  await expect(group.getByRole("status")).toHaveText(waysInSection.passwordRemoved);
  await expectNoPassword(page);
  await expect(waysInHeading(page)).toBeFocused();

  await page.reload();

  await expectAccountPage(page, address);
  await expectNoPassword(page);
  await expect(wayInGroup(page, "google").getByText(waysInSection.googleConnected, { exact: true })).toBeVisible();

  await signOut(page);
  await sendSignInForm(page, address, addedPassword);

  await expect(page.getByRole("main").getByRole("alert")).toHaveText(wrongCredentials);
  expect(await sessionStateOf(page)).toBe("SignedOut");
});

test("a password account cannot remove its only way in", async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  await signIn(page, address, testPassword);
  await goToAccount(page, address);
  const group = wayInGroup(page, "password");
  const remove = group.getByRole("button", { name: waysInSection.removePassword, exact: true });
  const removals = requestsTo(page, removePasswordRoute);

  await expect(group.getByText(waysInSection.passwordSet, { exact: true })).toBeVisible();
  await expect(remove).toHaveAttribute("aria-disabled", "true");
  await expect(remove).toHaveAccessibleDescription(waysInSection.passwordOnly);
  await expect(group.getByText(waysInSection.passwordOnly, { exact: true })).toBeVisible();
  await expect(wayInGroup(page, "google").getByText(waysInSection.googleNotConnected, { exact: true })).toBeVisible();

  await remove.focus();
  await expect(remove).toBeFocused();
  await page.keyboard.press("Enter");
  await remove.click({ force: true });

  expect(await sessionStateOf(page)).toBe("SignedIn");
  expect(removals).toEqual([]);
  await expect(group.getByText(waysInSection.passwordSet, { exact: true })).toBeVisible();
  await expect(group.getByRole("status")).toHaveText("");

  await signOut(page);
  await signIn(page, address, testPassword);
});

test("this browser stays signed in after a change", async ({ page }) => {
  const address = newAddress();
  await signUpWithGoogle(page, address);
  await goToAccount(page, address);
  await expectSignedIn(page, "before a change");

  await addPassword(page, addedPassword);

  await expectSignedIn(page, "after a password was added");

  await wayInGroup(page, "password").getByRole("button", { name: waysInSection.removePassword, exact: true }).click();
  await expectNoPassword(page);

  await expectSignedIn(page, "after the password was removed");

  await page.reload();

  await expectAccountPage(page, address);
  await expectSignedIn(page, "after a reload");
});

test("a password account connects Google and signs in with it", async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  const googleAddress = newAddress();
  const group = wayInGroup(page, "google");
  await signIn(page, address, testPassword);
  await goToAccount(page, address);
  await expect(group.getByText(waysInSection.googleNotConnected, { exact: true })).toBeVisible();

  await connectGoogle(page, { email: googleAddress });

  await expectAccountPage(page, address);
  await expect(group.getByText(waysInSection.googleConnected, { exact: true })).toBeVisible();
  await expect(group.getByRole("status")).toHaveText(connectResultTexts.connected);
  await expect(group.getByRole("alert")).toHaveCount(0);
  await expect(googleButton(page, waysInSection.disconnectGoogle)).toHaveAttribute("aria-disabled", "false");
  await expectSignedIn(page, "after Google was connected");

  await page.reload();

  await expectAccountPage(page, address);
  await expect(group.getByText(waysInSection.googleConnected, { exact: true })).toBeVisible();
  await expect(group.getByRole("status")).toHaveText("");

  await signOut(page);
  await page.goto(signInPath);
  await continueWithGoogleAs(page, { email: googleAddress });

  await expectResumesPage(page);
  await goToAccount(page, address);
  await expect(page.getByRole("main").getByText(googleAddress, { exact: true })).toHaveCount(0);
  expect(await sessionStateOf(page)).toBe("SignedIn");
});

test("with both ways, removing the password leaves Google as the last way in", async ({ page }) => {
  const address = newAddress();
  const disconnect = googleButton(page, waysInSection.disconnectGoogle);
  await signUpWithGoogle(page, address);
  await goToAccount(page, address);
  await addPassword(page, addedPassword);
  await expect(disconnect).toHaveAttribute("aria-disabled", "false");
  const unlinks = requestsTo(page, unlinkRoute);

  await wayInGroup(page, "password").getByRole("button", { name: waysInSection.removePassword, exact: true }).click();

  await expectNoPassword(page);
  await expectLastWayIn(page, "google");

  await disconnect.focus();
  await expect(disconnect).toBeFocused();
  await page.keyboard.press("Enter");
  await disconnect.click({ force: true });

  expect(await sessionStateOf(page)).toBe("SignedIn");
  expect(unlinks).toEqual([]);
  await expect(wayInGroup(page, "google").getByText(waysInSection.googleConnected, { exact: true })).toBeVisible();

  await page.reload();

  await expectAccountPage(page, address);
  await expectNoPassword(page);
  await expectLastWayIn(page, "google");
  await expect(wayInGroup(page, "google").getByText(waysInSection.googleConnected, { exact: true })).toBeVisible();
  expect(unlinks).toEqual([]);
});

test("with both ways, disconnecting Google leaves the password as the last way in", async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  const googleAddress = newAddress();
  const group = wayInGroup(page, "google");
  await signIn(page, address, testPassword);
  await goToAccount(page, address);
  await connectGoogle(page, { email: googleAddress });
  await expect(group.getByText(waysInSection.googleConnected, { exact: true })).toBeVisible();

  await googleButton(page, waysInSection.disconnectGoogle).click();

  await expect(group.getByText(waysInSection.googleNotConnected, { exact: true })).toBeVisible();
  await expect(group.getByRole("status")).toHaveText(waysInSection.googleDisconnected);
  await expect(waysInHeading(page)).toBeFocused();
  await expect(googleButton(page, waysInSection.connectGoogle)).toHaveAttribute("aria-disabled", "false");
  await expectLastWayIn(page, "password");
  await expectSignedIn(page, "after Google was disconnected");

  await page.reload();

  await expectAccountPage(page, address);
  await expect(group.getByText(waysInSection.googleNotConnected, { exact: true })).toBeVisible();
  await expect(group.getByRole("status")).toHaveText("");
  await expectLastWayIn(page, "password");

  await signOut(page);
  await page.goto(signInPath);
  await continueWithGoogleAs(page, { email: googleAddress });

  await expect(page).toHaveURL(`${appOrigin()}${googleSignUpPage.path}`);
  await expect(page.getByRole("main").getByText(address, { exact: true })).toHaveCount(0);
  expect(await sessionStateOf(page)).toBe("SignedOut");

  await signIn(page, address, testPassword);
});

/**
 * Both tabs belong to one browser, so they share its session and a change in one leaves the other signed in. The
 * first tab learns of the change only from the answer to its own next request.
 */
test("no row keeps a message that a change in another tab made untrue", async ({ page }) => {
  const address = newAddress();
  const password = wayInGroup(page, "password");
  const google = wayInGroup(page, "google");
  await signUpWithGoogle(page, address);
  await goToAccount(page, address);
  await addPassword(page, addedPassword);
  await expect(password.getByRole("status")).toHaveText(waysInSection.passwordAdded);
  const otherTab = await page.context().newPage();
  await otherTab.goto(accountPath);
  await wayInGroup(otherTab, "password")
    .getByRole("button", { name: waysInSection.removePassword, exact: true })
    .click();
  await expectNoPassword(otherTab);

  await googleButton(page, waysInSection.disconnectGoogle).click();

  await expect(google.getByRole("alert")).toHaveText(lastWayInRefusal);
  await expectNoPassword(page);
  await expect(password.getByRole("status")).toHaveText("");

  await addPassword(page, addedPassword);

  await expect(password.getByRole("status")).toHaveText(waysInSection.passwordAdded);
  await expect(googleButton(page, waysInSection.disconnectGoogle)).toHaveAttribute("aria-disabled", "false");
  await expect(google.getByRole("alert")).toHaveCount(0);
});

test("a Google account of another account cannot be connected", async ({ page }) => {
  const googleAddress = newAddress();
  const group = wayInGroup(page, "google");
  await signUpWithGoogle(page, googleAddress);
  await signOut(page);
  const address = await makeVerifiedAccount(page);
  await signIn(page, address, testPassword);
  await goToAccount(page, address);

  await connectGoogle(page, { email: googleAddress });

  await expectAccountPage(page, address);
  await expect(group.getByRole("alert")).toHaveText(connectResultTexts.googleInUse);
  await expect(group.getByText(waysInSection.googleNotConnected, { exact: true })).toBeVisible();
  await expect(googleButton(page, waysInSection.connectGoogle)).toHaveAttribute("aria-disabled", "false");
  await expectLastWayIn(page, "password");
  await expectSignedIn(page, "after the refused connect");

  await page.reload();

  await expectAccountPage(page, address);
  await expect(group.getByText(waysInSection.googleNotConnected, { exact: true })).toBeVisible();
  await expect(group.getByRole("alert")).toHaveCount(0);
});

test("a cancelled connect shows the cancelled notice", async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  const group = wayInGroup(page, "google");
  await signIn(page, address, testPassword);
  await goToAccount(page, address);

  await connectGoogle(page, { email: newAddress(), action: "cancel" });

  await expectAccountPage(page, address);
  await expect(group.getByRole("status")).toHaveText(connectResultTexts.cancelled);
  await expect(group.getByRole("alert")).toHaveCount(0);
  await expect(group.getByText(waysInSection.googleNotConnected, { exact: true })).toBeVisible();
  await expect(googleButton(page, waysInSection.connectGoogle)).toHaveAttribute("aria-disabled", "false");
  await expectSignedIn(page, "after the cancelled connect");
});

/**
 * The other browser signs in and then stays idle until the first browser shows the result of its change: its page
 * makes no move and the test sends nothing through it. A request of it that met a stamp check before the change
 * would write its cookie anew and put its next check off.
 */
test("the other browser is signed out after a change", async ({ page, browser }) => {
  const address = newAddress();
  await signUpWithGoogle(page, address);
  await goToAccount(page, address);
  await addPassword(page, addedPassword);
  const second = await openGuardedContext(browser);
  try {
    const other = await second.newPage();
    await signIn(other, address, addedPassword);

    await googleButton(page, waysInSection.disconnectGoogle).click();

    await expect(wayInGroup(page, "google").getByRole("status")).toHaveText(waysInSection.googleDisconnected);
    await expectSignedIn(page, "in the browser that made the change");
    await expect
      .poll(() => sessionStateOf(other), {
        message: "the session of the other browser",
        timeout: otherBrowserTimeoutMs,
      })
      .toBe("SignedOut");

    await other.goto(accountPath);

    await expect(other).toHaveURL(`${appOrigin()}${signInFromAccountPath}`);
    expect(await second.cookies()).toEqual([]);
  } finally {
    await second.close();
  }
});
