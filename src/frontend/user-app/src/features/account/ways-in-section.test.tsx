import { focusManager } from "@tanstack/react-query";
import { StrictMode } from "react";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { applyAccountMock, mockProviderAddress, resetMockScenarios, sentAccountRequests } from "@/api";
import type { AccountMock, AccountWaysInMock } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { expectRequestProblem, expectRunningRequest, mockedRequestKindCases, requestTests } from "@/shared/testing";
import { expectRetryStaysInPlace, renderScreen, renderScreenOfTrip } from "@/shared/testing";
import { WaysInSection } from "./ways-in-section";

/**
 * The English texts the tests look for.
 */
const texts = {
  title: "Ways to sign in",
  checking: "Checking your ways to sign in…",
  password: "Password",
  google: "Google",
  set: "Set",
  notSet: "Not set",
  connected: "Connected",
  notConnected: "Not connected",
  remove: "Remove password",
  add: "Add a password",
  connect: "Connect Google",
  disconnect: "Disconnect Google",
  field: "New password",
  tryAgain: "Try again",
  sending: "Sending…",
  opening: "Opening Google…",
  onlyWayIn: "The password is your only way to sign in. Connect Google first, and then you can remove it.",
  googleOnly: "Google is your only way to sign in. Add a password first, and then you can disconnect it.",
  saved: "Your password is saved. You can now sign in with it. Your other devices are signed out.",
  removed: "Your password is removed. From now on, sign in with Google. Your other devices are signed out.",
  disconnected: "Google is disconnected. From now on, sign in with your password. Your other devices are signed out.",
  lastWayIn: "This is your only way to sign in, so it cannot be removed. Add another way first.",
  alreadySet:
    "This account already has a password, so no new one was saved. To change it, sign out and ask for a new one on " +
    "the sign-in page.",
  alreadyConnected:
    "A Google account is already connected to this account. Disconnect it first to connect another one.",
  rateLimited: "Too many attempts. Wait a few minutes and try again.",
  failed: "The server failed to answer. Try again.",
  offline: "The app cannot reach the server. Check your connection and try again.",
  unreadable: "The server sent an answer the app cannot read. Reload the page and try again.",
} as const;

/**
 * The trace id line under a refusal of a call mock that the section has no text of its own for.
 */
const refusedTraceLine = "Trace ID: 00-mock-trace-02";

const traceIdPattern = /Trace ID:/u;

const mockAddress = "ada@example.test";

const goodPassword = "a password of the section test";

const waysInPath = "/api/account/sign-in-methods";

/**
 * How long a test waits before it counts the requests that arrived, so a request that should not have been sent
 * would have reached the mock worker.
 */
const arrivalMs = 100;

/**
 * Counts the ways-in requests the page sends from now on.
 *
 * @returns A function that reads the count.
 */
const countWaysInRequests = (): (() => number) => {
  const sending = vi.spyOn(window, "fetch");
  onTestFinished(() => {
    sending.mockRestore();
  });

  return () => sending.mock.calls.filter(([sent]) => sent instanceof Request && sent.url.endsWith(waysInPath)).length;
};

/**
 * Renders the section alone, as the loaded account page shows it, with a stand-in for the move to the provider,
 * and gives a test its parts.
 *
 * @param waysIn - What the ways-in route answers.
 * @param calls - What the calls answer, when a test needs another answer than success.
 * @returns The section, its heading, its two groups, the controls of the two rows and the stand-in.
 */
const renderSection = async (waysIn: AccountWaysInMock, calls: AccountMock["calls"] = {}) => {
  await applyAccountMock({ waysIn, calls });
  const { screen, leave } = await renderScreenOfTrip(<WaysInSection email={mockAddress} />, { path: "/account" });
  const section = screen.getByRole("region", { name: texts.title });
  const password = section.getByRole("group", { name: texts.password, exact: true });
  const google = section.getByRole("group", { name: texts.google, exact: true });

  return {
    section,
    password,
    google,
    leave,
    heading: section.getByRole("heading", { level: 2, name: texts.title }),
    field: password.getByLabelText(texts.field, { exact: true }),
    addButton: password.getByRole("button", { name: texts.add }),
    removeButton: password.getByRole("button", { name: texts.remove }),
    connectButton: google.getByRole("button", { name: texts.connect }),
    disconnectButton: google.getByRole("button", { name: texts.disconnect }),
    tryAgain: section.getByRole("button", { name: texts.tryAgain }),
    statusTexts: () =>
      section
        .getByRole("status")
        .elements()
        .map((status) => status.textContent),
  };
};

type SectionParts = Awaited<ReturnType<typeof renderSection>>;

/**
 * The name of a button of a row among the parts of the section.
 */
type RowButton = "addButton" | "removeButton" | "connectButton" | "disconnectButton";

/**
 * Renders the section, lets a test get its row ready, and presses one button of a row.
 *
 * @param waysIn - What the ways-in route answers when the section is rendered.
 * @param button - The button to press.
 * @param calls - What the calls answer.
 * @param waysInAfter - What the ways-in route answers from the press on; as before when absent.
 * @param prepare - What happens before the press; a wait for the button when absent.
 * @returns The parts of the section, and a reader of the ways-in requests since the press.
 */
