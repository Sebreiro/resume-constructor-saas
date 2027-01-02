import { createMemoryHistory } from "@tanstack/react-router";
import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { render } from "vitest-browser-react";
import { applyAccountMock, markSessionStale, resetMockScenarios } from "@/api";
import { App } from "./app";
import { queryClient } from "./query-client";
import { router } from "./router";

const signInTitle = "Sign in";
const accountTitle = "Your account";
const resumesTitle = "Your resumes";
const termsTitle = "Terms of Service";
const emailLabel = "E-mail address";
const passwordLabel = "Password";
const submitLabel = "Sign in";

/**
 * What the session route answers in a test of this file.
 */
type Session = "signed-out" | "signed-in" | "loading" | "failed";

/**
 * The address of the `signed-in` session mock.
 */
const mockAddress = "ada@example.test";

/**
 * The English text of each result code: the four the sign-in page shows, and the two only the account page shows.
 */
const resultTexts = {
  connected: "Google is connected. You can now sign in with Google. Your other devices are signed out.",
  "google-in-use":
    "This Google account is already connected to another Resume Constructor account. Disconnect it there first, " +
    "or choose another Google account.",
  "account-exists":
    "An account with the e-mail address of this Google account already exists, and this Google account " +
    "is not connected to it. Sign in with your password, or reset it, and then connect Google on the account page.",
  "email-not-verified":
    "Google does not confirm the e-mail address of this Google account, so it cannot be used here. " +
    "Verify the address at Google, or use an e-mail address and a password.",
  failed: "The sign-in with Google did not work. Try again.",
  cancelled: "The Google sign-in was cancelled. Nothing was changed.",
} as const;

/**
 * The English text of each result code on the account page, where a failed trip has a text of its own.
 */
const accountResultTexts = { ...resultTexts, failed: "Google could not be connected. Try again." } as const;

/**
 * Every text a result code has starts with one of these words, and no other text of the pages does.
 */
const resultTextPattern =
  /The Google sign-in|The sign-in with Google|Google (does|could) not|An account with|Google is c|This Google account/u;

/**
 * How long a test waits before it reads a page that should not have changed, so a text that should not be written
 * would have been written.
 */
const arrivalMs = 150;

/**
 * Opens the app at an address, as a load of the page does, with an empty query cache and a history of its own.
 *
 * @param address - The address the app opens.
 * @param session - What the session route answers; signed out when absent.
 * @param earlier - The entries of the history before the address.
 * @returns The `main` landmark of the page.
 */
const openApp = async (address: string, session: Session = "signed-out", earlier: readonly string[] = []) => {
  queryClient.clear();
  await applyAccountMock({ session });
  const history = createMemoryHistory({ initialEntries: [...earlier, address] });
  router.update({ ...router.options, history });
  await render(<App />);
  await router.load();

  return page.getByRole("main");
};

type Main = Awaited<ReturnType<typeof openApp>>;

/**
 * Reads the address of the entry of the history the app is on: the path with its search values, as the address bar
 * shows it.
 *
 * @returns The address.
 */
const addressNow = (): string => router.history.location.href;

/**
 * Expects the page with a title on the screen.
 *
 * @param name - The text of the title.
 * @returns A promise that settles when the title is visible.
 */
const expectPage = async (name: string): Promise<void> => {
  await expect.element(page.getByRole("heading", { level: 1, name, exact: true })).toBeVisible();
};

const waitForArrival = async (): Promise<void> => {
  await new Promise((resolve) => {
    setTimeout(resolve, arrivalMs);
  });
};

/**
 * Expects a page that shows no result of a trip to Google, after a short wait: no alert, every status element
 * empty, and no text of a result code anywhere on the page. The account page says in a status element that it checks
 * the ways in, so a test waits for its Google row first.
 *
 * @param main - The `main` landmark of the page.
 * @returns A promise that settles when the page was read.
 */
const expectNoResult = async (main: Main): Promise<void> => {
  await waitForArrival();

  expect(main.getByRole("alert").elements()).toHaveLength(0);
  expect(main.element().querySelectorAll("[role='status']:not(:empty)")).toHaveLength(0);
  expect(page.getByText(resultTextPattern).elements()).toHaveLength(0);
};

