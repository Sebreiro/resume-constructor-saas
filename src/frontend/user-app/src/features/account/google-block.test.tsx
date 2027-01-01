import { StrictMode } from "react";
import type { ReactElement } from "react";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyAccountMock, mockProviderAddress, resetMockScenarios, sentAccountRequests } from "@/api";
import type { AccountOperationName } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { expectRequestProblem, expectRunningRequest, mockedRequestKindCases } from "@/shared/testing";
import { renderScreenOfTrip } from "@/shared/testing";
import { SignInScreen } from "./sign-in-screen";
import { SignUpScreen } from "./sign-up-screen";

/**
 * The English texts the tests look for.
 */
const texts = {
  or: "or",
  continue: "Continue with Google",
  opening: "Opening Google…",
  emailLabel: "E-mail address",
  passwordLabel: "Password",
  consent: "I accept the Terms of Service and the Privacy Policy. Both open in a new tab.",
  sendAgain: "Send the e-mail again",
  sending: "Sending…",
  inboxTitle: "Check your inbox",
  rateLimited: "Too many attempts. Wait a few minutes and try again.",
  failed: "The server failed to answer. Try again.",
} as const;

/**
 * The Spanish texts a test looks for after it switched the language.
 */
const spanish = {
  or: "o",
  continue: "Continuar con Google",
  offline: "La aplicación no puede conectarse con el servidor. Revisa tu conexión y vuelve a intentarlo.",
} as const;

/**
 * The room the design contract leaves above the word, above the button and above what follows the block, in pixels.
 */
const gapPx = 16;

/**
 * How long a page waits at most for the move to the provider, which the app document records.
 */
const moveWaitMs = 15_000;

const columnWidthPx = 400;

const narrowWidthPx = 320;

/**
 * What a test types into the password form: values the browser's checks and the mocked server accept.
 */
const typed = { email: "grace@example.test", password: "a password of the block test" } as const;

/**
 * One of the two pages that show the block.
 */
interface PageCase {
  /** The path of the page, which names it in a test title. */
  readonly name: "/sign-in" | "/sign-up";

  /** Makes the screen of the page, as the route's page component renders it. */
  readonly screenOf: () => ReactElement;

  /** The label of the submit button of the password form. */
  readonly submitLabel: string;

  /** The call of the password form. */
  readonly formOperation: Extract<AccountOperationName, "signIn" | "signUp">;

  /** Whether the password form has the consent box. */
  readonly hasConsent: boolean;

  /** What the start request of the page carries. */
  readonly startBody: unknown;

  /** Finds the first part of the page after the block: a link of Phase 2, or the line that holds it. */
  readonly afterBlock: (screen: Awaited<ReturnType<typeof renderScreenOfTrip>>["screen"]) => Element;
}

const signInPage: PageCase = {
  name: "/sign-in",
  screenOf: () => <SignInScreen returnTo="/account" />,
  submitLabel: "Sign in",
  formOperation: "signIn",
  hasConsent: false,
  startBody: { purpose: "SignIn", returnTo: "/account" },
  afterBlock: (screen) => screen.getByRole("link", { name: "Forgot your password?", exact: true }).element(),
};

const signUpPage: PageCase = {
  name: "/sign-up",
  screenOf: () => <SignUpScreen />,
  submitLabel: "Create account",
  formOperation: "signUp",
  hasConsent: true,
  startBody: { purpose: "SignIn" },
  afterBlock: (screen) => screen.getByText(/Already have an account\?/u).element(),
};

const pages: readonly PageCase[] = [signInPage, signUpPage];

const sentOf = (operation: AccountOperationName): readonly unknown[] =>
  sentAccountRequests().flatMap((request) => (request.operation === operation ? [request.body] : []));

/**
 * Waits 100 ms before a test counts the requests that arrived, so a request that should not have been sent would
 * have reached the mock worker.
 */
const waitForArrival = async (): Promise<void> => {
  await new Promise((resolve) => {
    setTimeout(resolve, 100);
  });
};

/**
 * Renders a screen with a stand-in for the move to the provider, so no test unloads the test page.
 *
 * @param element - The screen.
 * @param path - The path of its page.
 * @returns The page, the stand-in, the Google button, its block, and the readers of the block's message.
 */
