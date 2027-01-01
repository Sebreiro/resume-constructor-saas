import type { QueryClient } from "@tanstack/react-query";
import { expect, onTestFinished, test, vi } from "vitest";
import { page } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  libraryQueryOptions,
  libraryReads,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sessionQueryOptions,
} from "@/api";
import type { AccountSessionMock, LibraryMockAnswer } from "@/api";
import { setLanguage } from "@/shared/i18n";
import {
  expectRequestProblem,
  expectRetryStaysInPlace,
  expectRunningRequest,
  mockedRequestKindCases,
  renderScreen,
  requestKindCases,
} from "@/shared/testing";
import { LibraryLoad } from "./library-load";
import { LibraryScreen } from "./library-screen";

const loadingText = "Loading your library…";

const sentence =
  "Enter your experience here once. Each item has its own Save button, and nothing is saved before you press it.";

const failedText = "The server failed to answer. Try again.";

const sessionPath = "/api/account/session";

const sessionKey = sessionQueryOptions().queryKey;

const libraryKey = libraryQueryOptions().queryKey;

/**
 * The widest a text of the block is, in pixels.
 */
const columnPx = 560;

/**
 * How long a test waits before it counts the requests that arrived, so a request that should not have been sent
 * would have reached the mock worker.
 */
const arrivalMs = 100;

const waitForArrival = (): Promise<void> =>
  new Promise((resolve) => {
    setTimeout(resolve, arrivalMs);
  });

/**
 * Renders the library page and gives a test the parts of its load block.
 *
 * @param session - What the route of the session answers.
 * @param library - What the route of the library answers; an empty library when absent.
 * @returns The page, the query client, the title, the button "Try again", and the readers of the busy block, of the
 * alert, of the headings under the title and of the texts of the status elements.
 */
const renderLoad = async (session: AccountSessionMock, library: LibraryMockAnswer = "empty") => {
  await applyAccountMock({ session });
  await applyLibraryMock({ library });
  const { screen, queryClient } = await renderScreen(<LibraryScreen />, { path: "/library" });
  const { container } = screen;

  return {
    screen,
    queryClient,
    title: screen.getByRole("heading", { level: 1, name: "Your library", exact: true }),
    tryAgain: screen.getByRole("button", { name: "Try again", exact: true }),
    busyBlock: () => page.elementLocator(container.querySelector("[aria-busy]") ?? container),
    alertElement: () => container.querySelector("[role='alert']"),
    headingsNow: () => [...container.querySelectorAll("h2, h3")].map(({ textContent }) => textContent),
    statusTexts: () => [...container.querySelectorAll("[role='status']")].map(({ textContent }) => textContent),
  };
};

/**
 * Renders the page with one request that fails and waits for the failure.
 *
 * @param failing - Which request fails.
 * @returns The parts of the page, with the alert and "Try again" on it.
 */
const renderFailed = async (failing: "session" | "library") => {
  const parts = await (failing === "session" ? renderLoad("failed") : renderLoad("signed-in", "failed"));
  await expect.element(parts.screen.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(parts.tryAgain).toHaveAttribute("aria-disabled", "false");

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
    fetchSpy.mock.calls.filter(([input]) =>
      (input instanceof Request ? input.url : String(input)).endsWith(sessionPath),
    ).length;
};

/**
 * Puts a failure into the query that loads the code of the editor, as a file that did not arrive leaves it.
 *
 * @param queryClient - The query client of the page.
 */
const failEditor = (queryClient: QueryClient): void => {
  queryClient
    .getQueryCache()
    .find({ queryKey: ["formatted-text-editor"] })
    ?.setState({
      data: undefined,
      status: "error",
      error: new TypeError("Failed to fetch dynamically imported module"),
      fetchStatus: "idle",
      errorUpdateCount: 1,
    });
};

test("shows one loading text while the session and then the library is asked, and no heading", async () => {
  const { screen, queryClient, title, tryAgain, busyBlock, alertElement, headingsNow, statusTexts } = await renderLoad(
    "loading",
    "loading",
  );
  await expect.element(title).toBeVisible();
  const status = screen.getByRole("status").element();
  expect(statusTexts()).toEqual([loadingText]);
  expect(libraryReads()).toBe(0);

  await applyAccountMock({ session: "signed-in" });
  queryClient.setQueryData(sessionKey, { state: "SignedIn", email: "ada@example.test", language: "en" });
  await expect.poll(libraryReads).toBe(1);

  expect(statusTexts()).toEqual([loadingText]);
  expect(screen.getByRole("status").element()).toBe(status);
  expect(status.getAttribute("data-tone")).toBe("progress");
  await expect.element(busyBlock()).toHaveAttribute("aria-busy", "true");
  expect([headingsNow(), alertElement(), tryAgain.elements()]).toEqual([[], null, []]);
  const top = status.getBoundingClientRect().top;
  expect(top - screen.getByText(sentence).element().getBoundingClientRect().bottom).toBeCloseTo(24, 0);
});

test("leaves focus alone on a first load, and the block leaves", async () => {
  const { headingsNow, statusTexts, busyBlock, screen } = await renderLoad("signed-in");

  await expect.poll(headingsNow).toEqual(["Profile", "Contacts", "Work experience"]);

  expect(document.activeElement).toBe(document.body);
  expect(statusTexts()).toEqual([]);
  expect(busyBlock().element()).toBe(screen.container);
});

test.for(requestKindCases)("a load that failed with the kind $kind shows its text and 'Try again'", async (row) => {
  const onTryAgain = vi.fn<() => void>();
  const { screen } = await renderScreen(
    <LibraryLoad failure={row.error} failedTimes={1} isAsking={false} onTryAgain={onTryAgain} />,
    { path: "/library" },
  );

  await expectRequestProblem(screen, row);
  await screen.getByRole("button", { name: "Try again", exact: true }).click();

  expect(screen.getByRole("status").element().textContent).toBe("");
  expect(onTryAgain).toHaveBeenCalledOnce();
});

test.for(mockedRequestKindCases)(
  "a library request of the kind $kind never looks like an empty library",
  async (row) => {
    const { screen, headingsNow, tryAgain } = await renderLoad("signed-in", row.answer);

    await expectRequestProblem(screen, row);

    await expect.element(tryAgain).toBeVisible();
    expect(headingsNow()).toEqual([]);
    expect(screen.getByText(/yet\./u).elements()).toHaveLength(0);
  },
);

test("asks the session again when its request failed, then the library, and moves focus to the title", async () => {
  const { title, tryAgain, busyBlock, screen, headingsNow } = await renderFailed("session");
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: "loading" });
  const sessionRequests = countSessionRequests();

  await tryAgain.click();
  await expect.poll(libraryReads).toBe(1);

  await expectRunningRequest({ block: busyBlock(), button: tryAgain, text: loadingText });
  await expect.element(tryAgain).toHaveFocus();
  await expect.element(screen.getByText(/Trace ID:/u)).toBeVisible();
  releaseHeldLibraryRequests();
  await expect.element(title).toHaveFocus();
  expect(headingsNow()).toHaveLength(3);
  expect(tryAgain.elements()).toHaveLength(0);
  expect([sessionRequests(), libraryReads()]).toEqual([1, 1]);
});