/**
 * Expects that the page removed the value with a replacing move, in a history that held the terms page before the
 * page: the history still holds two entries, "Back" leaves the page for the terms page, which is the first entry,
 * and "Forward" shows the page again at its address without the value and with no result.
 *
 * @param main - The `main` landmark of the page.
 * @param title - The title of the page.
 * @param address - The address of the page without the value.
 * @param content - A part of the page that is there once the page has all it asks the server for.
 * @returns A promise that settles when the page was read again.
 */
const expectReplacedEntry = async (main: Main, title: string, address: string, content: Locator): Promise<void> => {
  expect(router.history.length).toBe(2);
  router.history.back();

  await expectPage(termsTitle);
  expect(addressNow()).toBe("/terms");
  expect(router.history.canGoBack()).toBe(false);

  router.history.forward();

  await expectPage(title);
  await expect.element(content).toBeVisible();
  expect(addressNow()).toBe(address);
  await expectNoResult(main);
};

/**
 * Finds the Google row of the section "Ways to sign in" of the account page.
 *
 * @param main - The `main` landmark of the page.
 * @returns The group of the row.
 */
const googleRowOf = (main: Main) => main.getByRole("group", { name: "Google" });

/**
 * Finds the button that is on the page of the resumes once the list is there.
 *
 * @param main - The `main` landmark of the page.
 * @returns The button.
 */
const newResumeOf = (main: Main): Locator => main.getByRole("button", { name: "New resume", exact: true });

const pageTitleOf =
  (name: string) =>
  (main: Main): Locator =>
    main.getByRole("heading", { level: 1, name, exact: true });

test("a refusal in the address is an alert above the first field, and the value leaves the address", async () => {
  const main = await openApp("/sign-in?google=account-exists");
  const alert = main.getByRole("alert");

  await expect.element(alert).toHaveTextContent(resultTexts["account-exists"]);
  await expect.poll(addressNow).toBe("/sign-in");
  const field = main.getByRole("textbox", { name: emailLabel }).element();

  expect(router.state.location.search).toEqual({});
  expect(alert.element().getBoundingClientRect().bottom).toBeLessThan(field.getBoundingClientRect().top);
  expect(main.getByRole("alert").elements()).toHaveLength(1);
  expect(document.activeElement).toBe(document.body);
});

test.for(["failed", "email-not-verified"] as const)("the code %s shows its own text as an alert", async (code) => {
  const main = await openApp(`/sign-in?google=${code}`);

  await expect.element(main.getByRole("alert")).toHaveTextContent(resultTexts[code]);
  await expect.poll(addressNow).toBe("/sign-in");
  expect(main.getByText(/Trace ID/u).elements()).toHaveLength(0);
});

test("a cancel keeps the return address, is no alert, and a sign-in then moves to the page to return to", async () => {
  const main = await openApp("/sign-in?returnTo=%2Fterms&google=cancelled");

  await expect.element(main.getByText(resultTexts.cancelled, { exact: true })).toBeVisible();
  await expect.poll(addressNow).toBe("/sign-in?returnTo=%2Fterms");
  expect(router.state.location.search).toEqual({ returnTo: "/terms" });
  expect(main.getByRole("alert").elements()).toHaveLength(0);
  expect(main.getByText(resultTexts.cancelled, { exact: true }).element().getAttribute("role")).toBe("status");

  await main.getByRole("textbox", { name: emailLabel }).fill(mockAddress);
  await main.getByLabelText(passwordLabel, { exact: true }).fill("the password of Ada");
  await main.getByRole("button", { name: submitLabel, exact: true }).click();

  await expectPage(termsTitle);
  expect(addressNow()).toBe("/terms");
});

test("the value is removed with a replacing move: Back leaves the page, and no entry holds the value", async () => {
  const main = await openApp("/sign-in?google=failed", "signed-out", ["/terms"]);
  await expect.element(main.getByRole("alert")).toHaveTextContent(resultTexts.failed);
  await expect.poll(addressNow).toBe("/sign-in");

  await expectReplacedEntry(main, signInTitle, "/sign-in", main.getByRole("textbox", { name: emailLabel }));
});