const renderWithStandIn = async (element: ReactElement, path: string) => {
  const { screen, leave } = await renderScreenOfTrip(element, { path });
  const google = screen.getByRole("button", { name: texts.continue, exact: true });
  await expect.element(google).toBeVisible();
  const blockElement = google.element().parentElement ?? screen.container;

  return {
    screen,
    leave,
    google,
    blockElement,
    block: page.elementLocator(blockElement),
    statusElement: () => blockElement.querySelector("[role='status']"),
    alertTexts: () => [...blockElement.querySelectorAll("[role='alert']")].map((alert) => alert.textContent),
  };
};

/**
 * Renders one of the two pages and gives a test its parts.
 *
 * @param pageCase - The page.
 * @returns What {@link renderWithStandIn} returns, and the fields and the submit button of the password form.
 */
const renderPage = async (pageCase: PageCase) => {
  const parts = await renderWithStandIn(pageCase.screenOf(), pageCase.name);
  const { screen } = parts;

  return {
    ...parts,
    email: screen.getByRole("textbox", { name: texts.emailLabel, exact: true }),
    password: screen.getByLabelText(texts.passwordLabel, { exact: true }),
    consent: screen.getByRole("checkbox", { name: texts.consent, exact: true }),
    submit: screen.getByRole("button", { name: pageCase.submitLabel, exact: true }),
  };
};

type Parts = Awaited<ReturnType<typeof renderPage>>;

/**
 * Fills the password form with values the browser's checks and the mocked server accept, and presses Enter in the
 * e-mail field. It does not wait for the answer.
 *
 * @param parts - The parts of the page.
 * @param pageCase - The page.
 * @returns A promise that settles after the key press.
 */
const submitPasswordForm = async ({ email, password, consent }: Parts, pageCase: PageCase): Promise<void> => {
  await email.fill(typed.email);
  await password.fill(typed.password);
  if (pageCase.hasConsent) {
    await consent.click();
  }
  await email.click();
  await userEvent.keyboard("{Enter}");
};

/**
 * Renders one of the two pages and presses the Google button. It does not wait for the answer.
 *
 * @param pageCase - The page.
 * @returns The parts of the page.
 */
const pressGoogle = async (pageCase: PageCase) => {
  const parts = await renderPage(pageCase);

  await parts.google.click();

  return parts;
};

/**
 * Sets the width of the viewport for one test, renders one of the two pages with a start that gets no answer,
 * presses the Google button and waits for the problem under it.
 *
 * @param pageCase - The page.
 * @param widthPx - The width of the viewport.
 * @returns The parts of the page.
 */
const pressOfflineAt = async (pageCase: PageCase, widthPx: number) => {
  await page.viewport(widthPx, 800);
  onTestFinished(async () => {
    await page.viewport(414, 896);
  });
  await applyAccountMock({ calls: { googleStart: "offline" } });
  const parts = await pressGoogle(pageCase);
  await expect.element(parts.block.getByRole("alert")).toBeVisible();

  return parts;
};

/**
 * Reads the computed value of a colour token, as the browser writes a colour.
 *
 * @param token - The name of the custom property.
 * @returns The colour.
 */
const colourOf = (token: string): string => {
  const probe = document.createElement("span");
  probe.style.setProperty("color", `var(${token})`);
  document.body.append(probe);
  const { color } = getComputedStyle(probe);
  probe.remove();
  return color;
};

const follows = (later: Element, earlier: Element): boolean =>
  (earlier.compareDocumentPosition(later) & Node.DOCUMENT_POSITION_FOLLOWING) !== 0;

const gapBetween = (upper: Element, lower: Element): number =>
  lower.getBoundingClientRect().top - upper.getBoundingClientRect().bottom;