const pressInSection = async (
  waysIn: AccountWaysInMock,
  button: RowButton,
  calls: AccountMock["calls"] = {},
  waysInAfter?: AccountWaysInMock,
  prepare: (parts: SectionParts) => Promise<void> = (parts) => expect.element(parts[button]).toBeVisible(),
) => {
  const parts = await renderSection(waysIn, calls);
  await prepare(parts);
  if (waysInAfter !== undefined) {
    await applyAccountMock({ waysIn: waysInAfter });
  }
  const waysInRequests = countWaysInRequests();
  await parts[button].click();

  return { ...parts, waysInRequests };
};

/**
 * Renders the section of an account with Google alone, types a good password and presses "Add a password".
 *
 * @param calls - What the calls answer.
 * @param waysInAfter - What the ways-in route answers from the press on; as before when absent.
 * @returns The parts of the section.
 */
const addAPassword = (calls?: AccountMock["calls"], waysInAfter?: AccountWaysInMock) =>
  pressInSection("google-only", "addButton", calls, waysInAfter, ({ field }) => field.fill(goodPassword));

/**
 * Renders the section of an account with both ways in and presses "Remove password".
 *
 * @param calls - What the calls answer.
 * @param waysInAfter - What the ways-in route answers from the press on; as before when absent.
 * @returns The parts of the section.
 */
const removeThePassword = (calls?: AccountMock["calls"], waysInAfter?: AccountWaysInMock) =>
  pressInSection("both", "removeButton", calls, waysInAfter);

/**
 * Renders the section of an account with a password alone and presses "Connect Google".
 *
 * @param calls - What the calls answer.
 * @param waysInAfter - What the ways-in route answers from the press on; as before when absent.
 * @returns The parts of the section.
 */
const connectGoogle = (calls?: AccountMock["calls"], waysInAfter?: AccountWaysInMock) =>
  pressInSection("password-only", "connectButton", calls, waysInAfter);

/**
 * Renders the section of an account with both ways in and presses "Disconnect Google".
 *
 * @param calls - What the calls answer.
 * @param waysInAfter - What the ways-in route answers from the press on; as before when absent.
 * @returns The parts of the section.
 */
const disconnectGoogle = (calls?: AccountMock["calls"], waysInAfter?: AccountWaysInMock) =>
  pressInSection("both", "disconnectButton", calls, waysInAfter);

/**
 * Renders the section of an account with Google alone, adds a password, lets another tab remove it, and presses
 * "Disconnect Google", which the server refuses: the answer after the refusal is the first that tells this page.
 *
 * @returns The parts of the section, with the refusal in the Google row.
 */
const disconnectAfterAnotherTab = async () => {
  const parts = await addAPassword();
  await expect.element(parts.password.getByRole("status")).toHaveTextContent(texts.saved);
  await applyAccountMock({ waysIn: "google-only", calls: { googleUnlink: "LastSignInMethod" } });
  await parts.disconnectButton.click();
  await expect.element(parts.google.getByRole("alert")).toHaveTextContent(texts.lastWayIn);
  return parts;
};

/**
 * Reads the trace id lines the section shows.
 *
 * @param section - The section.
 * @returns The text of each line.
 */
const traceLinesOf = (section: Locator): readonly (string | null)[] =>
  section
    .getByText(traceIdPattern)
    .elements()
    .map((line) => line.textContent);

/**
 * Reads the alerts the section shows.
 *
 * @param section - The section.
 * @returns The text of each alert, in the order of the page.
 */
const alertTextsOf = (section: Locator): readonly (string | null)[] =>
  section
    .getByRole("alert")
    .elements()
    .map((alert) => alert.textContent);

/**
 * Reads whether each button of the section waits or is unavailable.
 *
 * @param section - The section.
 * @returns The `aria-disabled` value of each button, in the order of the page.
 */
const waitingOf = (section: Locator): readonly (string | null)[] =>
  section
    .getByRole("button")
    .elements()
    .map((button) => button.getAttribute("aria-disabled"));

/**
 * The two refusals every change of the section shows the same way: a reached limit with its own text, and a code
 * the section has no text for with the failed text and the trace id line.
 */
const refusalsWithoutRead = [
  { name: "too many attempts", answer: "RateLimited", text: texts.rateLimited, traceLines: [] },
  {
    name: "a code with no text here",
    answer: "GoogleSignUpExpired",
    text: texts.failed,
    traceLines: [refusedTraceLine],
  },
] as const;

/**
 * The two removals of a way in, each with its button, its row, the other row, the ways in that leave it as the only
 * way in, and the sentence of its unavailable button.
 */
const removals = [
  {
    operation: "removePassword",
    button: "removeButton",
    row: "password",
    otherRow: "google",
    onlyWayIn: "password-only",
    sentence: texts.onlyWayIn,
  },
  {
    operation: "googleUnlink",
    button: "disconnectButton",
    row: "google",
    otherRow: "password",
    onlyWayIn: "google-only",
    sentence: texts.googleOnly,
  },
] as const;

/**
 * Measures the room between two parts of the section that sit one under the other.
 *
 * @param upper - The part above.
 * @param lower - The part below.
 * @returns The distance from the bottom edge of the upper part to the top edge of the lower one, in pixels.
 */
