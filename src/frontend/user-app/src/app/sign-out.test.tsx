import { createMemoryHistory } from "@tanstack/react-router";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { ApiTimeoutError, applyAccountMock, resetMockScenarios, sentAccountRequests } from "@/api";
import type { AccountCallAnswer } from "@/api";
import { App } from "./app";
import { queryClient } from "./query-client";
import { router } from "./router";

const failedText = "The server failed to answer. Try again.";

const termsTitle = "Terms of Service";

const signOutRoute = "/api/account/sign-out";

/**
 * The one request a sign-out sends, as the mock worker writes it down: the sign-out has no body.
 */
const oneSignOut = [{ operation: "signOut", body: undefined }];

/**
 * The items of the navigation for a signed-in user and for a visitor, in reading order.
 */
const items = { signedIn: ["Resumes", "Library", "Account", "Sign out"], visitor: ["Sign in", "Sign up"] } as const;

/**
 * The colors of the design tokens a test reads back from the page: `--text`, `--muted` and `--red`.
 */
const tokens = { text: "rgb(36, 41, 47)", muted: "rgb(85, 93, 104)", red: "rgb(192, 48, 61)" } as const;

const header = page.getByRole("banner");

const failureLine = header.getByRole("alert");

const accountItems = header.getByRole("navigation");

const signOutButton = accountItems.getByRole("button", { name: "Sign out", exact: true });

const signInLink = accountItems.getByRole("link", { name: "Sign in", exact: true });

const pageTitle = (text: string) => page.getByRole("heading", { level: 1, name: text, exact: true });

/**
 * Opens the app at an address as a signed-in user, with a history of its own and an empty query cache, and waits
 * for the button "Sign out" in the header.
 *
 * @param address - The address the app opens.
 * @returns A promise that settles when the button is on the page.
 */
const openSignedIn = async (address: string): Promise<void> => {
  await applyAccountMock({ session: "signed-in" });
  queryClient.clear();
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: [address] }) });
  await render(<App />);
  await router.load();
  await expect.element(signOutButton).toBeVisible();
};

/**
 * Watches the sign-out requests the app hands to `fetch` from now on. A request is seen at the moment it is sent,
 * so a test reads the answer with no wait. The list of the mock worker holds a request only after it went through
 * the service worker, so it cannot show at once that nothing was sent.
 *
 * @returns A function that gives the addresses of the sign-out requests sent so far.
 */
const watchSignOutRequests = (): (() => readonly string[]) => {
  const sent = vi.spyOn(globalThis, "fetch");
  onTestFinished(() => {
    sent.mockRestore();
  });
  const addressOf = (input: RequestInfo | URL): string => (input instanceof Request ? input.url : String(input));

  return () => sent.mock.calls.map(([input]) => addressOf(input)).filter((address) => address.endsWith(signOutRoute));
};

/**
 * Opens a page as a signed-in user, sets what the sign-out call answers, and presses "Sign out". After a sign-out
 * that works the session route of the mocks says signed out by itself, as the server does; after any other answer
 * it keeps saying signed in.
 *
 * @param address - The address the app opens.
 * @param signOut - The answer of the sign-out call.
 * @returns A promise that settles when the button was pressed.
 */
const pressSignOut = async (address: string, signOut: AccountCallAnswer): Promise<void> => {
  await openSignedIn(address);
  await applyAccountMock({ calls: { signOut } });
  await signOutButton.click();
};

/**
 * Makes the sign-out request of this test end as a request that ran out of time. The mock worker cannot make one in
 * the time of a test, so the request is ended where the browser would send it, with the error the api module gives
 * for a timeout. Every other request goes on to the mock worker.
 */
const timeOutSignOut = (): void => {
  const send = window.fetch.bind(window);
  const stub = vi.spyOn(window, "fetch").mockImplementation((input, init) => {
    const address = input instanceof Request ? input.url : String(input);
    return address.endsWith("/api/account/sign-out") ? Promise.reject(new ApiTimeoutError()) : send(input, init);
  });
  onTestFinished(() => {
    stub.mockRestore();
  });
};