test.for(pages)("$name at rest: the word, then the tonal text button, with no message", async (pageCase) => {
  const { google, block, blockElement, statusElement, alertTexts } = await renderPage(pageCase);
  const word = block.getByText(texts.or, { exact: true });

  await expect.element(word).toBeVisible();
  await expect.element(google).toHaveAttribute("type", "button");
  await expect.element(google).toHaveAttribute("aria-disabled", "false");
  await expect.element(block).toHaveAttribute("aria-busy", "false");
  expect(word.element().tagName).toBe("P");
  const { fontSize, fontWeight, color } = getComputedStyle(word.element());
  expect({ fontSize, fontWeight, color }).toEqual({ fontSize: "13px", fontWeight: "400", color: colourOf("--muted") });
  expect(getComputedStyle(google.element()).backgroundColor).toBe(colourOf("--chip"));
  expect(google.element().childElementCount).toBe(0);
  expect(google.element().textContent).toBe(texts.continue);
  expect(blockElement.querySelectorAll("img, svg, picture, iframe, script")).toHaveLength(0);
  expect(statusElement()?.textContent).toBe("");
  expect(alertTexts()).toEqual([]);
  expect(document.activeElement).toBe(document.body);
  expect(sentAccountRequests()).toEqual([]);
});

test.for(pages)("$name: the block sits 16 px under the submit button and 16 px above the links", async (pageCase) => {
  const { screen, google, block, submit } = await renderPage(pageCase);
  const word = block.getByText(texts.or, { exact: true }).element();
  const next = pageCase.afterBlock(screen);

  expect(follows(word, submit.element())).toBe(true);
  expect(follows(google.element(), word)).toBe(true);
  expect(follows(next, google.element())).toBe(true);
  expect(gapBetween(submit.element(), word)).toBeCloseTo(gapPx, 1);
  expect(gapBetween(word, google.element())).toBeCloseTo(gapPx, 1);
  expect(gapBetween(google.element(), next)).toBeCloseTo(gapPx, 1);
});

test("the inbox view of /sign-up has neither the word nor the button", async () => {
  const parts = await renderPage(signUpPage);
  const { screen, google } = parts;

  await submitPasswordForm(parts, signUpPage);

  await expect.element(screen.getByRole("heading", { level: 1, name: texts.inboxTitle, exact: true })).toBeVisible();
  await expect.element(google).not.toBeInTheDocument();
  expect(screen.getByText(texts.or, { exact: true }).elements()).toHaveLength(0);
});

test.for(pages)("$name: a press sends the purpose and what the page holds to return to", async (pageCase) => {
  const { consent } = await pressGoogle(pageCase);

  await expect.poll(() => sentAccountRequests()).toEqual([{ operation: "googleStart", body: pageCase.startBody }]);
  expect(consent.elements().map((box) => box instanceof HTMLInputElement && box.checked)).toEqual(
    pageCase.hasConsent ? [false] : [],
  );
});

test.for([
  { name: "no return path sends the purpose alone", returnTo: undefined, body: { purpose: "SignIn" } },
  {
    name: "a return path of another site is sent as it is",
    returnTo: "https://elsewhere.example.test/account",
    body: { purpose: "SignIn", returnTo: "https://elsewhere.example.test/account" },
  },
] as const)("/sign-in with $name", async ({ returnTo, body }) => {
  const { google } = await renderWithStandIn(<SignInScreen returnTo={returnTo} />, "/sign-in");

  await google.click();

  await expect.poll(() => sentOf("googleStart")).toEqual([body]);
});

test.for(pages)(
  "$name: while the start runs the block shows it, and a second press sends nothing",
  async (pageCase) => {
    await applyAccountMock({ calls: { googleStart: "loading" } });
    const { google, block, submit, statusElement, leave } = await renderPage(pageCase);
    const statusBefore = statusElement();

    await google.click();
    await expectRunningRequest({ block, button: google, text: texts.opening });
    await expect.poll(() => sentOf("googleStart")).toHaveLength(1);
    await google.click({ force: true });
    await userEvent.keyboard("{Enter}");
    await waitForArrival();

    await expectRunningRequest({ block, button: google, text: texts.opening });
    await expect.element(google).toHaveFocus();
    await expect.element(submit).toHaveAttribute("aria-disabled", "true");
    await expect.element(submit).not.toHaveAttribute("disabled");
    expect(statusElement()).toBe(statusBefore);
    expect(statusElement()?.textContent).toBe(texts.opening);
    expect(sentOf("googleStart")).toHaveLength(1);
    expect(leave).not.toHaveBeenCalled();
  },
);

