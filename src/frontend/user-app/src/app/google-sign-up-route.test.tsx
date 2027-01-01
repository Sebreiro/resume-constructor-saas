import { createMemoryHistory } from "@tanstack/react-router";
import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { applyAccountMock, mockPendingSignUpAddress, resetMockScenarios, sentAccountRequests } from "@/api";
import type { AccountMock } from "@/api";
import { App } from "./app";
import { queryClient } from "./query-client";
import { router } from "./router";

const consentPath = "/sign-up/google";

const consentTitle = "Sign up with Google";

const accountTitle = "Your account";

const termsTitle = "Terms of Service";

const consentLabel = "I accept the Terms of Service and the Privacy Policy. Both open in a new tab.";

/**
 * The address of the `signed-in` session mock: the address the account page shows after a sign-up.
 */
const sessionAddress = "ada@example.test";

const main = page.getByRole("main");

const banner = page.getByRole("banner");

const titleNamed = (name: string) => main.getByRole("heading", { level: 1, name, exact: true });

/**
 * Opens the app on the consent page, as the load after the trip to Google does. The app's query client and router
 * are the only ones, so the cache is emptied and the router gets a history of its own before the app is mounted.
 *
 * @param mock - The state of the account API.
 * @param earlier - The entries of the history before the consent page.
 * @returns A promise that settles when the router has loaded the address.
 */
const openConsentPage = async (mock: AccountMock, ...earlier: readonly string[]): Promise<void> => {
  queryClient.clear();
  await applyAccountMock(mock);
  const history = createMemoryHistory({ initialEntries: [...earlier, consentPath] });
  router.update({ ...router.options, history });
  await render(<App />);
  await router.load();
};

/**
 * Goes back in the history and expects the page the test opened before the consent page, with nothing before it:
 * the move away from the consent page replaced its entry.
 *
 * @returns A promise that settles when the earlier page is on the screen.
 */
const expectBackToLeaveThePage = async (): Promise<void> => {
  router.history.back();

  await expect.element(titleNamed(termsTitle)).toBeVisible();
  expect(router.history.canGoBack()).toBe(false);
};

test("a visitor sees the consent page before the session answer is there", async () => {
  await openConsentPage({ session: "loading", pendingSignUp: "pending" });

  await expect.element(titleNamed(consentTitle)).toBeVisible();
  await expect.element(main.getByText(mockPendingSignUpAddress, { exact: true })).toBeVisible();
  await expect.element(main.getByRole("checkbox", { name: consentLabel, exact: true })).not.toBeChecked();
  expect(router.state.location.pathname).toBe(consentPath);

  resetMockScenarios();

  await expect.element(banner.getByRole("navigation")).toBeVisible();
  await expect.element(titleNamed(consentTitle)).toBeVisible();
  expect(router.state.location.pathname).toBe(consentPath);
});

test("the header of the consent page shows the visitor's links", async () => {
  await openConsentPage({ session: "signed-out", pendingSignUp: "pending" });
  await expect.element(banner.getByRole("navigation")).toBeVisible();

  const links = [...banner.getByRole("navigation").element().querySelectorAll("a")];

  expect(links.map((link) => link.textContent)).toEqual(["Sign in", "Sign up"]);
  expect(links.map((link) => link.getAttribute("href"))).toEqual(["/sign-in", "/sign-up"]);
});

test("a signed-in user who opens the consent page is sent to /account, and Back does not return to it", async () => {
  await openConsentPage({ session: "signed-in" }, "/terms");

  await expect.element(main.getByText(sessionAddress, { exact: true })).toBeVisible();
  expect(router.state.location.pathname).toBe("/account");
  expect(sentAccountRequests()).toEqual([]);

  await expectBackToLeaveThePage();
});

test("after the sign-up the app is on /account with focus on its title, and Back does not return", async () => {
  await openConsentPage({ session: "signed-out", pendingSignUp: "pending" }, "/terms");

  await main.getByRole("checkbox", { name: consentLabel, exact: true }).click();
  await userEvent.keyboard("{Enter}");

  await expect.element(titleNamed(accountTitle)).toHaveFocus();
  await expect.element(main.getByText(sessionAddress, { exact: true })).toBeVisible();
  expect(router.state.location.pathname).toBe("/account");
  expect(sentAccountRequests().map(({ operation }) => operation)).toEqual(["googleSignUp"]);
  expect(main.element().textContent).not.toContain(consentTitle);

  await expectBackToLeaveThePage();
});

test("the consent page with no pending sign-up shows the way back, and its link opens the sign-up page", async () => {
  await openConsentPage({ session: "signed-out", pendingSignUp: "none" });

  await main.getByRole("link", { name: "Back to sign up", exact: true }).click();

  await expect.element(titleNamed("Create your account")).toHaveFocus();
  expect(router.state.location.pathname).toBe("/sign-up");
});
