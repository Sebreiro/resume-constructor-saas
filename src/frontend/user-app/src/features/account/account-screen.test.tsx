import type { QueryClient } from "@tanstack/react-query";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyAccountMock, markSessionStale, sessionQueryOptions } from "@/api";
import type { AccountSessionMock, SessionResponseDto } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { AccountScreen } from "./account-screen";
import { expectRequestProblem, expectRunningRequest, requestKindCases } from "./screen-cases";
import { renderScreen } from "./screen-harness";

const titleText = "Your account";
const checkingText = "Checking your session…";
const emailLabel = "E-mail address";
const tryAgainLabel = "Try again";
const failedText = "The server failed to answer. Try again.";
const waysInTitle = "Ways to sign in";
const waysInCheckingText = "Checking your ways to sign in…";

/**
 * The address of the `signed-in` session mock.
 */
const mockAddress = "ada@example.test";

const sessionPath = "/api/account/session";

const sessionKey = sessionQueryOptions().queryKey;

/**
 * The width of the text column of a page, in pixels: the address is at most this wide.
 */
const columnPx = 560;

/**
 * The room between the title and what is under it, in pixels.
 */
const underTitlePx = 24;

/**
 * The room between the e-mail line and the section "Ways to sign in", in pixels.
 */
const aboveSectionPx = 32;

/**
 * How long a test waits before it counts the requests that arrived, so a request that should not have been sent
 * would have reached the mock worker.
 */
const arrivalMs = 100;

const signedIn = (email: string): SessionResponseDto => ({ state: "SignedIn", email, language: "en" });

/**
 * Renders the account page and gives a test its parts.
 *
 * @param session - What the session route answers; signed out, the default of the mock worker, when absent.
 * @returns The page, the query client, the title, the button "Try again", the section "Ways to sign in", and the
 * readers of the busy block, of the alert, of the elements of the pair, of the whole text of the page and of the
 * texts of its status elements.
 */
const renderAccount = async (session?: AccountSessionMock) => {
  if (session !== undefined) {
    await applyAccountMock({ session });
  }
  const { screen, queryClient } = await renderScreen(<AccountScreen />, { path: "/account" });
  const { container } = screen;

  return {
    screen,
    queryClient,
    title: screen.getByRole("heading", { level: 1, name: titleText }),
    tryAgain: screen.getByRole("button", { name: tryAgainLabel }),
    waysIn: screen.getByRole("region", { name: waysInTitle }),
    busyBlock: () => page.elementLocator(container.querySelector("[aria-busy]") ?? container),
    alertElement: () => container.querySelector("[role='alert']"),
    pairParts: () => [...container.querySelectorAll("dl, dt, dd")].map((part) => [part.tagName, part.textContent]),
    pageText: () => container.querySelector("section")?.textContent,
    statusTexts: () => [...container.querySelectorAll("[role='status']")].map((status) => status.textContent),
  };
};

/**
 * Waits until no session request runs, so a state a test puts into the session query is not replaced by an answer
 * that was still on its way.
 *
 * @param queryClient - The query client of the page.
 * @returns A promise that settles when the session query rests.
 */
const sessionAtRest = async (queryClient: QueryClient): Promise<void> => {
  await expect.poll(() => queryClient.getQueryState(sessionKey)?.fetchStatus).toBe("idle");
};

/**
 * Puts an error into the session query, as a session request that ended with that error and left no answer does.
 * The mock worker can make only one of the four request kinds for the session route; a test shows all four so.
 *
 * @param queryClient - The query client of the page.
 * @param error - The error the session request ended with.
 * @returns A promise that settles when the error is in the query.
 */
const failSession = async (queryClient: QueryClient, error: Error): Promise<void> => {
  await sessionAtRest(queryClient);
  const query = queryClient.getQueryCache().find({ queryKey: sessionKey, exact: true });

  query?.setState({
    data: undefined,
    status: "error",
    error,
    fetchStatus: "idle",
    errorUpdateCount: query.state.errorUpdateCount + 1,
    errorUpdatedAt: Date.now(),
  });
};

