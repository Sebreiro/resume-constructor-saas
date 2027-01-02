import { createMemoryHistory } from "@tanstack/react-router";
import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { cleanup, render } from "vitest-browser-react";
import { App } from "./app";
import { queryClient } from "./query-client";
import { router } from "./router";

const termsTitle = "Terms of Service";

/**
 * How many times a test presses Tab: more than the stops of a page, so focus goes round at least once.
 */
const tabPresses = 14;

/**
 * Opens the app at an address with an empty query cache. The app's router is the only one, so it gets a new
 * history before the app is mounted and is told to load it. Every mount of the app starts the focus rule anew, so
 * each test begins as a first load: no key and no pointer was pressed yet.
 *
 * @param address - The address the app opens.
 * @returns The `main` landmark of the page.
 */
const openApp = async (address: string) => {
  queryClient.clear();
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: [address] }) });
  const main = (await render(<App />)).getByRole("main");
  await router.load();

  return main;
};

const titleOf = (name: string) => page.getByRole("heading", { level: 1, name, exact: true });

/**
 * Tells whether no element of the page has keyboard focus, as on a page that was just loaded.
 *
 * @returns `true` when the active element is the body of the page.
 */
const focusIsOnBody = (): boolean => document.activeElement === document.body;

/**
 * Moves the app to the terms page from code, and expects the page with no focus moved.
 *
 * @returns A promise that settles when the page was checked.
 */
const expectMoveWithoutFocus = async (): Promise<void> => {
  await router.navigate({ to: "/terms" });

  await expect.element(titleOf(termsTitle)).toBeVisible();
  expect(focusIsOnBody()).toBe(true);
};

test("after a press on a link to another page, the title of the new page has focus", async () => {
  await openApp("/");

  await page.getByRole("contentinfo").getByRole("link", { name: termsTitle, exact: true }).click();

  await expect.element(titleOf(termsTitle)).toHaveFocus();
  expect(router.state.location.pathname).toBe("/terms");
});

test.for([
  { name: "no return address", address: "/sign-in" },
  { name: "a return address that is no page of the app", address: "/sign-in?returnTo=%2F%2Fhost.example" },
])("after sign-in with $name the title of the list of the resumes has focus", async ({ address }) => {
  const main = await openApp(address);

  await main.getByRole("textbox", { name: "E-mail address" }).fill("ada@example.test");
  await main.getByLabelText("Password", { exact: true }).fill("the password of Ada");
  await userEvent.keyboard("{Enter}");

  await expect.element(titleOf("Your resumes")).toHaveFocus();
  expect(router.state.location.href).toBe("/resumes");
});

test("a first load moves no focus", async () => {
  await openApp("/terms");

  await expect.element(titleOf(termsTitle)).toBeVisible();
  await expect.poll(() => router.state.status).toBe("idle");
  expect(focusIsOnBody()).toBe(true);
});

test("a first load that redirects moves no focus", async () => {
  await openApp("/account");

  await expect.element(titleOf("Sign in")).toBeVisible();
  await expect.poll(() => router.state.status).toBe("idle");
  expect(router.state.location.pathname).toBe("/sign-in");
  expect(focusIsOnBody()).toBe(true);
});

test("a move the user did not start moves no focus", async () => {
  await openApp("/");

  await expectMoveWithoutFocus();
});

test("a move that keeps the path moves no focus", async () => {
  await openApp("/");
  await userEvent.keyboard("{Shift}");
  await router.navigate({ to: "/terms" });
  await expect.element(titleOf(termsTitle)).toHaveFocus();
  titleOf(termsTitle).element().blur();

  await router.navigate({ to: "/terms", hash: "part" });

  expect(router.state.location.hash).toBe("part");
  expect(focusIsOnBody()).toBe(true);
});

test("Tab never stops on the title, also after a move put focus on it", async () => {
  await openApp("/sign-in");
  const stops: (string | undefined)[] = [];

  for (let press = 0; press < tabPresses; press += 1) {
    await userEvent.tab();
    stops.push(document.activeElement?.tagName);
  }
  await page.getByRole("contentinfo").getByRole("link", { name: termsTitle, exact: true }).click();
  await expect.element(titleOf(termsTitle)).toHaveFocus();
  await userEvent.tab();

  expect(stops).not.toContain("H1");
  expect(stops).toContain("INPUT");
  expect(document.activeElement?.tagName).not.toBe("H1");
  expect(titleOf(termsTitle).element().tabIndex).toBe(-1);
});

test("the rule ends with the app: a press before a new mount of the app does not count", async () => {
  await openApp("/");
  await userEvent.keyboard("{Shift}");
  await cleanup();
  await openApp("/");

  await expectMoveWithoutFocus();
});
