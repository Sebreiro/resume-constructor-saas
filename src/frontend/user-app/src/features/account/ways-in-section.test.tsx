import { focusManager } from "@tanstack/react-query";
import { StrictMode } from "react";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { applyAccountMock, resetMockScenarios, sentAccountRequests } from "@/api";
import type { AccountMock, AccountWaysInMock } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { expectRequestProblem, expectRunningRequest, mockedRequestKindCases, requestTests } from "./screen-cases";
import { renderScreen } from "./screen-harness";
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
  field: "New password",
  tryAgain: "Try again",
  onlyWayIn: "The password is your only way to sign in. Connect Google first, and then you can remove it.",
  saved: "Your password is saved. You can now sign in with it. Your other devices are signed out.",
  removed: "Your password is removed. From now on, sign in with Google. Your other devices are signed out.",
  lastWayIn: "This is your only way to sign in, so it cannot be removed. Add another way first.",
  alreadySet:
    "This account already has a password, so no new one was saved. To change it, sign out and ask for a new one on " +
    "the sign-in page.",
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
 * Renders the section alone, as the loaded account page shows it, and gives a test its parts.
 *
 * @param waysIn - What the ways-in route answers.
 * @param calls - What the calls answer, when a test needs another answer than success.
 * @returns The section, its heading, its two groups and the controls of the Password row.
 */
const renderSection = async (waysIn: AccountWaysInMock, calls: AccountMock["calls"] = {}) => {
  await applyAccountMock({ waysIn, calls });
  const { screen } = await renderScreen(<WaysInSection email={mockAddress} />, { path: "/account" });
  const section = screen.getByRole("region", { name: texts.title });
  const password = section.getByRole("group", { name: texts.password, exact: true });

  return {
    section,
    password,
    heading: section.getByRole("heading", { level: 2, name: texts.title }),
    google: section.getByRole("group", { name: texts.google, exact: true }),
    field: password.getByLabelText(texts.field, { exact: true }),
    addButton: password.getByRole("button", { name: texts.add }),
    removeButton: password.getByRole("button", { name: texts.remove }),
    tryAgain: section.getByRole("button", { name: texts.tryAgain }),
    statusTexts: () =>
      section
        .getByRole("status")
        .elements()
        .map((status) => status.textContent),
  };
};

/**
 * Renders the section of an account with Google alone, types a good password and presses "Add a password".
 *
 * @param calls - What the calls answer.
 * @param waysInAfter - What the ways-in route answers from the press on; as before when absent.
 * @returns The parts of the section.
 */
const addAPassword = async (calls: AccountMock["calls"] = {}, waysInAfter?: AccountWaysInMock) => {
  const parts = await renderSection("google-only", calls);
  await parts.field.fill(goodPassword);
  if (waysInAfter !== undefined) {
    await applyAccountMock({ waysIn: waysInAfter });
  }
  const waysInRequests = countWaysInRequests();
  await parts.addButton.click();

  return { ...parts, waysInRequests };
};

/**
 * Renders the section of an account with both ways in and presses "Remove password".
 *
 * @param calls - What the calls answer.
 * @param waysInAfter - What the ways-in route answers from the press on; as before when absent.
 * @returns The parts of the section.
 */
const removeThePassword = async (calls: AccountMock["calls"] = {}, waysInAfter?: AccountWaysInMock) => {
  const parts = await renderSection("both", calls);
  await expect.element(parts.removeButton).toBeVisible();
  if (waysInAfter !== undefined) {
    await applyAccountMock({ waysIn: waysInAfter });
  }
  const waysInRequests = countWaysInRequests();
  await parts.removeButton.click();

  return { ...parts, waysInRequests };
};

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
  { waysIn: "password-only", password: texts.set, google: texts.notConnected, control: texts.remove },
  { waysIn: "google-only", password: texts.notSet, google: texts.connected, control: texts.add },
  { waysIn: "both", password: texts.set, google: texts.connected, control: texts.remove },
] as const)("the ways in $waysIn: Password then Google, each a group with its state value", async (row) => {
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
  ).toEqual([row.control]);
  expect(statusTexts()).toEqual([""]);
  expect(section.getByText(texts.checking).elements()).toHaveLength(0);
  expect(roomBetween(heading, password)).toBeCloseTo(16, 1);
  expect(roomBetween(password, google)).toBeCloseTo(24, 1);
});

test("a password that is the only way in cannot be removed: the button is unavailable and sends nothing", async () => {
  const { removeButton, password } = await renderSection("password-only");

  await expect.element(removeButton).toHaveAttribute("aria-disabled", "true");
  await expect.element(removeButton).toHaveAccessibleDescription(texts.onlyWayIn);
  await removeButton.click({ force: true });
  await userEvent.keyboard("{Enter}");
  await afterArrival();

  expect(sentAccountRequests()).toEqual([]);
  expect(password.getByRole("status").element().textContent).toBe("");
});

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
  await tryAgain.click({ force: true });
  await userEvent.keyboard("{Enter}");
  await afterArrival();

  await expectRunningRequest({ block: section, button: tryAgain, text: texts.checking });
  await expect.element(tryAgain).toHaveFocus();
  expect(waysInRequests()).toBe(1);
  expect(section.getByRole("alert").elements()).toHaveLength(0);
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
  expect(statusTexts()).toEqual([""]);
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

test("the last way in cannot be removed: the text of the code, the rows read again, focus on the button", async () => {
  const { section, password, removeButton, waysInRequests } = await removeThePassword(
    { removePassword: "LastSignInMethod" },
    "password-only",
  );

  await expect.element(password.getByRole("alert")).toHaveTextContent(texts.lastWayIn);
  await expect.element(removeButton).toHaveAttribute("aria-disabled", "true");
  await expect.element(removeButton).toHaveAccessibleDescription(texts.onlyWayIn);
  await expect.element(removeButton).toHaveFocus();
  expect(section.getByText(traceIdPattern).elements()).toHaveLength(0);
  expect(waysInRequests()).toBe(1);
});

test.for([
  { name: "too many attempts", answer: "RateLimited", text: texts.rateLimited, traceLines: [] },
  {
    name: "a code with no text here",
    answer: "GoogleSignUpExpired",
    text: texts.failed,
    traceLines: [refusedTraceLine],
  },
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
    expect(
      section
        .getByText(traceIdPattern)
        .elements()
        .map((line) => line.textContent),
    ).toEqual(traceLines);
    expect(waysInRequests()).toBe(0);
  },
);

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
    await expect.element(section.getByRole("button")).toBeVisible();
    const sectionElement = section.element();

    await setLanguage("es");
    await page.viewport(320, 700);

    await expect.element(page.getByRole("heading", { level: 2, name: "Formas de iniciar sesión" })).toBeVisible();
    const button = sectionElement.querySelector("button");
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
    expect(sectionElement.scrollWidth).toBeLessThanOrEqual(sectionElement.clientWidth);
    expect(button?.getBoundingClientRect().height).toBe(40);
    expect(button?.scrollWidth).toBeLessThanOrEqual(button?.clientWidth ?? 0);
  },
);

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
