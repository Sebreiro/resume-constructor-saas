import type { Page } from "@playwright/test";
import {
  appOrigin,
  continueWithGoogleAs,
  googleResultTexts,
  makeVerifiedAccount,
  newAddress,
  sessionStateOf,
  submitSignInForm,
  testPassword,
} from "./account.ts";
import { expect, test } from "./fixtures.ts";

const signInPath = "/sign-in";
const accountPath = "/account";
const signInWithReturn = "/sign-in?returnTo=%2Faccount";

const signInTitle = "Sign in";
const accountTitle = "Your account";
const wrongCredentials = "The e-mail address or the password is wrong. Check both and try again.";

/**
 * How many pictures the browser draws before a test reads a page that should show no result. The page notice writes
 * its text after the second picture, so after the third one a text that was going to be written is on the page.
 */
const framesToWait = 3;

/**
 * Sees that the page is the sign-in page at an address, which holds no `google` value, and finds one result text.
 *
 * @param page - The page of the test.
 * @param text - The result text the page shows.
 * @param path - The path of the page with its search values.
 * @returns The element that holds the text.
 */
const expectResult = async (page: Page, text: string, path: string = signInPath) => {
  const message = page.getByRole("main").getByText(text, { exact: true });

  await expect(message).toBeVisible();
  await expect(page).toHaveURL(`${appOrigin()}${path}`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(signInTitle);
  return message;
};

/**
 * Makes an account with a password and a verified address, and then a trip to Google from the sign-in page with the
 * address of that account, which the provider calls verified. The app refuses the trip, because the Google account
 * is not connected to the account. The trip is the shared step `continueWithGoogleAs`, which presses the button of
 * the page and answers the page of the stand-in to its end with `passStandIn`.
 *
 * @param page - The page of the test.
 * @returns The e-mail address of the account; its password is the test password.
 */
const refuseExistingAccount = async (page: Page): Promise<string> => {
  const address = await makeVerifiedAccount(page);
  expect(await sessionStateOf(page)).toBe("SignedOut");
  await page.goto(signInPath);

  await continueWithGoogleAs(page, { email: address, verified: true });

  return address;
};

/**
 * Waits until the browser has drawn the page a few times, so the page notice has written what it was going to
 * write.
 *
 * @param page - The page of the test.
 */
const waitForFrames = async (page: Page): Promise<void> => {
  await page.evaluate(async (frames) => {
    for (let frame = 0; frame < frames; frame += 1) {
      await new Promise((resolve) => {
        requestAnimationFrame(resolve);
      });
    }
  }, framesToWait);
};

test("a Google sign-in with the address of an existing account does not open it", async ({ page }) => {
  await refuseExistingAccount(page);

  const message = await expectResult(page, googleResultTexts.accountExists);
  await expect(message).toHaveRole("alert");
  expect(await sessionStateOf(page)).toBe("SignedOut");

  await page.goto(accountPath);

  await expect(page).toHaveURL(`${appOrigin()}${signInWithReturn}`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(signInTitle);
  expect(await sessionStateOf(page)).toBe("SignedOut");
});

test("after that refusal the password still opens the account", async ({ page }) => {
  const address = await refuseExistingAccount(page);
  await expectResult(page, googleResultTexts.accountExists);

  await submitSignInForm(page, address, testPassword);

  await expect(page).toHaveURL(`${appOrigin()}${accountPath}`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(accountTitle);
  await expect(page.getByRole("main").getByText(address, { exact: true })).toBeVisible();
  expect(await sessionStateOf(page)).toBe("SignedIn");
});

test("a Google account whose address Google does not verify makes no account", async ({ page }) => {
  const address = newAddress();
  await page.goto(signInPath);

  await continueWithGoogleAs(page, { email: address, verified: false });

  const message = await expectResult(page, googleResultTexts.emailNotVerified);
  await expect(message).toHaveRole("alert");
  expect(await sessionStateOf(page)).toBe("SignedOut");

  await submitSignInForm(page, address, testPassword);

  await expect(page.getByRole("main").getByText(wrongCredentials, { exact: true })).toBeVisible();
  await expect(message).toBeVisible();
  expect(await sessionStateOf(page)).toBe("SignedOut");
});

test("a cancel at the provider shows the cancelled notice", async ({ page }) => {
  await page.goto(signInPath);

  await continueWithGoogleAs(page, { email: newAddress(), action: "cancel" });

  const message = await expectResult(page, googleResultTexts.cancelled);
  await expect(message).toHaveRole("status");
  await expect(page.getByRole("main").getByRole("alert")).toHaveCount(0);
  expect(await sessionStateOf(page)).toBe("SignedOut");
});

test("a reload does not show the result again", async ({ page }) => {
  await page.goto(signInPath);
  await continueWithGoogleAs(page, { email: newAddress(), action: "cancel" });
  await expectResult(page, googleResultTexts.cancelled);

  await page.reload();

  await expect(page.getByRole("heading", { level: 1 })).toHaveText(signInTitle);
  await expect(page.getByLabel("E-mail address", { exact: true })).toBeEditable();
  await waitForFrames(page);
  expect(page.url()).toBe(`${appOrigin()}${signInPath}`);
  await expect(page.getByText(googleResultTexts.cancelled, { exact: true })).toHaveCount(0);
  await expect(page.getByRole("main").getByRole("alert")).toHaveCount(0);
});

test("the return address survives a refused trip", async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  await page.goto(accountPath);
  await expect(page).toHaveURL(`${appOrigin()}${signInWithReturn}`);

  await continueWithGoogleAs(page, { email: address, verified: true });

  await expectResult(page, googleResultTexts.accountExists, signInWithReturn);

  await submitSignInForm(page, address, testPassword);

  await expect(page).toHaveURL(`${appOrigin()}${accountPath}`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(accountTitle);
  await expect(page.getByRole("main").getByText(address, { exact: true })).toBeVisible();
});