test("asks the library alone when the library request failed, and moves focus to the title", async () => {
  const { title, tryAgain, headingsNow } = await renderFailed("library");
  await applyLibraryMock({ library: mockFilledLibrary });
  const sessionRequests = countSessionRequests();

  await tryAgain.click();

  await expect.element(title).toHaveFocus();
  expect(headingsNow()).toHaveLength(3);
  await waitForArrival();
  expect([sessionRequests(), libraryReads()]).toEqual([0, 2]);
});

test.for(["session", "library"] as const)(
  "the button and the trace id line stay in place while the %s is asked again",
  async (failing) => {
    const { tryAgain } = await renderFailed(failing);
    await applyAccountMock({ session: failing === "session" ? "loading" : "signed-in" });
    await applyLibraryMock({ library: "loading" });

    await expectRetryStaysInPlace(tryAgain, loadingText);

    await expect.element(tryAgain).toHaveFocus();
  },
);

test("two presses on 'Try again' in one tick send one request, and so does a press while it runs", async () => {
  const { tryAgain, busyBlock } = await renderFailed("library");
  await applyLibraryMock({ library: "loading" });
  const button = tryAgain.element();

  button.dispatchEvent(new MouseEvent("click", { bubbles: true }));
  button.dispatchEvent(new MouseEvent("click", { bubbles: true }));
  await expectRunningRequest({ block: busyBlock(), button: tryAgain, text: loadingText });
  await tryAgain.click({ force: true });
  await waitForArrival();

  expect(libraryReads()).toBe(2);
});

test("a second failure is a new alert, and focus stays on the button", async () => {
  const { screen, tryAgain, alertElement } = await renderFailed("library");
  const firstAlert = alertElement();

  await tryAgain.click();

  await expect.poll(() => [null, firstAlert].includes(alertElement())).toBe(false);
  await expect.element(screen.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(tryAgain).toHaveFocus();
});

test("the library waits for the code of the editor, and 'Try again' loads that alone when it failed", async () => {
  const { screen, queryClient, title, tryAgain, headingsNow } = await renderLoad("signed-in");
  await expect.poll(headingsNow).toHaveLength(3);

  failEditor(queryClient);
  await expect.element(screen.getByRole("alert")).toHaveTextContent(failedText);
  expect(headingsNow()).toEqual([]);
  await tryAgain.click();

  await expect.element(title).toHaveFocus();
  expect(headingsNow()).toHaveLength(3);
  expect(libraryReads()).toBe(1);
});

test("a library that could not be read again is not shown any more", async () => {
  const { screen, queryClient, headingsNow, tryAgain } = await renderLoad("signed-in", mockFilledLibrary);
  await expect.poll(headingsNow).toHaveLength(3);
  await applyLibraryMock({ library: "failed" });

  await queryClient.invalidateQueries({ queryKey: libraryKey });

  await expect.element(screen.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(tryAgain).toBeVisible();
  expect(headingsNow()).toEqual([]);
});

test("a signed-out answer shows the title and the sentence only, and no library is asked", async () => {
  const { screen, queryClient, statusTexts } = await renderLoad("signed-out");

  await expect.poll(() => queryClient.getQueryData(sessionKey)).toEqual({ state: "SignedOut" });
  await waitForArrival();

  expect(screen.container.querySelector("section")?.textContent).toBe(`Your library${sentence}`);
  expect(statusTexts()).toEqual([]);
  expect(libraryReads()).toBe(0);
});

test.for(["en", "es"] as const)("the texts of the block wrap inside 560 px and at 320 px in %s", async (language) => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1280, 900);
  await setLanguage(language);
  const { screen } = await renderLoad("signed-in", "invalid-response");
  const alert = screen.getByRole("alert");
  await expect.element(alert).toBeVisible();
  const block = screen.container.querySelector("[aria-busy]");

  expect(block?.getBoundingClientRect().width).toBeLessThanOrEqual(columnPx);
  await page.viewport(320, 700);

  expect(alert.element().scrollWidth).toBeLessThanOrEqual(alert.element().clientWidth);
  expect(alert.element().getBoundingClientRect().right).toBeLessThanOrEqual(320);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
});