test.for(pages)("$name: while the start runs a submit of the password form sends nothing", async (pageCase) => {
  await applyAccountMock({ calls: { googleStart: "loading" } });
  const parts = await pressGoogle(pageCase);
  await expect.poll(() => sentOf("googleStart")).toHaveLength(1);

  await submitPasswordForm(parts, pageCase);
  await parts.submit.click({ force: true });
  await waitForArrival();

  await expect.element(parts.block).toHaveAttribute("aria-busy", "true");
  expect(sentOf(pageCase.formOperation)).toEqual([]);
  expect(parts.screen.getByText(texts.sending, { exact: true }).elements()).toHaveLength(0);
});

test("/sign-in: while the start runs 'Send the e-mail again' waits too, and a press sends nothing", async () => {
  await applyAccountMock({ calls: { signIn: "EmailNotVerified", googleStart: "loading" } });
  const parts = await renderPage(signInPage);
  const sendAgain = parts.screen.getByRole("button", { name: texts.sendAgain, exact: true });
  await submitPasswordForm(parts, signInPage);
  await expect.element(sendAgain).toBeVisible();

  await parts.google.click();
  await expect.element(sendAgain).toHaveAttribute("aria-disabled", "true");
  await sendAgain.click({ force: true });
  await waitForArrival();

  await expect.element(sendAgain).not.toHaveAttribute("disabled");
  expect(follows(parts.blockElement, sendAgain.element())).toBe(true);
  expect(gapBetween(sendAgain.element(), parts.blockElement)).toBeCloseTo(gapPx, 1);
  expect(sentOf("resendVerification")).toEqual([]);
  expect(sentOf("signIn")).toHaveLength(1);
});

test.for(pages)("$name: the app leaves for the answered address once, and the waiting look stays", async (pageCase) => {
  const { leave, google, block, submit } = await pressGoogle(pageCase);

  await expect.poll(() => leave.mock.calls).toEqual([[mockProviderAddress]]);
  await waitForArrival();

  await expectRunningRequest({ block, button: google, text: texts.opening });
  await expect.element(submit).toHaveAttribute("aria-disabled", "true");
  expect(leave).toHaveBeenCalledExactlyOnceWith(mockProviderAddress);
  expect(sentOf("googleStart")).toHaveLength(1);
});

test.for(pages)("$name: shown again from the history, the block is at rest and the button works", async (pageCase) => {
  const { leave, google, block, submit, statusElement } = await pressGoogle(pageCase);
  await expect.poll(() => leave.mock.calls).toHaveLength(1);

  window.dispatchEvent(new PageTransitionEvent("pageshow", { persisted: false }));
  await waitForArrival();
  await expect.element(block).toHaveAttribute("aria-busy", "true");
  window.dispatchEvent(new PageTransitionEvent("pageshow", { persisted: true }));

  await expect.element(block).toHaveAttribute("aria-busy", "false");
  await expect.element(google).toHaveAttribute("aria-disabled", "false");
  await expect.element(submit).toHaveAttribute("aria-disabled", "false");
  expect(statusElement()?.textContent).toBe("");
  await google.click();
  await expect.poll(() => leave.mock.calls).toEqual([[mockProviderAddress], [mockProviderAddress]]);
  expect(sentOf("googleStart")).toHaveLength(2);
});

test.for(pages)("$name: when the move does not happen the wait ends, and the button is the retry", async (pageCase) => {
  const { leave, google, block, submit, statusElement } = await renderPage(pageCase);
  vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"], shouldAdvanceTime: true });
  onTestFinished(() => {
    vi.useRealTimers();
  });
  await google.click();
  await expect.poll(() => leave.mock.calls).toHaveLength(1);

  vi.advanceTimersByTime(moveWaitMs / 2);
  await waitForArrival();
  await expectRunningRequest({ block, button: google, text: texts.opening });
  vi.advanceTimersByTime(moveWaitMs / 2);

  await expect.element(block).toHaveAttribute("aria-busy", "false");
  await expect.element(google).toHaveAttribute("aria-disabled", "false");
  await expect.element(submit).toHaveAttribute("aria-disabled", "false");
  await expect.element(google).toHaveFocus();
  expect(statusElement()?.textContent).toBe("");
  await userEvent.keyboard("{Enter}");
  await expect.poll(() => leave.mock.calls).toHaveLength(2);
});

