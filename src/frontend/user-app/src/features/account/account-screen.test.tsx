import type { QueryClient } from "@tanstack/react-query";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyAccountMock, markSessionStale, resetMockScenarios, sessionQueryOptions } from "@/api";
import type { AccountSessionMock, SessionResponseDto } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { expectRequestProblem, expectRunningRequest, requestKindCases } from "@/shared/testing";
import { expectRetryStaysInPlace, renderScreen } from "@/shared/testing";
import { AccountScreen } from "./account-screen";
import type { AccountScreenProps } from "./account-screen";

const titleText = "Your account";
const checkingText = "Checking your session…";
const emailLabel = "E-mail address";
const tryAgainLabel = "Try again";
const failedText = "The server failed to answer. Try again.";
const waysInTitle = "Ways to sign in";
const waysInCheckingText = "Checking your ways to sign in…";
const sendingText = "Sending…";

/**
 * The English text of each result of a connect, by the `google` value of the address that names it.
 */
const connectTexts = {
  connected: "Google is connected. You can now sign in with Google. Your other devices are signed out.",
  cancelled: "The Google sign-in was cancelled. Nothing was changed.",
  failed: "Google could not be connected. Try again.",
  "google-in-use":
    "This Google account is already connected to another Resume Constructor account. " +
    "Disconnect it there first, or choose another Google account.",
} as const;

const spanishConnectedText =
  "Google está conectado. Ya puedes iniciar sesión con Google. Se cerró la sesión en tus otros dispositivos.";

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
 * @param props - The props of the screen: the `google` value of the address and its callback; none when absent.
 * @returns The page, the query client, the title, the button "Try again", the section "Ways to sign in" and its
 * Google row, and the readers of the busy block, of the alert, of the elements of the pair, of the whole text of
 * the page and of the texts of its status elements.
 */