/**
 * Lists the links and the buttons of the navigation, in the order of the page. After a sign-out the title has focus
 * a moment before the items change, so a test that waited for the focus asks for the items until they are right.
 *
 * @returns The texts of the items.
 */
const navItems = () => [...accountItems.element().querySelectorAll("a, button")].map((item) => item.textContent);

/**
 * Opens a page as a signed-in user and presses "Sign out" with a sign-out that fails, so the failure line shows.
 *
 * @param address - The address the app opens; the terms page when absent.
 * @returns A promise that settles when the failure line is on the page.
 */
const failSignOut = async (address = "/terms"): Promise<void> => {
  await pressSignOut(address, "failed");
  await expect.element(failureLine).toHaveTextContent(failedText);
};

test("a press on 'Sign out' sends the request at once, with no question", async () => {
  await pressSignOut("/terms", "loading");

  await expect.poll(sentAccountRequests).toEqual(oneSignOut);
  expect(page.getByRole("dialog").elements()).toHaveLength(0);
  expect(page.getByRole("alertdialog").elements()).toHaveLength(0);
});

test("while it runs the button waits, the navigation is busy, and a second press sends nothing", async () => {
  await openSignedIn("/terms");
  const restingColor = getComputedStyle(signOutButton.element()).color;
  await applyAccountMock({ calls: { signOut: "loading" } });
  const sentSignOuts = watchSignOutRequests();

  await signOutButton.click();

  await expect.element(signOutButton).toHaveAttribute("aria-disabled", "true");
  await expect.element(accountItems).toHaveAttribute("aria-busy", "true");
  const waitingLook = getComputedStyle(signOutButton.element());
  expect([restingColor, waitingLook.color, waitingLook.cursor]).toEqual([tokens.text, tokens.muted, "not-allowed"]);
  expect(signOutButton.element().hasAttribute("disabled")).toBe(false);

  await signOutButton.click({ force: true });
  signOutButton.element().focus();
  await userEvent.keyboard("{Enter}");

  expect(sentSignOuts()).toHaveLength(1);
  await expect.poll(sentAccountRequests).toEqual(oneSignOut);
  expect(navItems()).toEqual(items.signedIn);

  resetMockScenarios();

  await expect.element(signInLink).toBeVisible();
  expect(accountItems.element().hasAttribute("aria-busy")).toBe(false);
});

test("after it the header shows the visitor's links", async () => {
  await pressSignOut("/privacy", "ok");

  await expect.element(signInLink).toBeVisible();
  await expect.poll(navItems).toEqual(items.visitor);
  expect(failureLine.elements()).toHaveLength(0);
  expect(sentAccountRequests()).toEqual(oneSignOut);
});

test("on the account page the user is then on the sign-in page", async () => {
  await pressSignOut("/account", "ok");

  await expect.element(pageTitle("Sign in")).toHaveFocus();
  expect(router.state.location.pathname).toBe("/sign-in");
  await expect.poll(navItems).toEqual(items.visitor);
  expect(page.getByRole("main").element().textContent).not.toContain("ada@example.test");
});

test("a press during a change of a way in waits for the change, and then signs out", async () => {
  await applyAccountMock({ waysIn: "both", calls: { removePassword: "loading" } });
  await openSignedIn("/account");
  const sentSignOuts = watchSignOutRequests();
  await page.getByRole("button", { name: "Remove password" }).click();
  await expect.poll(sentAccountRequests).toEqual([{ operation: "removePassword", body: undefined }]);

  await signOutButton.click();

  await expect.element(signOutButton).toHaveAttribute("aria-disabled", "true");
  await new Promise((resolve) => {
    setTimeout(resolve, 100);
  });
  expect(sentSignOuts()).toHaveLength(0);

  resetMockScenarios();

  await expect.element(pageTitle("Sign in")).toHaveFocus();
  expect(sentSignOuts()).toHaveLength(1);
  await expect.poll(navItems).toEqual(items.visitor);
});