test("an address the browser may not follow shows the failed text, and the button is the retry", async () => {
  const { leave, google, block, alertTexts } = await renderPage(signInPage);
  leave.mockImplementationOnce(() => {
    throw new Error("No page of a sign-in provider.");
  });

  await google.click();

  await expect.element(block.getByRole("alert")).toHaveTextContent(texts.failed);
  await expect.element(google).toHaveAttribute("aria-disabled", "false");
  expect(alertTexts()).toEqual([texts.failed]);
  await google.click();
  await expect.poll(() => leave.mock.calls).toHaveLength(2);
});

test.for(pages)("$name: a page that was left before the start answered is not pulled away", async (pageCase) => {
  await applyAccountMock({ calls: { googleStart: "loading" } });
  const { screen, leave } = await pressGoogle(pageCase);
  await expect.poll(() => sentOf("googleStart")).toHaveLength(1);

  await screen.unmount();
  resetMockScenarios();
  await waitForArrival();

  expect(leave).not.toHaveBeenCalled();
});

test("in the development build, which mounts a page twice, a press still leaves for the provider", async () => {
  const strictPage = <StrictMode>{signInPage.screenOf()}</StrictMode>;
  const { google, leave } = await renderWithStandIn(strictPage, signInPage.name);

  await google.click();

  await expect.poll(() => leave.mock.calls).toEqual([[mockProviderAddress]]);
});

/**
 * Expects the block after a start that failed: at rest, with its alert under the button, and the button as the
 * retry, which still has focus. Then it retries with Enter and expects the move to the provider.
 *
 * @param parts - The parts of the page.
 * @returns A promise that settles when the retry left for the provider.
 */
const expectRetry = async ({ leave, google, block, blockElement, submit, alertTexts }: Parts): Promise<void> => {
  const alert = blockElement.querySelector("[role='alert']") ?? blockElement;

  await expect.element(block).toHaveAttribute("aria-busy", "false");
  await expect.element(google).toHaveAttribute("aria-disabled", "false");
  await expect.element(google).toHaveFocus();
  await expect.element(submit).toHaveAttribute("aria-disabled", "false");
  expect(follows(alert, google.element())).toBe(true);
  expect(gapBetween(google.element(), alert)).toBeCloseTo(gapPx, 1);
  expect(leave).not.toHaveBeenCalled();

  await applyAccountMock({ calls: { googleStart: "ok" } });
  await userEvent.keyboard("{Enter}");

  await expect.poll(() => leave.mock.calls).toEqual([[mockProviderAddress]]);
  expect(alertTexts()).toEqual([]);
  expect(sentOf("googleStart")).toHaveLength(2);
};

for (const pageCase of pages) {
  test.for(mockedRequestKindCases)(
    `${pageCase.name}: a start of the kind $kind shows its text under the button, which is the retry`,
    async (row) => {
      await applyAccountMock({ calls: { googleStart: row.answer } });
      const parts = await pressGoogle(pageCase);

      await expectRequestProblem(parts.block, row);
      expect(parts.alertTexts()).toEqual([row.text]);
      expect(parts.screen.getByRole("alert").elements()).toHaveLength(1);
      await expectRetry(parts);
    },
  );

  test.for([
    { name: "too many attempts", answer: "RateLimited", text: texts.rateLimited, traceIdLines: [] },
    {
      name: "a locked client with a retry time",
      answer: { code: "RateLimited", retryAfterSeconds: 600 },
      text: texts.rateLimited,
      traceIdLines: [],
    },
    {
      name: "a code with no text",
      answer: "RequestHeaderMissing",
      text: texts.failed,
      traceIdLines: ["Trace ID: 00-mock-trace-02"],
    },
  ] as const)(`${pageCase.name}: $name shows its text under the button`, async ({ answer, text, traceIdLines }) => {
    await applyAccountMock({ calls: { googleStart: answer } });
    const parts = await pressGoogle(pageCase);

    await expect.element(parts.block.getByRole("alert")).toHaveTextContent(text);
    expect(parts.alertTexts()).toEqual([text]);
    expect(
      parts.screen
        .getByText(/Trace ID:/u)
        .elements()
        .map((line) => line.textContent),
    ).toEqual(traceIdLines);
    expect(parts.statusElement()?.textContent).toBe("");
    await expectRetry(parts);
  });
}

