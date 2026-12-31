import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { ApiHttpError } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { InboxView } from "./inbox-view";
import type { InboxViewProps } from "./inbox-view";
import { expectRequestProblem, expectRunningRequest, requestKindCases } from "./screen-cases";
import { renderScreen } from "./screen-harness";

const address = "ada@example.test";
const helpText = "Nothing arrived? Wait a minute, check the spam folder, or send the e-mail again.";
const sendAgainLabel = "Send the e-mail again";
const otherAddressLabel = "Use another address";
const signInLabel = "Go to sign in";
const sendingText = "Sending…";
const rateLimitedText = "Too many attempts. Wait a few minutes and try again.";
const rateLimitedTraceId = "00-inbox-view-trace-07";
const narrowWidth = 320;

/**
 * The title of the view in each interface language.
 */
const titles = { en: "Check your inbox", es: "Revisa tu bandeja de entrada" } as const;

const resetTail = "The link works once and for a limited time.";

/**
 * The two kinds of the view, each with its text for an address and the text of a sent e-mail.
 */
const kindCases = [
  {
    kind: "verify",
    textOf: (email: string) => `We sent an e-mail to ${email}. Open the link in it to continue.`,
    sentText:
      "Done. If the address still needs verifying, a new e-mail is on its way. E-mails are sent at most once a minute.",
  },
  {
    kind: "reset",
    textOf: (email: string) => `If ${email} has an account, we sent it a link to set a new password. ${resetTail}`,
    sentText:
      "Done. If the address has an account, a new e-mail is on its way. E-mails are sent at most once a minute.",
  },
] as const;

/**
 * Renders the view at the sign-up page with a call and a handler of the test, and gives a test its parts.
 *
 * @param props - The props a test sets itself; the verification kind and a call that goes well when it sets none.
 * @returns The page, the router, the call, the handler, the two buttons, the busy block, the status element and
 * the alerts.
 */
const renderView = async (props: Partial<InboxViewProps> = {}) => {
  const sendAgain = vi.fn<InboxViewProps["sendAgain"]>(() => Promise.resolve());
  const onOtherAddress = vi.fn<InboxViewProps["onOtherAddress"]>();
  const { screen, router } = await renderScreen(
    <InboxView address={address} kind="verify" sendAgain={sendAgain} onOtherAddress={onOtherAddress} {...props} />,
    { path: "/sign-up" },
  );
  const sendButton = screen.getByRole("button", { name: sendAgainLabel, exact: true });

  return {
    screen,
    router,
    sendAgain,
    onOtherAddress,
    sendButton,
    otherButton: screen.getByRole("button", { name: otherAddressLabel, exact: true }),
    block: () => page.elementLocator(sendButton.element().parentElement ?? screen.container),
    status: screen.getByRole("status"),
    alert: screen.getByRole("alert"),
  };
};

/**
 * A call that runs until the test ends it, counted.
 *
 * @returns The call, and the function that makes it go well.
 */
const heldCall = () => {
  const held = { release: (): void => undefined };
  const call = vi.fn<InboxViewProps["sendAgain"]>(
    () =>
      new Promise<void>((resolve) => {
        held.release = resolve;
      }),
  );

  return {
    call,
    release: (): void => {
      held.release();
    },
  };
};

/**
 * A call that goes wrong with the given error, counted.
 *
 * @param error - What the call rejects with.
 * @returns The call.
 */
const failingCall = (error: Error) => vi.fn<InboxViewProps["sendAgain"]>(() => Promise.reject(error));

/**
 * The error of a request the server refused because of too many attempts: a problem with its code and a trace id.
 *
 * @returns The error the api module rejects with.
 */
const tooManyAttempts = (): ApiHttpError =>
  new ApiHttpError(429, { traceId: rateLimitedTraceId, code: "RateLimited", errors: [] });

const boxOf = (element: Element): DOMRect => element.getBoundingClientRect();

test.for(kindCases)(
  "the $kind view shows its title, the text with the address, the help text, two buttons and the link to sign-in",
  async ({ kind, textOf }) => {
    const { screen, sendAgain, sendButton, otherButton, block, status, alert } = await renderView({ kind });
    const otherTexts = kindCases.filter((row) => row.kind !== kind).map((row) => row.textOf(address));

    await expect.element(screen.getByRole("heading", { level: 1, name: titles.en, exact: true })).toBeVisible();
    await expect.element(screen.getByText(textOf(address), { exact: true })).toBeVisible();
    await expect.element(screen.getByText(helpText, { exact: true })).toBeVisible();
    await expect.element(sendButton).toHaveAttribute("aria-disabled", "false");
    await expect.element(otherButton).toBeVisible();
    await expect.element(block()).toHaveAttribute("aria-busy", "false");
    await expect
      .element(screen.getByRole("link", { name: signInLabel, exact: true }))
      .toHaveAttribute("href", "/sign-in");
    expect(screen.getByRole("button").elements()).toHaveLength(2);
    expect(otherTexts.filter((text) => screen.container.textContent.includes(text))).toEqual([]);
    expect(status.element().textContent).toBe("");
    expect(alert.elements()).toHaveLength(0);
    expect(sendAgain).not.toHaveBeenCalled();
  },
);