test.for([
  { name: "an unknown value", search: "google=nonsense" },
  { name: "the code connected of the account page", search: "google=connected" },
  { name: "the code google-in-use of the account page", search: "google=google-in-use" },
  { name: "a code with a capital letter", search: "google=Failed" },
  { name: "an empty value", search: "google=" },
  { name: "a number", search: "google=7" },
  { name: "markup", search: `google=${encodeURIComponent("<b>failed</b>")}` },
])("$name shows nothing and is removed from the address", async ({ search }) => {
  const main = await openApp(`/sign-in?${search}`);

  await expect.poll(addressNow).toBe("/sign-in");
  await expectPage(signInTitle);
  await expectNoResult(main);
  expect(main.element().querySelectorAll("b")).toHaveLength(0);
});

test("an unknown value beside a return address leaves the return address alone", async () => {
  const main = await openApp("/sign-in?google=nonsense&returnTo=%2Fprivacy");

  await expect.poll(addressNow).toBe("/sign-in?returnTo=%2Fprivacy");
  await expectNoResult(main);
});

test.for([
  {
    name: "to the list of the resumes",
    address: "/sign-in?google=failed",
    lands: "/resumes",
    contentOf: newResumeOf,
  },
  {
    name: "to the page to return to",
    address: "/sign-in?returnTo=%2Fterms&google=failed",
    lands: "/terms",
    contentOf: pageTitleOf(termsTitle),
  },
])("a signed-in user with a result in the address is moved on $name, and no text is shown", async (row) => {
  const main = await openApp(row.address, "signed-in");

  await expect.poll(addressNow).toBe(row.lands);
  await expect.element(main.getByRole("heading", { level: 1 })).not.toHaveTextContent(signInTitle);
  await expect.element(row.contentOf(main)).toBeVisible();
  await expectNoResult(main);
  expect(addressNow()).toBe(row.lands);
});

test("while the session is not known no result is shown, and a user who is signed in never sees it", async () => {
  const main = await openApp("/sign-in?google=failed", "loading");
  await expectPage(signInTitle);

  await expectNoResult(main);
  expect(addressNow()).toBe("/sign-in?google=failed");

  await applyAccountMock({ session: "signed-in" });
  await queryClient.cancelQueries();
  await markSessionStale(queryClient);

  await expectPage(resumesTitle);
  await expect.element(newResumeOf(main)).toBeVisible();
  await expectNoResult(main);
  expect(addressNow()).toBe("/resumes");
});

test("the result is shown once the session answer says signed out", async () => {
  const main = await openApp("/sign-in?google=failed", "loading");
  await expectNoResult(main);

  resetMockScenarios();

  await expect.element(main.getByRole("alert")).toHaveTextContent(resultTexts.failed);
  await expect.poll(addressNow).toBe("/sign-in");
});

test("the result is shown when the session request failed", async () => {
  const main = await openApp("/sign-in?google=failed", "failed");

  await expect.poll(addressNow, { timeout: 5000 }).toBe("/sign-in");

  await expect.element(main.getByRole("alert")).toHaveTextContent(resultTexts.failed);
});

test("a visitor who opens /account with a result is on the sign-in page with no value and no text", async () => {
  const main = await openApp("/account?google=connected");

  await expectPage(signInTitle);
  await expect.poll(addressNow).toBe("/sign-in?returnTo=%2Faccount");
  expect(router.state.location.search).toEqual({ returnTo: "/account" });
  await expectNoResult(main);
  expect(addressNow()).toBe("/sign-in?returnTo=%2Faccount");
});

test("a result that arrives while the page is open is shown too, and focus stays in the field", async () => {
  const main = await openApp("/sign-in");
  const email = main.getByRole("textbox", { name: emailLabel });
  await email.click();
  await userEvent.keyboard("ada");

  await router.navigate({ to: "/sign-in", search: { google: "failed" } });

  await expect.element(main.getByRole("alert")).toHaveTextContent(resultTexts.failed);
  await expect.poll(addressNow).toBe("/sign-in");
  await expect.element(email).toHaveFocus();
  await expect.element(email).toHaveValue("ada");
});

