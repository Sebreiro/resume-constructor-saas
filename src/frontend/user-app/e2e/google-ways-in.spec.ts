import type { Page } from "@playwright/test";
import {
  addPassword,
  expectAccountPage,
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
import { expect, test } from "./fixtures.ts";

const removePasswordRoute = "/api/account/remove-password";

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
  await signUpWithGoogle(page, newAddress());

  await expect(waysInHeading(page)).toBeVisible();
  await expectNoPassword(page);
  await expect(wayInGroup(page, "google").getByText(waysInSection.googleConnected, { exact: true })).toBeVisible();
});

test("a Google account adds a password and signs in with it", async ({ page }) => {
  const address = newAddress();
  const group = wayInGroup(page, "password");
  await signUpWithGoogle(page, address);
  await expectNoPassword(page);

  await group.getByLabel(waysInSection.newPassword, { exact: true }).fill(addedPassword);
  await page.keyboard.press("Enter");

  await expect(group.getByText(waysInSection.passwordSet, { exact: true })).toBeVisible();
  await expect(group.getByRole("status")).toHaveText(waysInSection.passwordAdded);
  await expect(waysInHeading(page)).toBeFocused();
  await expect(group.getByRole("button", { name: waysInSection.removePassword, exact: true })).toBeVisible();

  await signOut(page);
  await signIn(page, address, addedPassword);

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