const roomBetween = (upper: Locator, lower: Locator): number =>
  lower.element().getBoundingClientRect().top - upper.element().getBoundingClientRect().bottom;

const afterArrival = async (): Promise<void> => {
  const pressedAt = performance.now();
  await vi.waitUntil(() => performance.now() - pressedAt >= arrivalMs);
};

test("while the ways in are not known: the heading, one checking line under it, and no row", async () => {
  const { section, heading } = await renderSection("loading");
  const status = section.getByRole("status");

  await expect.element(status).toHaveTextContent(texts.checking);
  await expect.element(status).toHaveAttribute("data-tone", "progress");
  await expect.element(heading).toBeVisible();
  expect(section.element().tagName).toBe("SECTION");
  expect(heading.element().tabIndex).toBe(-1);
  expect([getComputedStyle(heading.element()).fontSize, getComputedStyle(heading.element()).fontWeight]).toEqual([
    "15px",
    "700",
  ]);
  expect(status.elements()).toHaveLength(1);
  expect(roomBetween(heading, status)).toBeCloseTo(16, 1);
  expect(section.getByRole("group").elements()).toHaveLength(0);
  expect(section.getByRole("button").elements()).toHaveLength(0);
  expect(section.getByRole("alert").elements()).toHaveLength(0);
});

test.for([
  {
    waysIn: "password-only",
    password: texts.set,
    google: texts.notConnected,
    controls: [texts.remove, texts.connect],
    waiting: ["true", "false"],
  },
  {
    waysIn: "google-only",
    password: texts.notSet,
    google: texts.connected,
    controls: [texts.add, texts.disconnect],
    waiting: ["false", "true"],
  },
  {
    waysIn: "both",
    password: texts.set,
    google: texts.connected,
    controls: [texts.remove, texts.disconnect],
    waiting: ["false", "false"],
  },
] as const)("the ways in $waysIn: Password then Google, each a group with its state and its control", async (row) => {
  const { section, heading, password, google, statusTexts } = await renderSection(row.waysIn);

  await expect.element(password.getByText(row.password, { exact: true })).toBeVisible();
  await expect.element(google.getByText(row.google, { exact: true })).toBeVisible();
  await expect.element(section).toHaveAttribute("aria-busy", "false");
  expect(section.getByRole("group").elements()).toEqual([password.element(), google.element()]);
  expect(
    section
      .getByRole("button")
      .elements()
      .map((button) => button.textContent),
  ).toEqual(row.controls);
  expect(waitingOf(section)).toEqual(row.waiting);
  expect(statusTexts()).toEqual(["", ""]);
  expect(section.getByText(texts.checking).elements()).toHaveLength(0);
  expect(roomBetween(heading, password)).toBeCloseTo(16, 1);
  expect(roomBetween(password, google)).toBeCloseTo(24, 1);
});

test.for(removals)(
  "the only way in ($onlyWayIn) cannot be removed: its button is unavailable, takes focus and sends nothing",
  async (removal) => {
    const parts = await renderSection(removal.onlyWayIn);
    const button = parts[removal.button];

    await expect.element(button).toHaveAttribute("aria-disabled", "true");
    await expect.element(button).toHaveAccessibleDescription(removal.sentence);
    await button.click({ force: true });
    await expect.element(button).toHaveFocus();
    await userEvent.keyboard("{Enter}");
    await afterArrival();

    expect(sentAccountRequests()).toEqual([]);
    expect(parts[removal.row].getByRole("status").element().textContent).toBe("");
  },
);

test.for(mockedRequestKindCases)(
  "the ways-in request failed with the kind $kind: its text as an alert, the trace id line when there is one, " +
    "'Try again', and no row",
  async (row) => {
    const { section, tryAgain } = await renderSection(row.answer);

    await expectRequestProblem(section, row);
    await expect.element(tryAgain).toHaveAttribute("aria-disabled", "false");
    await expect.element(section).toHaveAttribute("aria-busy", "false");
    expect(section.getByRole("group").elements()).toHaveLength(0);
    expect(section.getByRole("alert").elements()).toHaveLength(1);
    expect(roomBetween(section.getByRole("alert"), tryAgain)).toBeGreaterThanOrEqual(16);
  },
);

test("'Try again' asks the ways in again: the button waits, and a second press sends nothing", async () => {
  const { section, tryAgain } = await renderSection("invalid-response");
  await expect.element(tryAgain).toBeVisible();
  await applyAccountMock({ waysIn: "loading" });
  const waysInRequests = countWaysInRequests();

  await tryAgain.click();
  await expectRunningRequest({ block: section, button: tryAgain, text: texts.checking });
  await expect.poll(waysInRequests).toBe(1);
  await tryAgain.click({ force: true });
  await userEvent.keyboard("{Enter}");
  await afterArrival();

  await expectRunningRequest({ block: section, button: tryAgain, text: texts.checking });
  await expect.element(tryAgain).toHaveFocus();
  expect(waysInRequests()).toBe(1);
  expect(section.getByRole("alert").elements()).toHaveLength(0);
});