test("back from a connect the Google row holds the connected text, and the value left the address", async () => {
  await applyAccountMock({ waysIn: "both" });
  const main = await openApp("/account?google=connected", "signed-in", ["/terms"]);
  const status = googleRowOf(main).getByRole("status");

  await expect.element(status).toHaveTextContent(resultTexts.connected);
  await expect.poll(addressNow).toBe("/account");
  expect(router.state.location.search).toEqual({});
  expect(status.element().getAttribute("data-tone")).toBe("success");
  expect(main.getByRole("alert").elements()).toHaveLength(0);
  expect(document.activeElement).toBe(document.body);

  await expectReplacedEntry(main, accountTitle, "/account", googleRowOf(main));
  await expect.element(googleRowOf(main).getByText("Connected", { exact: true })).toBeVisible();
});

test("'connected' in the address of an account with no Google shows nothing, and the value leaves", async () => {
  await applyAccountMock({ waysIn: "password-only" });
  const main = await openApp("/account?google=connected", "signed-in");

  await expect.element(googleRowOf(main).getByText("Not connected", { exact: true })).toBeVisible();
  await expect.poll(addressNow).toBe("/account");
  await expectNoResult(main);
});

test("a cancelled connect is a status text in the Google row and no alert", async () => {
  const main = await openApp("/account?google=cancelled", "signed-in");
  const text = googleRowOf(main).getByText(resultTexts.cancelled, { exact: true });

  await expect.element(text).toBeVisible();
  await expect.poll(addressNow).toBe("/account");
  expect(text.element().getAttribute("role")).toBe("status");
  expect(text.element().getAttribute("data-tone")).toBe("progress");
  expect(main.getByRole("alert").elements()).toHaveLength(0);
});

test.for(["failed", "google-in-use"] as const)(
  "the code %s of a connect is an alert in the Google row",
  async (code) => {
    const main = await openApp(`/account?google=${code}`, "signed-in");
    const alert = googleRowOf(main).getByRole("alert");

    await expect.element(alert).toHaveTextContent(accountResultTexts[code]);
    await expect.poll(addressNow).toBe("/account");
    expect(alert.element().textContent).toBe(accountResultTexts[code]);
    expect(main.getByText(/Trace ID/u).elements()).toHaveLength(0);
  },
);

test.for([
  { name: "a value that is no code", search: "google=other" },
  { name: "the code email-not-verified of the sign-in page", search: "google=email-not-verified" },
  { name: "the code account-exists of the sign-in page", search: "google=account-exists" },
  { name: "the code connected with a capital letter", search: "google=Connected" },
  { name: "the code connected inside markup", search: `google=${encodeURIComponent("<b>connected</b>")}` },
])("on the account page $name shows nothing and is removed from the address", async ({ search }) => {
  await applyAccountMock({ waysIn: "both" });
  const main = await openApp(`/account?${search}`, "signed-in");

  await expect.element(googleRowOf(main).getByText("Connected", { exact: true })).toBeVisible();
  await expect.poll(addressNow).toBe("/account");
  await expectNoResult(main);
  expect(main.element().querySelectorAll("b")).toHaveLength(0);
});

test("while the ways in are checked the value stays in the address and nothing is written", async () => {
  await applyAccountMock({ waysIn: "loading" });
  const main = await openApp("/account?google=cancelled", "signed-in");

  await expect.element(main.getByText("Checking your ways to sign in…")).toBeVisible();
  await waitForArrival();

  expect(addressNow()).toBe("/account?google=cancelled");
  expect(page.getByText(resultTextPattern).elements()).toHaveLength(0);
});

test("a result that arrives while the account page is open is shown, and focus stays on the button", async () => {
  const main = await openApp("/account", "signed-in");
  const connect = main.getByRole("button", { name: "Connect Google" });
  await expect.element(connect).toBeVisible();
  connect.element().focus();

  await router.navigate({ to: "/account", search: { google: "failed" } });

  await expect.element(googleRowOf(main).getByRole("alert")).toHaveTextContent(accountResultTexts.failed);
  await expect.poll(addressNow).toBe("/account");
  await expect.element(connect).toHaveFocus();
});