/**
 * Renders the page with a session request that fails, and waits for the failure on the page.
 *
 * @returns The parts of the page, with the alert and the button "Try again" on it.
 */
const renderFailed = async () => {
  const parts = await renderAccount("failed");

  await expect.element(parts.screen.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(parts.tryAgain).toBeVisible();

  return parts;
};

/**
 * Counts the session requests the page sends from now on.
 *
 * @returns A function that reads the count.
 */
const countSessionRequests = (): (() => number) => {
  const fetchSpy = vi.spyOn(globalThis, "fetch");
  onTestFinished(() => {
    fetchSpy.mockRestore();
  });

  return () =>
    fetchSpy.mock.calls
      .map(([input]) => new URL(input instanceof Request ? input.url : String(input), window.location.origin))
      .filter((address) => address.pathname === sessionPath).length;
};

test("while the session is not known the page shows its title and one status line with the checking text", async () => {
  const { screen, title, tryAgain, waysIn, busyBlock, alertElement } = await renderAccount("loading");
  const status = screen.getByRole("status");

  await expect.element(title).toBeVisible();
  await expect.element(status).toHaveTextContent(checkingText);
  await expect.element(status).toHaveAttribute("data-tone", "progress");
  await expect.element(busyBlock()).toHaveAttribute("aria-busy", "true");
  await expect.element(tryAgain).not.toBeInTheDocument();
  expect(status.elements()).toHaveLength(1);
  expect(status.element().getBoundingClientRect().top - title.element().getBoundingClientRect().bottom).toBeCloseTo(
    underTitlePx,
    1,
  );
  expect(alertElement()).toBeNull();
  expect(waysIn.elements()).toHaveLength(0);
});

test("signed in: the title, one pair of the label and the address in a description list, the ways in", async () => {
  const { screen, title, tryAgain, waysIn, pairParts, pageText } = await renderAccount("signed-in");
  const address = screen.getByText(mockAddress, { exact: true });
  const term = screen.getByText(emailLabel, { exact: true });

  await expect.element(address).toBeVisible();
  await expect.element(title).toBeVisible();
  await expect.element(tryAgain).not.toBeInTheDocument();
  expect(pairParts()).toEqual([
    ["DL", `${emailLabel}${mockAddress}`],
    ["DT", emailLabel],
    ["DD", mockAddress],
  ]);
  await expect.element(waysIn.getByRole("group", { name: "Password" }).getByText("Set", { exact: true })).toBeVisible();
  expect(pageText()?.startsWith(`${titleText}${emailLabel}${mockAddress}${waysInTitle}`)).toBe(true);
  expect(waysIn.element().parentElement).toBe(title.element().parentElement);
  expect(waysIn.element().getBoundingClientRect().top - address.element().getBoundingClientRect().bottom).toBeCloseTo(
    aboveSectionPx,
    1,
  );
  expect(getComputedStyle(term.element()).fontSize).toBe("13px");
  expect(getComputedStyle(address.element()).fontSize).toBe("15px");
  expect(address.element().getBoundingClientRect().top - term.element().getBoundingClientRect().bottom).toBeCloseTo(
    4,
    1,
  );
  expect(term.element().getBoundingClientRect().top - title.element().getBoundingClientRect().bottom).toBeCloseTo(
    underTitlePx,
    1,
  );
});

test("a long address breaks inside 560 px and the page does not scroll sideways at 320 px", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1280, 900);
  const longAddress = `${"a-very-long-name-of-a-mailbox-".repeat(8)}@example.test`;
  const { screen, queryClient } = await renderAccount();
  await sessionAtRest(queryClient);
  queryClient.setQueryData(sessionKey, signedIn(longAddress));
  const address = screen.getByText(longAddress, { exact: true });
  const oneLinePx = Number.parseFloat(getComputedStyle(document.body).lineHeight);

  await expect.element(address).toBeVisible();
  expect(address.element().getBoundingClientRect().width).toBeLessThanOrEqual(columnPx);
  expect(address.element().getBoundingClientRect().height).toBeGreaterThan(oneLinePx);
  expect(address.element().scrollWidth).toBeLessThanOrEqual(address.element().clientWidth);

  await page.viewport(320, 700);

  expect(address.element().scrollWidth).toBeLessThanOrEqual(address.element().clientWidth);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
});