test("'Try again' stays in its place while the ways in are asked again: the trace id line stays above it", async () => {
  const { tryAgain } = await renderSection("failed");
  await expect.element(tryAgain).toBeVisible();
  await applyAccountMock({ waysIn: "loading" });

  await expectRetryStaysInPlace(tryAgain, texts.checking);
});

test("when 'Try again' succeeds the rows show, the heading has focus and no result text is written", async () => {
  const { section, heading, tryAgain, password, google, statusTexts } = await renderSection("offline");
  await expect.element(tryAgain).toBeVisible();
  await applyAccountMock({ waysIn: "google-only" });

  await tryAgain.click();

  await expect.element(password.getByText(texts.notSet, { exact: true })).toBeVisible();
  await expect.element(google.getByText(texts.connected, { exact: true })).toBeVisible();
  await expect.element(heading).toHaveFocus();
  await expect.element(tryAgain).not.toBeInTheDocument();
  expect(statusTexts()).toEqual(["", ""]);
  expect(section.getByRole("alert").elements()).toHaveLength(0);
});

test("when 'Try again' fails again, a new alert element is shown and the button works again", async () => {
  const { section, tryAgain } = await renderSection("invalid-response");
  await expect.element(section.getByRole("alert")).toHaveTextContent(texts.unreadable);
  const firstAlert = section.getByRole("alert").element();

  await tryAgain.click();

  await expect.poll(() => section.getByRole("alert").elements().includes(firstAlert)).toBe(false);
  await expect.element(section.getByRole("alert")).toHaveTextContent(texts.unreadable);
  await expect.element(tryAgain).toHaveAttribute("aria-disabled", "false");
  await expect.element(tryAgain).toHaveFocus();
  expect(section.getByRole("group").elements()).toHaveLength(0);
});

test("adding a password sends it once; then 'Set', the result with the green dot, focus on the heading", async () => {
  const { section, heading, password, field, removeButton, waysInRequests } = await addAPassword();
  const status = password.getByRole("status");

  await expect.element(status).toHaveTextContent(texts.saved);
  await expect.element(status).toHaveAttribute("data-tone", "success");
  await expect.element(password.getByText(texts.set, { exact: true })).toBeVisible();
  await expect.element(removeButton).toHaveAttribute("aria-disabled", "false");
  await expect.element(heading).toHaveFocus();
  await expect.element(field).not.toBeInTheDocument();
  await expect.element(section).toHaveAttribute("aria-busy", "false");
  expect(sentAccountRequests()).toEqual([{ operation: "setPassword", body: { newPassword: goodPassword } }]);
  expect(waysInRequests()).toBe(1);
  expect(section.element().innerHTML).not.toContain(goodPassword);
});

test("removing the password takes one press: then 'Not set' with the form, the result and the heading", async () => {
  const { heading, password, field, addButton, removeButton, waysInRequests } = await removeThePassword();
  const status = password.getByRole("status");

  await expect.element(status).toHaveTextContent(texts.removed);
  await expect.element(status).toHaveAttribute("data-tone", "success");
  await expect.element(password.getByText(texts.notSet, { exact: true })).toBeVisible();
  await expect.element(field).toHaveValue("");
  await expect.element(addButton).toHaveAttribute("aria-disabled", "false");
  await expect.element(heading).toHaveFocus();
  await expect.element(removeButton).not.toBeInTheDocument();
  expect(sentAccountRequests()).toEqual([{ operation: "removePassword", body: undefined }]);
  expect(waysInRequests()).toBe(1);
});

test("after an accepted change the row keeps its look and its waiting button until the ways in are read", async () => {
  const { section, password, field, addButton } = await addAPassword({}, "loading");
  await expect.poll(() => sentAccountRequests()).toHaveLength(1);
  await afterArrival();

  await expectRunningRequest({ block: section, button: addButton });
  await expect.element(password.getByText(texts.notSet, { exact: true })).toBeVisible();
  await expect.element(field).toHaveValue(goodPassword);
  expect(section.getByText(texts.saved).elements()).toHaveLength(0);

  resetMockScenarios();

  await expect.element(password.getByRole("status")).toHaveTextContent(texts.saved);
  await expect.element(password.getByText(texts.set, { exact: true })).toBeVisible();
});

test("when the ways in cannot be read after a change, the failed block takes the place of the rows", async () => {
  const { section, heading, password, tryAgain } = await addAPassword({}, "invalid-response");

  await expect.element(section.getByRole("alert")).toHaveTextContent(texts.unreadable);
  await expect.element(heading).toHaveFocus();
  await expect.element(tryAgain).toHaveAttribute("aria-disabled", "false");
  expect(section.getByRole("group").elements()).toHaveLength(0);
  expect(section.getByText(texts.notSet).elements()).toHaveLength(0);
  expect(section.getByText(texts.saved).elements()).toHaveLength(0);

  await applyAccountMock({ waysIn: "both" });
  await tryAgain.click();

  await expect.element(password.getByText(texts.set, { exact: true })).toBeVisible();
  expect(section.getByText(texts.saved).elements()).toHaveLength(0);
  expect(password.getByRole("status").element().textContent).toBe("");
  expect(section.getByRole("alert").elements()).toHaveLength(0);
});

