import type { Page } from "@playwright/test";
import { appOrigin, continueWithGoogle, standInPage } from "./account.ts";
import { expect, test } from "./fixtures.ts";

const startRoute = "/api/account/google/start";
const signInWithReturn = "/sign-in?returnTo=%2Faccount";
const signUpPath = "/sign-up";

const consent = "I accept the Terms of Service and the Privacy Policy. Both open in a new tab.";

/**
 * Presses "Continue with Google" on the page of the app the test opened, and waits for the page of the stand-in.
 *
 * @param page - The page of the test.
 * @returns The body of the start request the app sent.
 */
const pressContinueWithGoogle = async (page: Page): Promise<unknown> => {
  const start = page.waitForRequest((request) => new URL(request.url()).pathname === startRoute);

  await page.getByRole("main").getByRole("button", { name: continueWithGoogle, exact: true }).click();

  const body: unknown = (await start).postDataJSON();
  await expect(page.getByRole("heading", { level: 1, name: standInPage.title, exact: true })).toBeVisible();
  return body;
};

/**
 * Sees that the page is the page of the stand-in, under the app's own origin, with the form a later step answers:
 * the address field, the box of the verified address, ticked, the subject field and the two buttons.
 *
 * @param page - The page of the test.
 */
const expectStandInPage = async (page: Page): Promise<void> => {
  const address = new URL(page.url());

  expect(address.origin).toBe(appOrigin());
  expect(address.pathname.startsWith(standInPage.pathStart)).toBe(true);
  await expect(page.getByLabel(standInPage.email, { exact: true })).toBeEditable();
  await expect(page.getByRole("checkbox", { name: standInPage.verified, exact: true })).toBeChecked();
  await expect(page.getByLabel(standInPage.subject, { exact: true })).toBeEditable();
  await expect(page.getByRole("button", { name: standInPage.continue, exact: true })).toBeVisible();
  await expect(page.getByRole("button", { name: standInPage.cancel, exact: true })).toBeVisible();
};

test("on the sign-in page, the button opens the page of the stand-in under the app's own origin", async ({
  page,
  foreignRequests,
}) => {
  await page.goto(signInWithReturn);

  const sent = await pressContinueWithGoogle(page);

  expect(sent).toEqual({ purpose: "SignIn", returnTo: "/account" });
  await expectStandInPage(page);
  expect(foreignRequests).toEqual([]);
});

test("Back from the page of the stand-in shows the sign-in page at rest, and a second press works", async ({
  page,
  foreignRequests,
}) => {
  await page.goto(signInWithReturn);
  await pressContinueWithGoogle(page);

  await page.goBack();

  const main = page.getByRole("main");
  await expect(main.getByRole("heading", { level: 1, name: "Sign in", exact: true })).toBeVisible();
  await expect(main.getByRole("button", { name: continueWithGoogle, exact: true })).toHaveAttribute(
    "aria-disabled",
    "false",
  );
  await expect(main.getByRole("status").filter({ hasText: /./u })).toHaveCount(0);
  await expect(main.getByRole("alert")).toHaveCount(0);
  expect(new URL(page.url()).pathname).toBe("/sign-in");
  expect(await pressContinueWithGoogle(page)).toEqual({ purpose: "SignIn", returnTo: "/account" });
  await expectStandInPage(page);
  expect(foreignRequests).toEqual([]);
});

test("on the sign-up page, the button opens the page of the stand-in with the consent box not ticked", async ({
  page,
  foreignRequests,
}) => {
  await page.goto(signUpPath);
  await expect(page.getByRole("checkbox", { name: consent, exact: true })).not.toBeChecked();

  const sent = await pressContinueWithGoogle(page);

  expect(sent).toEqual({ purpose: "SignIn" });
  await expectStandInPage(page);
  expect(foreignRequests).toEqual([]);
});