test("the section of the ways in gets the address of the account", async () => {
  await applyAccountMock({ waysIn: "google-only" });
  const { screen, waysIn, statusTexts } = await renderAccount("signed-in");

  await expect
    .element(waysIn.getByRole("group", { name: "Google" }).getByText("Connected", { exact: true }))
    .toBeVisible();
  await expect.element(waysIn.getByRole("button", { name: "Add a password" })).toBeVisible();
  expect(screen.container.querySelector<HTMLInputElement>("input[autocomplete='username']")?.value).toBe(mockAddress);
  expect(screen.getByText(waysInCheckingText).elements()).toHaveLength(0);
  expect(statusTexts()).toEqual([""]);
});

test("an address with markup is shown as text", async () => {
  const markupAddress = '<img src="x" onerror="alert(1)">@example.test';
  const { screen, queryClient, pairParts } = await renderAccount();
  await sessionAtRest(queryClient);
  queryClient.setQueryData(sessionKey, signedIn(markupAddress));

  await expect.element(screen.getByText(markupAddress, { exact: true })).toBeVisible();
  expect(pairParts().at(-1)).toEqual(["DD", markupAddress]);
  expect(screen.container.querySelector("img")).toBeNull();
});

test.for(requestKindCases)(
  "the session request failed with the kind $kind: its shared text as an alert, the trace id line when there is " +
    "one, and 'Try again'",
  async (row) => {
    const { screen, queryClient, title, tryAgain, waysIn, busyBlock, pairParts } = await renderAccount();

    await failSession(queryClient, row.error);

    await expectRequestProblem(screen, row);
    await expect.element(title).toBeVisible();
    await expect.element(tryAgain).toHaveAttribute("aria-disabled", "false");
    await expect.element(busyBlock()).toHaveAttribute("aria-busy", "false");
    expect(screen.getByRole("status").element().textContent).toBe("");
    expect(screen.getByRole("alert").elements()).toHaveLength(1);
    expect(pairParts()).toEqual([]);
    expect(waysIn.elements()).toHaveLength(0);
  },
);

test("a session request that fails shows the failure with its trace id and none of the server's text", async () => {
  const { screen, pageText } = await renderFailed();

  expect(pageText()).toBe(`${titleText}${failedText}Trace ID: 00-mock-trace-01${tryAgainLabel}`);
  expect(screen.getByRole("alert").elements()).toHaveLength(1);
});

test("two presses on 'Try again' in one tick, with no render between them, send one session request", async () => {
  const { tryAgain, busyBlock } = await renderFailed();
  await applyAccountMock({ session: "loading" });
  const sessionRequests = countSessionRequests();
  const button = tryAgain.element();

  button.dispatchEvent(new MouseEvent("click", { bubbles: true }));
  button.dispatchEvent(new MouseEvent("click", { bubbles: true }));

  await expect.element(tryAgain).toHaveAttribute("aria-disabled", "true");
  await expectRunningRequest({ block: busyBlock(), button: tryAgain, text: checkingText });
  expect(sessionRequests()).toBe(1);
});