test("two presses on 'Try again' in one tick, after a change left old ways in, ask for the ways in once", async () => {
  const { section, tryAgain, waysInRequests } = await addAPassword({}, "invalid-response");
  await expect.element(tryAgain).toBeVisible();
  await applyAccountMock({ waysIn: "loading" });
  const askedBefore = waysInRequests();

  for (const press of [1, 2]) {
    tryAgain.element().dispatchEvent(new MouseEvent("click", { bubbles: true, detail: press }));
  }

  await expectRunningRequest({ block: section, button: tryAgain, text: texts.checking });
  await expect.poll(waysInRequests).toBe(askedBefore + 1);
  await afterArrival();
  expect(waysInRequests() - askedBefore).toBe(1);
});

test("an account that has a password by now: the text of the code, no trace id line, the rows read again", async () => {
  const { section, heading, password, removeButton, waysInRequests } = await addAPassword(
    { setPassword: "PasswordAlreadySet" },
    "both",
  );

  await expect.element(password.getByRole("alert")).toHaveTextContent(texts.alreadySet);
  await expect.element(password.getByText(texts.set, { exact: true })).toBeVisible();
  await expect.element(removeButton).toHaveAttribute("aria-disabled", "false");
  await expect.element(heading).toHaveFocus();
  expect(section.getByText(traceIdPattern).elements()).toHaveLength(0);
  expect(section.getByRole("alert").elements()).toHaveLength(1);
  expect(waysInRequests()).toBe(1);
});

test.for(removals)(
  "the last way in cannot be removed ($operation): the text of the code, the rows read again, focus on the button",
  async (removal) => {
    const parts = await pressInSection(
      "both",
      removal.button,
      { [removal.operation]: "LastSignInMethod" },
      removal.onlyWayIn,
    );
    const button = parts[removal.button];

    await expect.element(parts[removal.row].getByRole("alert")).toHaveTextContent(texts.lastWayIn);
    await expect.element(button).toHaveAttribute("aria-disabled", "true");
    await expect.element(button).toHaveAccessibleDescription(removal.sentence);
    await expect.element(button).toHaveFocus();
    expect(traceLinesOf(parts.section)).toEqual([]);
    expect(parts.section.getByRole("alert").elements()).toHaveLength(1);
    expect(parts.waysInRequests()).toBe(1);
  },
);

test.for(removals)(
  "while a $operation runs, 'Sending…' is in the message of its row and every button of the section waits",
  async (removal) => {
    const parts = await pressInSection("both", removal.button, { [removal.operation]: "loading" });

    await expect.element(parts[removal.row].getByRole("status")).toHaveTextContent(texts.sending);
    await expect.element(parts.section).toHaveAttribute("aria-busy", "true");
    await expect.poll(() => sentAccountRequests()).toHaveLength(1);
    await parts[removal.otherRow].getByRole("button").click({ force: true });
    await afterArrival();

    expect(waitingOf(parts.section)).toEqual(["true", "true"]);
    expect(parts[removal.otherRow].getByRole("status").element().textContent).toBe("");
    expect(sentAccountRequests()).toEqual([{ operation: removal.operation, body: undefined }]);
  },
);

test.for([
  ...refusalsWithoutRead,
  {
    name: "a field error of another field",
    answer: [{ field: "email", code: "Required" }],
    text: texts.failed,
    traceLines: [refusedTraceLine],
  },
] as const)(
  "$name: its text in the row, the ways in not asked again, the password still in the field",
  async ({ answer, text, traceLines }) => {
    const { section, password, field, addButton, waysInRequests } = await addAPassword({ setPassword: answer });

    await expect.element(password.getByRole("alert")).toHaveTextContent(text);
    await expect.element(addButton).toHaveAttribute("aria-disabled", "false");
    await expect.element(field).toHaveValue(goodPassword);
    await expect.element(section).toHaveAttribute("aria-busy", "false");
    expect(traceLinesOf(section)).toEqual(traceLines);
    expect(waysInRequests()).toBe(0);
  },
);

test("'Connect Google' sends the start with the purpose Connect and no return path, and the rows wait", async () => {
  const { section, google, connectButton, leave } = await connectGoogle({ googleStart: "loading" });

  await expectRunningRequest({ block: section, button: connectButton, text: texts.opening });
  await expect.poll(() => sentAccountRequests()).toEqual([{ operation: "googleStart", body: { purpose: "Connect" } }]);
  await connectButton.click({ force: true });
  await userEvent.keyboard("{Enter}");
  await afterArrival();

  await expect.element(connectButton).toHaveFocus();
  expect(google.getByRole("status").element().textContent).toBe(texts.opening);
  expect(waitingOf(section)).toEqual(["true", "true"]);
  expect(sentAccountRequests()).toHaveLength(1);
  expect(leave).not.toHaveBeenCalled();
});

