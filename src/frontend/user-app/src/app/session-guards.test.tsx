import { createMemoryHistory } from "@tanstack/react-router";
import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { render } from "vitest-browser-react";
import { ApiHttpError, applyAccountMock, resetMockScenarios, sessionQueryOptions } from "@/api";
import type { AccountSessionMock } from "@/api";
import { App } from "./app";
import { queryClient } from "./query-client";
import { router } from "./router";

const accountTitle = "Your account";
const signInTitle = "Sign in";
const signUpTitle = "Create your account";
const startTitle = "One library, many resumes";
const resumesTitle = "Your resumes";
const composerTitle = "Resume not found";
const libraryTitle = "Your library";
const termsTitle = "Terms of Service";
const checkingText = "Checking your session…";
const failedText = "The server failed to answer. Try again.";
const emailLabel = "E-mail address";
const passwordLabel = "Password";

/**
 * The address of the `signed-in` session mock.
 */
const mockAddress = "ada@example.test";

/**
 * The address of one resume. The mock server holds none, and the guard does not know that: it leads to the page, which
 * says at the end that there is no such resume.
 */
const resumeAddress = "/resumes/0d5b8a71-3c2e-4f90-b6a4-7e1f2c9d8a03";

const sessionKey = sessionQueryOptions().queryKey;

/**
 * How long a test waits before it reads where the app is, so a move that should not have been made would have
 * been made.
 */
const arrivalMs = 100;

/**
 * Opens the app with a session answer, an empty query cache and a history of its own. The app's router and query
 * client are the only ones, so the cache is emptied and the router gets the new history before the app is mounted,
 * and is told to load it, because a router that was mounted before keeps the page it showed last.
 *
 * @param session - What the session route answers.
 * @param entries - The entries of the history; the app opens the last one.
 * @returns The `main` landmark of the page.
 */
const openApp = async (session: AccountSessionMock, ...entries: readonly string[]) => {
  await applyAccountMock({ session });
  queryClient.clear();
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: [...entries] }) });
  const screen = await render(<App />);
  await router.load();

  return screen.getByRole("main");
};

const titleOf = (name: string) => page.getByRole("main").getByRole("heading", { level: 1, name, exact: true });

const pathNow = (): string => router.state.location.pathname;

/**
 * Finds the button of the Password row of the account page, which is there once the ways in of an account with a
 * password are read.
 *
 * @param main - The `main` landmark of the page.
 * @returns The button "Remove password".
 */
const removePassword = (main: Locator): Locator => main.getByRole("button", { name: "Remove password" });

/**
 * Reads the text of every status element of the page.
 *
 * @param main - The `main` landmark of the page.
 * @returns The texts, in the order of the page.
 */
const statusTextsOf = (main: Locator): readonly (string | null)[] =>
  main
    .getByRole("status")
    .elements()
    .map((status) => status.textContent);

/**
 * Reads the path of the page the app shows after a short wait, for a test that expects the app to stay.
 *
 * @returns The path.
 */
const pathAfterWait = async (): Promise<string> => {
  await new Promise((resolve) => {
    setTimeout(resolve, arrivalMs);
  });
  return pathNow();
};

/**
 * Signs in on the sign-in page with the keyboard.
 *
 * @param main - The `main` landmark of the page.
 * @returns A promise that settles when the form was sent.
 */
const signInOn = async (main: Locator): Promise<void> => {
  await main.getByRole("textbox", { name: emailLabel }).fill(mockAddress);
  await main.getByLabelText(passwordLabel, { exact: true }).fill("the password of Ada");
  await userEvent.keyboard("{Enter}");
};

/**
 * Fails a query of the app's query client with a 401 that has no problem code, as a request does after the session
 * ended on the server.
 *
 * @returns A promise that settles when the query has failed.
 */
const loseSession = async (): Promise<void> => {
  const request = queryClient.query({
    queryKey: ["a request of a lost session"],
    queryFn: () => Promise.reject(new ApiHttpError(401, undefined)),
  });

  await expect(request).rejects.toMatchObject({ status: 401, code: undefined });
};