test("'Try again' asks the session again: the block is busy and a second press sends nothing", async () => {
  const { tryAgain, busyBlock, alertElement } = await renderFailed();
  await applyAccountMock({ session: "loading" });
  const sessionRequests = countSessionRequests();

  await tryAgain.click();
  await expectRunningRequest({ block: busyBlock(), button: tryAgain, text: checkingText });
  await expect.poll(sessionRequests).toBe(1);
  await tryAgain.click({ force: true });
  await userEvent.keyboard("{Enter}");
  await new Promise((resolve) => {
    setTimeout(resolve, arrivalMs);
  });

  await expectRunningRequest({ block: busyBlock(), button: tryAgain, text: checkingText });
  await expect.element(tryAgain).toHaveFocus();
  expect(sessionRequests()).toBe(1);
  expect(alertElement()).toBeNull();
});

test("when 'Try again' succeeds, the pair is shown and the title has focus", async () => {
  const { screen, title, tryAgain, pairParts } = await renderFailed();
  await applyAccountMock({ session: "signed-in" });

  await tryAgain.click();

  await expect.element(screen.getByText(mockAddress, { exact: true })).toBeVisible();
  await expect.element(title).toHaveFocus();
  await expect.element(tryAgain).not.toBeInTheDocument();
  expect(pairParts()).toHaveLength(3);
  expect(screen.getByRole("alert").elements()).toHaveLength(0);
});

test("when 'Try again' fails again, a new alert element is shown", async () => {
  const { screen, tryAgain, alertElement } = await renderFailed();
  const firstAlert = alertElement();

  await tryAgain.click();

  await expect.poll(() => [null, firstAlert].includes(alertElement())).toBe(false);
  await expect.element(screen.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(tryAgain).toHaveFocus();
  await expect.element(tryAgain).toHaveAttribute("aria-disabled", "false");
  expect(firstAlert?.isConnected).toBe(false);
});

test("while the session is asked again with data on the page, the page stays with no checking line", async () => {
  const { screen, queryClient, waysIn, pairParts, statusTexts } = await renderAccount("signed-in");
  await expect.element(screen.getByText(mockAddress, { exact: true })).toBeVisible();
  await expect.element(waysIn.getByRole("button", { name: "Remove password" })).toBeVisible();
  await applyAccountMock({ session: "loading" });

  void markSessionStale(queryClient);

  await expect.poll(() => queryClient.getQueryState(sessionKey)?.fetchStatus).toBe("fetching");
  await expect.element(screen.getByText(mockAddress, { exact: true })).toBeVisible();
  await expect.element(waysIn.getByRole("button", { name: "Remove password" })).toBeVisible();
  expect(pairParts()).toHaveLength(3);
  expect(screen.getByText(/Checking/u).elements()).toHaveLength(0);
  expect(statusTexts()).toEqual([""]);
});

test("signed out: the title only", async () => {
  const { screen, queryClient, title, pageText, pairParts } = await renderAccount("signed-out");

  await expect.poll(() => queryClient.getQueryData(sessionKey)).toEqual({ state: "SignedOut" });
  await expect.element(title).toBeVisible();
  expect(pageText()).toBe(titleText);
  expect(pairParts()).toEqual([]);
  expect(screen.getByRole("status").elements()).toHaveLength(0);
  expect(screen.getByRole("button").elements()).toHaveLength(0);
});

test("the page shows its texts in Spanish too", async () => {
  const spanishFailedText = "El servidor no pudo responder. Vuelve a intentarlo.";
  const { screen, queryClient } = await renderFailed();
  await applyAccountMock({ session: "loading" });

  await setLanguage("es");

  await expect.element(screen.getByRole("heading", { level: 1, name: "Tu cuenta" })).toBeVisible();
  await expect.element(screen.getByRole("alert")).toHaveTextContent(spanishFailedText);
  await screen.getByRole("button", { name: "Volver a intentar" }).click();
  await expect.element(screen.getByRole("status")).toHaveTextContent("Comprobando tu sesión…");
  queryClient.setQueryData(sessionKey, signedIn(mockAddress));
  await expect.element(screen.getByText("Correo electrónico", { exact: true })).toBeVisible();
  await expect.element(screen.getByText(mockAddress, { exact: true })).toBeVisible();
});