test("the app leaves for the answered address once and the row keeps waiting; shown again, it is at rest", async () => {
  const { section, google, connectButton, leave, waysInRequests } = await connectGoogle();

  await expect.poll(() => leave.mock.calls).toEqual([[mockProviderAddress]]);
  await afterArrival();
  await expectRunningRequest({ block: section, button: connectButton, text: texts.opening });
  window.dispatchEvent(new PageTransitionEvent("pageshow", { persisted: false }));
  await afterArrival();
  await expect.element(section).toHaveAttribute("aria-busy", "true");

  window.dispatchEvent(new PageTransitionEvent("pageshow", { persisted: true }));

  await expect.element(section).toHaveAttribute("aria-busy", "false");
  await expect.element(connectButton).toHaveAttribute("aria-disabled", "false");
  await expect.element(connectButton).toHaveFocus();
  expect(google.getByRole("status").element().textContent).toBe("");
  expect(leave).toHaveBeenCalledExactlyOnceWith(mockProviderAddress);
  expect(sentAccountRequests()).toHaveLength(1);
  expect(waysInRequests()).toBe(0);
});

test.for(refusalsWithoutRead)(
  "a connect refused with $name: its text in the Google row, the ways in not asked again, the button keeps focus",
  async ({ answer, text, traceLines }) => {
    const { section, google, connectButton, leave, waysInRequests } = await connectGoogle({ googleStart: answer });

    await expect.element(google.getByRole("alert")).toHaveTextContent(text);
    await expect.element(connectButton).toHaveAttribute("aria-disabled", "false");
    await expect.element(connectButton).toHaveFocus();
    expect(traceLinesOf(section)).toEqual(traceLines);
    expect(section.getByRole("alert").elements()).toHaveLength(1);
    expect(waysInRequests()).toBe(0);
    expect(leave).not.toHaveBeenCalled();
  },
);

test.for([
  {
    name: "still without Google",
    waysInAfter: "password-only",
    state: texts.notConnected,
    control: texts.connect,
    outcome: "no text, because the row says the opposite",
    alerts: [],
  },
  {
    name: "with Google by now",
    waysInAfter: "both",
    state: texts.connected,
    control: texts.disconnect,
    outcome: "the text of the code",
    alerts: [texts.alreadyConnected],
  },
] as const)(
  "a Google account is already connected, the ways in read again $name: $outcome, no trace id line",
  async ({ waysInAfter, state, control, alerts }) => {
    const { section, google, leave, waysInRequests } = await connectGoogle(
      { googleStart: "GoogleAlreadyConnected" },
      waysInAfter,
    );

    await expect.poll(waysInRequests).toBe(1);
    await expect.element(section).toHaveAttribute("aria-busy", "false");
    await expect.element(google.getByText(state, { exact: true })).toBeVisible();
    await expect.element(google.getByRole("button", { name: control })).toHaveAttribute("aria-disabled", "false");
    expect(alertTextsOf(section)).toEqual(alerts);
    expect(google.getByRole("status").element().textContent).toBe("");
    expect(traceLinesOf(section)).toEqual([]);
    expect(waysInRequests()).toBe(1);
    expect(leave).not.toHaveBeenCalled();
  },
);

test("after 'Google is already connected' focus stays on the button while the row keeps its control", async () => {
  const { section, connectButton, waysInRequests } = await connectGoogle({ googleStart: "GoogleAlreadyConnected" });

  await expect.poll(waysInRequests).toBe(1);
  await expect.element(section).toHaveAttribute("aria-busy", "false");
  await expect.element(connectButton).toHaveFocus();
});

test("after 'Google is already connected' focus goes to the heading when the row's control changed", async () => {
  const { google, heading } = await connectGoogle({ googleStart: "GoogleAlreadyConnected" }, "both");

  await expect.element(google.getByRole("alert")).toHaveTextContent(texts.alreadyConnected);
  await expect.element(heading).toHaveFocus();
});

test.for(mockedRequestKindCases)(
  "a googleStart request of the kind $kind shows its text in the Google row, and the button is the retry",
  async (row) => {
    const { google, connectButton, leave } = await connectGoogle({ googleStart: row.answer });

    await expectRequestProblem(google, row);
    await expect.element(connectButton).toHaveAttribute("aria-disabled", "false");
    await expect.element(connectButton).toHaveFocus();
    await applyAccountMock({ calls: { googleStart: "ok" } });
    await userEvent.keyboard("{Enter}");

    await expect.element(google.getByRole("status")).toHaveTextContent(texts.opening);
    expect(google.getByRole("alert").elements()).toHaveLength(0);
    await expect.poll(() => leave.mock.calls).toEqual([[mockProviderAddress]]);
  },
);

test("one press disconnects Google: then 'Not connected', 'Connect Google', the result, the heading", async () => {
  const { heading, google, connectButton, disconnectButton, waysInRequests } = await disconnectGoogle();
  const status = google.getByRole("status");

  await expect.element(status).toHaveTextContent(texts.disconnected);
  await expect.element(status).toHaveAttribute("data-tone", "success");
  await expect.element(google.getByText(texts.notConnected, { exact: true })).toBeVisible();
  await expect.element(connectButton).toHaveAttribute("aria-disabled", "false");
  await expect.element(heading).toHaveFocus();
  await expect.element(disconnectButton).not.toBeInTheDocument();
  expect(sentAccountRequests()).toEqual([{ operation: "googleUnlink", body: undefined }]);
  expect(waysInRequests()).toBe(1);
});