test("in a wide window the sent text stays within 560 px, as the sentences above it", async () => {
  onTestFinished(async () => {
    await page.viewport(414, 896);
  });
  await page.viewport(1280, 800);
  const { sendButton, status } = await renderView();

  await sendButton.click();

  await expect.element(status).toHaveTextContent(kindCases[0].sentText);
  expect(boxOf(status.element()).width).toBeLessThanOrEqual(560);
});

test("an address with markup is shown as text", async () => {
  const markup = '<img src="x" alt="planted">ada@example.test';
  const { screen } = await renderView({ address: markup });

  await expect.element(screen.getByText(kindCases[0].textOf(markup), { exact: true })).toBeVisible();
  expect(screen.container.querySelector("img")).toBeNull();
});

test("at 320 px a long address breaks in the text column, with no scroll bar, and the buttons wrap", async () => {
  onTestFinished(async () => {
    await page.viewport(414, 896);
  });
  const longAddress = `${"a-very-long-name-of-a-mailbox".repeat(6)}@example.test`;
  await page.viewport(narrowWidth, 700);
  const { screen } = await renderView({ address: longAddress });

  for (const language of ["en", "es"] as const) {
    await setLanguage(language);
    await expect.element(screen.getByRole("heading", { level: 1, name: titles[language], exact: true })).toBeVisible();
    const text = screen.getByText(longAddress, { exact: false }).element();
    const [firstButton, secondButton] = screen.getByRole("button").elements();

    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(narrowWidth);
    expect(boxOf(text).right).toBeLessThanOrEqual(narrowWidth);
    expect(text.scrollWidth).toBeLessThanOrEqual(text.clientWidth);
    expect(boxOf(secondButton ?? text).top).toBeGreaterThanOrEqual(boxOf(firstButton ?? text).bottom);
  }
});

test.for(kindCases)(
  "'Send the e-mail again' of the $kind view shows 'Sending…' then its sent text in the one status element",
  async ({ kind, sentText }) => {
    const { call, release } = heldCall();
    const { screen, sendButton, status, alert } = await renderView({ kind, sendAgain: call });

    await sendButton.click();
    await expect.poll(() => status.element().textContent).toBe(sendingText);
    expect(call).toHaveBeenCalledTimes(1);
    release();

    await expect.poll(() => status.element().textContent).toBe(sentText);
    expect(screen.getByRole("status").elements()).toHaveLength(1);
    expect(alert.elements()).toHaveLength(0);
    expect(call).toHaveBeenCalledTimes(1);
  },
);

test("while the call runs the block is busy, the button keeps focus and a second press starts nothing", async () => {
  const { call } = heldCall();
  const { sendButton, otherButton, block } = await renderView({ sendAgain: call });

  await sendButton.click();
  await expectRunningRequest({ block: block(), button: sendButton });
  await sendButton.click({ force: true });
  await userEvent.keyboard("{Enter}");

  await expectRunningRequest({ block: block(), button: sendButton });
  await expect.element(sendButton).toHaveFocus();
  await expect.element(otherButton).not.toHaveAttribute("aria-disabled", "true");
  expect(call).toHaveBeenCalledTimes(1);
});

test.for(kindCases)(
  "'too many attempts' in the $kind view shows its text as an alert with no trace id line",
  async ({ kind }) => {
    const sendAgain = failingCall(tooManyAttempts());
    const { screen, sendButton, block, status, alert } = await renderView({ kind, sendAgain });

    await sendButton.click();

    await expect.element(alert).toHaveTextContent(rateLimitedText);
    await expect.element(block()).toHaveAttribute("aria-busy", "false");
    await expect.element(sendButton).toHaveAttribute("aria-disabled", "false");
    expect(alert.elements()).toHaveLength(1);
    expect(status.element().textContent).toBe("");
    expect(screen.container.textContent).not.toContain("Trace ID");
    expect(screen.container.textContent).not.toContain(rateLimitedTraceId);
  },
);

test.for(requestKindCases)(
  "the request kind $kind shows its text, with the trace id line when there is a trace id",
  async (row) => {
    const { screen, sendButton, block, status } = await renderView({ sendAgain: failingCall(row.error) });

    await sendButton.click();

    await expectRequestProblem(screen, row);
    await expect.element(block()).toHaveAttribute("aria-busy", "false");
    expect(status.element().textContent).toBe("");
  },
);

test("the same problem twice is two alert elements", async () => {
  const sendAgain = failingCall(tooManyAttempts());
  const { sendButton, alert } = await renderView({ sendAgain });

  await sendButton.click();
  await expect.element(alert).toHaveTextContent(rateLimitedText);
  const [firstAlert] = alert.elements();
  await sendButton.click();

  await expect.poll(() => sendAgain.mock.calls).toHaveLength(2);
  await expect.element(alert).toHaveTextContent(rateLimitedText);
  expect(alert.elements()).toHaveLength(1);
  expect(alert.elements()[0]).not.toBe(firstAlert);
  expect(firstAlert?.isConnected).toBe(false);
});

test("'Use another address' calls its handler and starts no call", async () => {
  const { otherButton, onOtherAddress, sendAgain } = await renderView();

  await otherButton.click();

  expect(onOtherAddress).toHaveBeenCalledTimes(1);
  expect(sendAgain).not.toHaveBeenCalled();
});

test("the link goes to the sign-in page", async () => {
  const { screen, router } = await renderView();

  await screen.getByRole("link", { name: signInLabel, exact: true }).click();

  await expect.element(screen.getByText("/sign-in", { exact: true })).toBeVisible();
  expect(router.state.location.pathname).toBe("/sign-in");
});