test("a visitor on /account sees the title and the checking line, then the sign-in page", async () => {
  const main = await openApp("loading", "/account");

  await expect.element(main.getByRole("status")).toHaveTextContent(checkingText);
  await expect.element(titleOf(accountTitle)).toBeVisible();
  expect(main.element().textContent).toBe(`${accountTitle}${checkingText}`);
  expect(pathNow()).toBe("/account");

  resetMockScenarios();

  await expect.element(titleOf(signInTitle)).toBeVisible();
  expect(pathNow()).toBe("/sign-in");
  expect(router.state.location.search).toEqual({ returnTo: "/account" });
  expect(main.element().textContent).not.toContain(accountTitle);
});

test("after signing in there, the user is on /account and sees the address", async () => {
  const main = await openApp("signed-out", "/account");
  await expect.element(titleOf(signInTitle)).toBeVisible();
  expect(router.state.location.search).toEqual({ returnTo: "/account" });

  await signInOn(main);

  await expect.element(main.getByText(mockAddress, { exact: true })).toBeVisible();
  await expect.element(titleOf(accountTitle)).toBeVisible();
  expect(pathNow()).toBe("/account");
  expect(router.state.location.search).toEqual({});
});

test.for([
  { address: "/resumes", title: resumesTitle },
  { address: resumeAddress, title: composerTitle },
])(
  "a visitor on $address sees nothing of the page, signs in and is on it again, and 'Back' skips the sign-in page",
  async ({ address, title }) => {
    const main = await openApp("signed-out", "/terms", address);
    await expect.element(titleOf(signInTitle)).toBeVisible();
    expect(pathNow()).toBe("/sign-in");
    expect(router.state.location.search).toEqual({ returnTo: address });
    expect(titleOf(title).elements()).toHaveLength(0);

    await signInOn(main);

    await expect.element(titleOf(title)).toBeVisible();
    expect(router.state.location.href).toBe(address);

    router.history.back();

    await expect.element(titleOf(termsTitle)).toBeVisible();
    expect(await pathAfterWait()).toBe("/terms");
  },
);

test("'Back' after that redirect does not land on /account again as a visitor", async () => {
  await openApp("signed-out", "/", "/account");
  await expect.element(titleOf(signInTitle)).toBeVisible();

  router.history.back();

  await expect.element(titleOf(startTitle)).toBeVisible();
  expect(await pathAfterWait()).toBe("/");
  expect(router.history.canGoBack()).toBe(false);
});

test.for(["/sign-in", "/sign-up"])("a signed-in user who opens %s is sent to /resumes", async (address) => {
  await openApp("signed-in", "/terms", address);

  await expect.element(titleOf(resumesTitle)).toBeVisible();
  expect(pathNow()).toBe("/resumes");

  router.history.back();

  await expect.element(titleOf(termsTitle)).toBeVisible();
  expect(router.history.canGoBack()).toBe(false);
});

test.for([
  { returnTo: "/terms", title: termsTitle },
  { returnTo: "/account", title: accountTitle },
  { returnTo: "/library", title: libraryTitle },
  { returnTo: "/resumes", title: resumesTitle },
  { returnTo: resumeAddress, title: composerTitle },
])(
  "a signed-in user who opens /sign-in with the return address of a page is sent to that page: $returnTo",
  async ({ returnTo, title }) => {
    await openApp("signed-in", `/sign-in?returnTo=${encodeURIComponent(returnTo)}`);

    await expect.element(titleOf(title)).toBeVisible();
    expect(router.state.location.href).toBe(returnTo);
  },
);

test.for([
  { name: "two slashes", returnTo: "//host.example" },
  { name: "a backslash after the slash", returnTo: "/\\host.example" },
  { name: "a full address", returnTo: "https://host.example/account" },
  { name: "an unknown path", returnTo: "/unknown" },
  { name: "a page with a search value", returnTo: "/terms?x=1" },
  { name: "a path that climbs from a resume", returnTo: "/resumes/abc/../x" },
  { name: "a resume on another site", returnTo: "//host.example/resumes/abc" },
  { name: "the sign-up page", returnTo: "/sign-up" },
  { name: "a number", returnTo: "7" },
])(
  "a signed-in user who opens /sign-in with a foreign return address is sent to /resumes: $name",
  async ({ returnTo }) => {
    await openApp("signed-in", `/sign-in?returnTo=${encodeURIComponent(returnTo)}`);

    await expect.element(titleOf(resumesTitle)).toBeVisible();
    expect(router.state.location.href).toBe("/resumes");
  },
);