test("on a public page the user stays on that page and the title has focus", async () => {
  await pressSignOut("/terms", "ok");

  await expect.element(pageTitle(termsTitle)).toHaveFocus();
  expect(router.state.location.pathname).toBe("/terms");
  await expect.poll(navItems).toEqual(items.visitor);
});

test("when the server answers that there is no session, the header shows the visitor's links and no line", async () => {
  await openSignedIn("/terms");
  await applyAccountMock({ session: "signed-out", calls: { signOut: "NotSignedIn" } });

  await signOutButton.click();

  await expect.element(signInLink).toBeVisible();
  await expect.element(pageTitle(termsTitle)).toHaveFocus();
  expect(failureLine.elements()).toHaveLength(0);
  expect(sentAccountRequests()).toEqual(oneSignOut);
});

test.for([
  { kind: "failed", answer: "failed", text: failedText },
  {
    kind: "offline",
    answer: "offline",
    text: "The app cannot reach the server. Check your connection and try again.",
  },
  { kind: "timed-out", answer: undefined, text: "The server did not answer in time. Try again." },
  {
    kind: "invalid-response",
    answer: "invalid-response",
    text: "The server sent an answer the app cannot read. Reload the page and try again.",
  },
  { kind: "a problem code", answer: "RateLimited", text: failedText },
] as const)(
  "when it fails, a line in the header shows the shared text as an alert, with no trace id line: $kind",
  async ({ answer, text }) => {
    if (answer === undefined) {
      timeOutSignOut();
    }

    await pressSignOut("/terms", answer ?? "ok");

    await expect.element(failureLine).toHaveTextContent(text);
    const row = header.element().firstElementChild ?? header.element();
    const lineBox = failureLine.element().getBoundingClientRect();
    expect(failureLine.element().textContent).toBe(text);
    expect(header.element().textContent).not.toMatch(/Trace ID|mock-trace/u);
    expect(lineBox.top - row.getBoundingClientRect().bottom).toBeCloseTo(8, 1);
    expect([lineBox.left, lineBox.right <= innerWidth - 24]).toEqual([24, true]);
    expect(getComputedStyle(failureLine.element(), "::before").backgroundColor).toBe(tokens.red);
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(innerWidth);
  },
);

test("after a failure the button works again and the user is still signed in", async () => {
  await failSignOut();

  expect(navItems()).toEqual(items.signedIn);
  expect(signOutButton.element().hasAttribute("aria-disabled")).toBe(false);
  expect(accountItems.element().hasAttribute("aria-busy")).toBe(false);
  expect(getComputedStyle(signOutButton.element()).color).toBe(tokens.text);

  await applyAccountMock({ calls: { signOut: "ok" } });
  await signOutButton.click();

  await expect.element(signInLink).toBeVisible();
  expect(sentAccountRequests()).toHaveLength(2);
  expect(failureLine.elements()).toHaveLength(0);
});

test("the failure line leaves on the next press", async () => {
  await failSignOut();
  await applyAccountMock({ calls: { signOut: "loading" } });

  await signOutButton.click();

  await expect.element(accountItems).toHaveAttribute("aria-busy", "true");
  expect(failureLine.elements()).toHaveLength(0);
  expect(navItems()).toEqual(items.signedIn);
});

test("the failure line leaves on a change of page", async () => {
  await failSignOut("/privacy");

  await page.getByRole("contentinfo").getByRole("link", { name: termsTitle, exact: true }).click();

  await expect.element(pageTitle(termsTitle)).toBeVisible();
  expect(failureLine.elements()).toHaveLength(0);
  expect(navItems()).toEqual(items.signedIn);
});

test("the button is a native button and is reached by Tab after 'Account'", async () => {
  await openSignedIn("/terms");
  await applyAccountMock({ calls: { signOut: "loading" } });
  accountItems.getByRole("link", { name: "Account", exact: true }).element().focus();

  await userEvent.tab();

  expect(document.activeElement).toBe(signOutButton.element());
  expect([signOutButton.element().tagName, signOutButton.element().getAttribute("type")]).toEqual(["BUTTON", "button"]);

  await userEvent.keyboard("{Enter}");

  await expect.poll(sentAccountRequests).toEqual(oneSignOut);
});