const renderAccount = async (session?: AccountSessionMock, props: AccountScreenProps = {}) => {
  if (session !== undefined) {
    await applyAccountMock({ session });
  }
  const { screen, queryClient } = await renderScreen(<AccountScreen {...props} />, { path: "/account" });
  const { container } = screen;
  const waysIn = screen.getByRole("region", { name: waysInTitle });

  return {
    screen,
    queryClient,
    title: screen.getByRole("heading", { level: 1, name: titleText }),
    tryAgain: screen.getByRole("button", { name: tryAgainLabel }),
    waysIn,
    googleRow: waysIn.getByRole("group", { name: "Google" }),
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
 * Renders the account page of a signed-in user whose address holds a `google` value, as the page is after a trip
 * to Google that started on it.
 *
 * @param google - The value of the address.
 * @returns The parts of the page, and the callback the page gets for a value it has read.
 */
const renderAfterTrip = async (google: string) => {
  const onRead = vi.fn<() => void>();
  const parts = await renderAccount("signed-in", { google, onGoogleRead: onRead });

  return { ...parts, onRead };
};

/**
 * Waits long enough for a text that should not be written to have been written, and for a callback that should not
 * be called to have been called.
 *
 * @returns A promise that settles after the wait.
 */
const waitForArrival = (): Promise<void> =>
  new Promise<void>((resolve) => {
    window.setTimeout(resolve, arrivalMs);
  });

/**
 * Expects a page that read the `google` value once and wrote nothing for it: after a short wait both rows still
 * hold an empty status element, the page holds no alert, and the callback was called once.
 *
 * @param parts - The callback of the page, and the readers of its status texts and of its alert.
 * @returns A promise that settles when the page was read.
 */
const expectReadAndNothingWritten = async ({
  onRead,
  statusTexts,
  alertElement,
}: Pick<Awaited<ReturnType<typeof renderAfterTrip>>, "onRead" | "statusTexts" | "alertElement">): Promise<void> => {
  await expect.poll(() => onRead.mock.calls).toHaveLength(1);
  await waitForArrival();

  expect(statusTexts()).toEqual(["", ""]);
  expect(alertElement()).toBeNull();
  expect(onRead).toHaveBeenCalledOnce();
};

/**
 * Notes what the status element of the Google row holds, from now on: one entry for each text it held, in order,
 * with the element that held it. The Google row is the second group of the section.
 *
 * @param container - The element the page is rendered in.
 * @returns The list, which grows while the test runs.
 */
const noteGoogleStatus = (container: Element) => {
  const held: { readonly element: Element; readonly text: string }[] = [];
  const observer = new MutationObserver(() => {
    const element = container.querySelectorAll("[role='group']")[1]?.querySelector("[role='status']");
    if (element !== null && element !== undefined && held.at(-1)?.text !== element.textContent) {
      held.push({ element, text: element.textContent });
    }
  });
  observer.observe(container, { childList: true, subtree: true, characterData: true });
  onTestFinished(() => {
    observer.disconnect();
  });

  return held;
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
  expect(statusTexts()).toEqual(["", ""]);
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
  await waitForArrival();

  await expectRunningRequest({ block: busyBlock(), button: tryAgain, text: checkingText });
  await expect.element(tryAgain).toHaveFocus();
  expect(sessionRequests()).toBe(1);
  expect(alertElement()).toBeNull();
});

test("'Try again' stays in its place while the session is asked again: the trace id line stays above it", async () => {
  const { tryAgain } = await renderFailed();
  await applyAccountMock({ session: "loading" });

  await expectRetryStaysInPlace(tryAgain, checkingText);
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
  expect(statusTexts()).toEqual(["", ""]);
});

test("signed out: the title only", async () => {
  const { screen, queryClient, title, pageText, pairParts } = await renderAccount("signed-out");

  await expect.poll(() => queryClient.getQueryData(sessionKey)).toEqual({ state: "SignedOut" });
  await expect.element(title).toBeVisible();
  await expect.poll(pageText).toBe(titleText);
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

test("a connect that went well: the text is written into the Google row after the row was on the page", async () => {
  await applyAccountMock({ waysIn: "both" });
  const onRead = vi.fn<() => void>();
  const { screen, queryClient, googleRow } = await renderAccount(undefined, {
    google: "connected",
    onGoogleRead: onRead,
  });
  await sessionAtRest(queryClient);
  const held = noteGoogleStatus(screen.container);
  const status = googleRow.getByRole("status");

  queryClient.setQueryData(sessionKey, signedIn(mockAddress));

  await expect.element(status).toHaveTextContent(connectTexts.connected);
  await expect.element(status).toHaveAttribute("data-tone", "success");
  await expect.poll(() => onRead.mock.calls).toHaveLength(1);
  expect(held.map(({ text }) => text)).toEqual(["", connectTexts.connected]);
  expect(new Set(held.map(({ element }) => element)).size).toBe(1);
  expect(googleRow.getByRole("alert").elements()).toHaveLength(0);
  expect(document.activeElement).toBe(document.body);
});

test("'connected' with ways in that hold no Google writes nothing, and the value is read once", async () => {
  await applyAccountMock({ waysIn: "password-only" });
  const parts = await renderAfterTrip("connected");

  await expect.element(parts.googleRow.getByText("Not connected", { exact: true })).toBeVisible();
  await expectReadAndNothingWritten(parts);
});

test("a cancelled connect is written into the status element of the Google row, with the muted dot", async () => {
  const { googleRow, onRead, alertElement } = await renderAfterTrip("cancelled");
  const status = googleRow.getByRole("status");

  await expect.element(status).toHaveTextContent(connectTexts.cancelled);
  await expect.element(status).toHaveAttribute("data-tone", "progress");
  await expect.poll(() => onRead.mock.calls).toHaveLength(1);
  expect(alertElement()).toBeNull();
});

test.for(["failed", "google-in-use"] as const)(
  "the result %s of a connect is an alert in the Google row, with no trace id line",
  async (code) => {
    const { screen, googleRow, onRead, statusTexts } = await renderAfterTrip(code);

    await expect.element(googleRow.getByRole("alert")).toHaveTextContent(connectTexts[code]);
    await expect.poll(() => onRead.mock.calls).toHaveLength(1);
    expect(googleRow.getByRole("alert").element().textContent).toBe(connectTexts[code]);
    expect(screen.getByRole("alert").elements()).toHaveLength(1);
    expect(screen.getByText(/Trace ID/u).elements()).toHaveLength(0);
    expect(statusTexts()).toEqual(["", ""]);
  },
);

test.for(["nonsense", "email-not-verified", "account-exists", "Connected", "<b>connected</b>", ""])(
  "the value '%s' is no result of the account page: nothing is written, and the value is read once",
  async (value) => {
    await applyAccountMock({ waysIn: "both" });
    const parts = await renderAfterTrip(value);

    await expect.element(parts.googleRow.getByRole("button", { name: "Disconnect Google" })).toBeVisible();
    await expectReadAndNothingWritten(parts);
    expect(parts.screen.container.querySelector("b")).toBeNull();
  },
);

test("the result stays when the Password row starts a request, and leaves when the Google row starts one", async () => {
  await applyAccountMock({ waysIn: "google-only" });
  const { waysIn, googleRow } = await renderAfterTrip("connected");
  const status = googleRow.getByRole("status");
  await expect.element(status).toHaveTextContent(connectTexts.connected);

  await waysIn.getByLabelText("New password", { exact: true }).fill("a password of the account test");
  await waysIn.getByRole("button", { name: "Add a password" }).click();

  await expect.element(waysIn.getByRole("button", { name: "Remove password" })).toBeVisible();
  expect(status.element().textContent).toBe(connectTexts.connected);

  await applyAccountMock({ calls: { googleUnlink: "loading" } });
  await googleRow.getByRole("button", { name: "Disconnect Google" }).click();

  await expect.element(status).toHaveTextContent(sendingText);
  expect(status.element().textContent).toBe(sendingText);
});

test("while the ways in are checked the value is not read; the text is written when the rows show", async () => {
  await applyAccountMock({ waysIn: "loading" });
  const { screen, googleRow, onRead } = await renderAfterTrip("cancelled");

  await expect.element(screen.getByText(waysInCheckingText)).toBeVisible();
  await waitForArrival();
  expect(onRead).not.toHaveBeenCalled();
  expect(screen.getByText(connectTexts.cancelled).elements()).toHaveLength(0);

  resetMockScenarios();

  await expect.element(googleRow.getByRole("status")).toHaveTextContent(connectTexts.cancelled);
  await expect.poll(() => onRead.mock.calls).toHaveLength(1);
});

test("after the ways in could not be read, the text is written when 'Try again' succeeds", async () => {
  await applyAccountMock({ waysIn: "failed" });
  const { waysIn, googleRow, onRead } = await renderAfterTrip("connected");
  await expect.element(waysIn.getByRole("alert")).toHaveTextContent(failedText);
  await waitForArrival();
  expect(onRead).not.toHaveBeenCalled();
  await applyAccountMock({ waysIn: "both" });

  await waysIn.getByRole("button", { name: tryAgainLabel }).click();

  await expect.element(googleRow.getByRole("status")).toHaveTextContent(connectTexts.connected);
  await expect.poll(() => onRead.mock.calls).toHaveLength(1);
  expect(waysIn.getByRole("alert").elements()).toHaveLength(0);
});

test("the text of a failed connect has a Spanish version of its own", async () => {
  const { googleRow } = await renderAfterTrip("failed");
  await expect.element(googleRow.getByRole("alert")).toHaveTextContent(connectTexts.failed);

  await setLanguage("es");

  await expect
    .element(page.getByRole("group", { name: "Google" }).getByRole("alert"))
    .toHaveTextContent("No se pudo conectar Google. Vuelve a intentarlo.");
});

test("a failed connect writes nothing when the account has Google by now, and the value is read once", async () => {
  await applyAccountMock({ waysIn: "both" });
  const parts = await renderAfterTrip("failed");

  await expect.element(parts.googleRow.getByText("Connected", { exact: true })).toBeVisible();
  await expectReadAndNothingWritten(parts);
});

test("the result of a connect follows the language", async () => {
  await applyAccountMock({ waysIn: "both" });
  const { googleRow } = await renderAfterTrip("connected");
  const status = googleRow.getByRole("status");
  await expect.element(status).toHaveTextContent(connectTexts.connected);

  const statusElement = status.element();

  await setLanguage("es");

  await expect.poll(() => statusElement.textContent).toBe(spanishConnectedText);
});