test.for([
  { address: "/sign-in", title: signInTitle },
  { address: "/sign-up", title: signUpTitle },
])("$address shows its form while the session request is held", async ({ address, title }) => {
  const main = await openApp("loading", address);

  await expect.element(main.getByRole("textbox", { name: emailLabel })).toBeVisible();
  await expect.element(titleOf(title)).toBeVisible();
  await expect.poll(() => queryClient.getQueryState(sessionKey)?.fetchStatus).toBe("fetching");
  expect(main.getByText(checkingText).elements()).toHaveLength(0);
  expect(pathNow()).toBe(address);
});

test("with a failed session request the sign-in page shows", async () => {
  const main = await openApp("failed", "/sign-in");

  await expect.poll(() => queryClient.getQueryState(sessionKey)?.status, { timeout: 5000 }).toBe("error");

  expect(await pathAfterWait()).toBe("/sign-in");
  await expect.element(main.getByRole("textbox", { name: emailLabel })).toBeVisible();
  expect(main.getByRole("alert").elements()).toHaveLength(0);
});

test("with a failed session request /account shows its failure block and stays", async () => {
  const main = await openApp("failed", "/account");

  await expect.element(main.getByRole("alert")).toHaveTextContent(failedText);

  expect(await pathAfterWait()).toBe("/account");
  await expect.element(main.getByRole("button", { name: "Try again" })).toBeVisible();
  await expect.element(titleOf(accountTitle)).toBeVisible();
});

test.for(
  (["signed-out", "signed-in"] as const).flatMap((session) =>
    ["/forgot-password", "/reset-password", "/verify-email", "/terms", "/privacy"].map((address) => ({
      session,
      address,
    })),
  ),
)("with the answer $session the page $address is shown", async ({ session, address }) => {
  const main = await openApp(session, address);

  const answer = await queryClient.query(sessionQueryOptions());

  expect(await pathAfterWait()).toBe(address);
  await expect.element(main.getByRole("heading", { level: 1 })).toBeVisible();
  expect(answer.state).toBe(session === "signed-in" ? "SignedIn" : "SignedOut");
});

test("while a lost session is asked again, the account page keeps the address and shows no checking line", async () => {
  const main = await openApp("signed-in", "/account");
  await expect.element(main.getByText(mockAddress, { exact: true })).toBeVisible();
  await expect.element(removePassword(main)).toBeVisible();
  await applyAccountMock({ session: "loading" });

  await loseSession();

  await expect.poll(() => queryClient.getQueryState(sessionKey)?.fetchStatus).toBe("fetching");
  await expect.element(main.getByText(mockAddress, { exact: true })).toBeVisible();
  await expect.element(removePassword(main)).toBeVisible();
  expect(main.getByText(/Checking/u).elements()).toHaveLength(0);
  expect(statusTextsOf(main)).toEqual(["", ""]);
  expect(pathNow()).toBe("/account");
});

test("a change of the ways in that is answered with a 401 ends on the sign-in page, with no message", async () => {
  await applyAccountMock({ waysIn: "both" });
  const main = await openApp("signed-in", "/account");
  await expect.element(removePassword(main)).toHaveAttribute("aria-disabled", "false");
  await applyAccountMock({ session: "signed-out", calls: { removePassword: "NotSignedIn" } });

  await removePassword(main).click();

  await expect.element(titleOf(signInTitle)).toBeVisible();
  expect(pathNow()).toBe("/sign-in");
  expect(router.state.location.search).toEqual({ returnTo: "/account" });
  expect(main.getByRole("alert").elements()).toHaveLength(0);
  expect(statusTextsOf(main)).toEqual(["", ""]);
});

test("when the new answer says signed out on /account, the sign-in page shows, and no message", async () => {
  const main = await openApp("signed-in", "/account");
  await expect.element(main.getByText(mockAddress, { exact: true })).toBeVisible();
  await applyAccountMock({ session: "signed-out" });

  await loseSession();

  await expect.element(titleOf(signInTitle)).toBeVisible();
  expect(pathNow()).toBe("/sign-in");
  expect(router.state.location.search).toEqual({ returnTo: "/account" });
  expect(main.getByRole("alert").elements()).toHaveLength(0);
  expect(statusTextsOf(main)).toEqual(["", ""]);
});