test("the result of a disconnect leaves when 'Connect Google' starts its request", async () => {
  const { google, connectButton, leave } = await disconnectGoogle();
  await expect.element(google.getByRole("status")).toHaveTextContent(texts.disconnected);

  await connectButton.click();

  await expect.poll(() => leave.mock.calls).toEqual([[mockProviderAddress]]);
  expect(google.getByRole("status").element().textContent).toBe(texts.opening);
  expect(sentAccountRequests().map(({ operation }) => operation)).toEqual(["googleUnlink", "googleStart"]);
});

test("a request of one row leaves the message of the other row as it was", async () => {
  const { password, google, removeButton, disconnectButton } = await removeThePassword({
    removePassword: "RateLimited",
    googleUnlink: "offline",
  });
  await expect.element(password.getByRole("alert")).toHaveTextContent(texts.rateLimited);

  await disconnectButton.click();
  await expect.element(google.getByRole("alert")).toHaveTextContent(texts.offline);
  await expect.element(password.getByRole("alert")).toHaveTextContent(texts.rateLimited);
  await applyAccountMock({ calls: { removePassword: "loading" } });
  await removeButton.click();

  await expect.element(password.getByRole("status")).toHaveTextContent(texts.sending);
  await expect.element(google.getByRole("alert")).toHaveTextContent(texts.offline);
  expect(password.getByRole("alert").elements()).toHaveLength(0);
});

test("a password removed in another tab: the next answer takes 'Your password is saved' from its row", async () => {
  const { password, google } = await disconnectAfterAnotherTab();

  await expect.element(password.getByText(texts.notSet, { exact: true })).toBeVisible();
  expect(password.getByRole("status").element().textContent).toBe("");
  expect(google.getByRole("alert").elements()).toHaveLength(1);
});

test("a password added after a refused disconnect takes 'your only way to sign in' from the other row", async () => {
  const { password, google, field, addButton, disconnectButton, section } = await pressInSection(
    "both",
    "disconnectButton",
    { googleUnlink: "LastSignInMethod" },
    "google-only",
  );
  await expect.element(google.getByRole("alert")).toHaveTextContent(texts.lastWayIn);

  await field.fill(goodPassword);
  await addButton.click();

  await expect.element(password.getByRole("status")).toHaveTextContent(texts.saved);
  await expect.element(disconnectButton).toHaveAttribute("aria-disabled", "false");
  expect(google.getByRole("status").element().textContent).toBe("");
  expect(alertTextsOf(section)).toEqual([]);
});

test("a message that left does not come back when a later answer would make it true again", async () => {
  const { password, google, heading, field, addButton, removeButton } = await disconnectAfterAnotherTab();
  await applyAccountMock({ waysIn: "both", calls: { setPassword: "PasswordAlreadySet" } });
  await field.fill(goodPassword);
  await addButton.click();
  await expect.element(password.getByRole("alert")).toHaveTextContent(texts.alreadySet);
  expect(google.getByRole("alert").elements()).toHaveLength(0);
  await applyAccountMock({ waysIn: "google-only", calls: { removePassword: "LastSignInMethod" } });

  await removeButton.click();

  await expect.element(password.getByText(texts.notSet, { exact: true })).toBeVisible();
  await expect.element(heading).toHaveFocus();
  expect(google.getByRole("alert").elements()).toHaveLength(0);
  expect(password.getByRole("alert").elements()).toHaveLength(0);
});

test("a result that is still true stays when the other row changes a way in", async () => {
  const { password, google, disconnectButton } = await addAPassword();
  await expect.element(password.getByRole("status")).toHaveTextContent(texts.saved);

  await disconnectButton.click();

  await expect.element(google.getByRole("status")).toHaveTextContent(texts.disconnected);
  expect(password.getByRole("status").element().textContent).toBe(texts.saved);
});

test("a field error of the server for the new password shows on the field, with the server's number", async () => {
  const errors = [{ field: "newPassword", code: "TooShort", limit: 16 }] as const;
  const { section, password, field } = await addAPassword({ setPassword: errors });

  await expect.element(password.getByText("The password needs 16 characters or more.", { exact: true })).toBeVisible();
  await expect.element(field).toHaveFocus();
  await expect.element(field).toHaveValue(goodPassword);
  expect(section.getByRole("alert").elements()).toHaveLength(0);
  expect(section.getByText(traceIdPattern).elements()).toHaveLength(0);
});

test("the row's message leaves when the row starts a new request, and the button is the retry", async () => {
  const { section, password, field, addButton } = await addAPassword({ setPassword: "offline" });
  await expect.element(password.getByRole("alert")).toHaveTextContent(texts.offline);
  await expect.element(addButton).toHaveAttribute("aria-disabled", "false");
  await expect.element(field).toHaveValue(goodPassword);
  await applyAccountMock({ calls: { setPassword: "loading" } });

  await addButton.click();

  await expectRunningRequest({ block: section, button: addButton });
  await expect.poll(() => sentAccountRequests()).toHaveLength(2);
  expect(section.getByRole("alert").elements()).toHaveLength(0);
});

requestTests({
  operation: "setPassword",
  start: async () => {
    const { section, addButton } = await addAPassword();
    return { block: section, button: addButton, submitAgain: () => addButton.click({ force: true }) };
  },
});