test.for(pages)(
  "$name: while the password form's request runs the Google button waits, and Enter in a field never presses it",
  async (pageCase) => {
    await applyAccountMock({ calls: { [pageCase.formOperation]: "loading" } });
    const parts = await renderPage(pageCase);
    const { google, block, leave, statusElement } = parts;

    await submitPasswordForm(parts, pageCase);
    await expect.element(google).toHaveAttribute("aria-disabled", "true");
    await expect.poll(() => sentOf(pageCase.formOperation)).toHaveLength(1);
    await google.click({ force: true });
    await waitForArrival();

    await expect.element(google).not.toHaveAttribute("disabled");
    await expect.element(block).toHaveAttribute("aria-busy", "false");
    expect(statusElement()?.textContent).toBe("");
    expect(sentOf("googleStart")).toEqual([]);
    expect(sentOf(pageCase.formOperation)).toHaveLength(1);
    expect(leave).not.toHaveBeenCalled();
  },
);

test.for(pages)("$name: the message of the block stays while the password form sends", async (pageCase) => {
  await applyAccountMock({ calls: { googleStart: "RateLimited", [pageCase.formOperation]: "loading" } });
  const parts = await pressGoogle(pageCase);
  await expect.element(parts.block.getByRole("alert")).toHaveTextContent(texts.rateLimited);

  await submitPasswordForm(parts, pageCase);

  await expect.element(parts.screen.getByText(texts.sending, { exact: true })).toBeVisible();
  await expect.element(parts.google).toHaveAttribute("aria-disabled", "true");
  expect(parts.alertTexts()).toEqual([texts.rateLimited]);
  expect(parts.statusElement()?.textContent).toBe("");
});

test.for(pages)("$name: the message of the password form stays while the start runs", async (pageCase) => {
  await applyAccountMock({ calls: { [pageCase.formOperation]: "RateLimited", googleStart: "loading" } });
  const parts = await renderPage(pageCase);
  await submitPasswordForm(parts, pageCase);
  await expect.element(parts.screen.getByRole("alert")).toHaveTextContent(texts.rateLimited);

  await parts.google.click();

  await expectRunningRequest({ block: parts.block, button: parts.google, text: texts.opening });
  expect(parts.screen.getByRole("alert").elements()).toHaveLength(1);
  expect(parts.alertTexts()).toEqual([]);
});

test.for(pages)("$name: the label stays on one line and the message wraps inside 400 px", async (pageCase) => {
  const { google, blockElement } = await pressOfflineAt(pageCase, 1280);
  const button = google.element();
  const alert = blockElement.querySelector("[role='alert']") ?? blockElement;
  await setLanguage("es");

  await expect.poll(() => alert.textContent).toBe(spanish.offline);
  await expect.poll(() => button.textContent).toBe(spanish.continue);
  const { whiteSpace, height } = getComputedStyle(button);

  expect({ whiteSpace, height }).toEqual({ whiteSpace: "nowrap", height: "40px" });
  expect(blockElement.getBoundingClientRect().width).toBeLessThanOrEqual(columnWidthPx);
  expect(alert.getBoundingClientRect().width).toBeLessThanOrEqual(columnWidthPx);
  expect(alert.getBoundingClientRect().height).toBeGreaterThan(button.getBoundingClientRect().height);
  expect(button.getBoundingClientRect().width).toBeLessThan(columnWidthPx);
});

test.for(pages)("$name at 320 px, in both languages, nothing forces a sideways scroll", async (pageCase) => {
  const { google, blockElement } = await pressOfflineAt(pageCase, narrowWidthPx);
  const button = google.element();

  for (const [language, label, word] of [
    ["en", texts.continue, texts.or],
    ["es", spanish.continue, spanish.or],
  ] as const) {
    await setLanguage(language);
    await expect.poll(() => button.textContent).toBe(label);

    expect(blockElement.querySelector("p")?.textContent).toBe(word);
    expect(getComputedStyle(button).height).toBe("40px");
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(narrowWidthPx);
    expect(blockElement.getBoundingClientRect().right).toBeLessThanOrEqual(narrowWidthPx);
    expect(button.getBoundingClientRect().right).toBeLessThanOrEqual(narrowWidthPx);
  }
});