requestTests({
  operation: "removePassword",
  start: async () => {
    const { section, removeButton } = await removeThePassword();
    return { block: section, button: removeButton, submitAgain: () => removeButton.click({ force: true }) };
  },
});

requestTests({
  operation: "googleUnlink",
  start: async () => {
    const { section, disconnectButton: button } = await disconnectGoogle();
    return { block: section, button, submitAgain: () => button.click({ force: true }) };
  },
});

test("a section the development build mounts twice asks once, and not again when the window gets focus", async () => {
  onTestFinished(() => {
    focusManager.setFocused(undefined);
  });
  await applyAccountMock({ waysIn: "both" });
  const waysInRequests = countWaysInRequests();
  const strictSection = (
    <StrictMode>
      <WaysInSection email={mockAddress} />
    </StrictMode>
  );

  const { screen } = await renderScreen(strictSection, { path: "/account" });
  await expect.element(screen.getByText(texts.connected, { exact: true })).toBeVisible();
  focusManager.setFocused(false);
  focusManager.setFocused(true);
  await afterArrival();

  expect(waysInRequests()).toBe(1);
});

test("in a wide window the section is 560 px wide, and the sentence of the only way in wraps inside it", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1280, 900);
  const { section, password } = await renderSection("password-only");
  const sentence = password.getByText(texts.onlyWayIn, { exact: true });

  await expect.element(sentence).toBeVisible();
  const { width, right } = section.element().getBoundingClientRect();
  expect(width).toBe(560);
  expect(sentence.element().getBoundingClientRect().right).toBeLessThanOrEqual(right);
  expect(sentence.element().scrollWidth).toBeLessThanOrEqual(sentence.element().clientWidth);
});

test.for(["google-only", "password-only"] as const)(
  "the section of the ways in %s does not scroll sideways at 320 px in Spanish, each button on one line",
  async (waysIn) => {
    onTestFinished(() => page.viewport(414, 896));
    const { section } = await renderSection(waysIn);
    await expect.element(section.getByRole("button").first()).toBeVisible();
    const sectionElement = section.element();

    await setLanguage("es");
    await page.viewport(320, 700);

    await expect.element(page.getByRole("heading", { level: 2, name: "Formas de iniciar sesión" })).toBeVisible();
    const buttons = [...sectionElement.querySelectorAll("button")];
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
    expect(sectionElement.scrollWidth).toBeLessThanOrEqual(sectionElement.clientWidth);
    expect(buttons.map((button) => button.getBoundingClientRect().height)).toEqual([40, 40]);
    expect(buttons.filter((button) => button.scrollWidth > button.clientWidth)).toEqual([]);
  },
);

test("in a wide window a long problem of the Google row wraps inside the 560 px of the section", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1280, 900);
  const { section, google } = await connectGoogle({ googleStart: "GoogleAlreadyConnected" }, "both");
  const alert = google.getByRole("alert");

  await expect.element(alert).toHaveTextContent(texts.alreadyConnected);
  const box = alert.element().getBoundingClientRect();
  expect(box.right).toBeLessThanOrEqual(section.element().getBoundingClientRect().right);
  expect(box.width).toBeLessThanOrEqual(560);
  expect(getComputedStyle(google.getByRole("button").element()).whiteSpace).toBe("nowrap");
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(1280);
});

test.for([
  {
    change: "an added password",
    press: () => addAPassword(),
    row: "password",
    text: texts.saved,
    spanish:
      "Tu contraseña está guardada. Ya puedes iniciar sesión con ella. Se cerró la sesión en tus otros dispositivos.",
  },
  {
    change: "a removed password",
    press: () => removeThePassword(),
    row: "password",
    text: texts.removed,
    spanish:
      "Tu contraseña se quitó. A partir de ahora, inicia sesión con Google. Se cerró la sesión en tus otros " +
      "dispositivos.",
  },
  {
    change: "a disconnected Google account",
    press: () => disconnectGoogle(),
    row: "google",
    text: texts.disconnected,
    spanish:
      "Google está desconectado. A partir de ahora, inicia sesión con tu contraseña. Se cerró la sesión en tus otros " +
      "dispositivos.",
  },
] as const)("the result of $change follows a change of the language", async ({ press, row, text, spanish }) => {
  const parts = await press();
  await expect.element(parts[row].getByRole("status")).toHaveTextContent(text);
  const status = parts[row].getByRole("status").element();

  await setLanguage("es");

  await expect.poll(() => status.textContent).toBe(spanish);
});

test("the section shows its texts in Spanish too", async () => {
  const { section } = await renderSection("google-only");
  await expect.element(section.getByText(texts.connected, { exact: true })).toBeVisible();

  await setLanguage("es");
  const spanishSection = page.getByRole("region", { name: "Formas de iniciar sesión" });

  await expect.element(spanishSection.getByRole("group", { name: "Contraseña", exact: true })).toBeVisible();
  await expect.element(spanishSection.getByRole("group", { name: "Google", exact: true })).toBeVisible();
  await expect.element(spanishSection.getByText("Conectado", { exact: true })).toBeVisible();
  await expect.element(spanishSection.getByText("No configurada", { exact: true })).toBeVisible();
});
