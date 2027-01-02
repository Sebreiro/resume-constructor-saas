import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import {
  applyAccountMock,
  mockPendingSignUpAddress,
  resetMockScenarios,
  sentAccountRequests,
  sessionQueryOptions,
} from "@/api";
import type { AccountCallAnswer, AccountMock } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { documentVersions } from "@/shared/legal";
import { expectRequestProblem, expectRunningRequest, mockedRequestKindCases, requestTests } from "@/shared/testing";
import { expectRetryStaysInPlace, renderScreen } from "@/shared/testing";
import { GoogleSignUpScreen } from "./google-sign-up-screen";

const pagePath = "/sign-up/google";

const pendingRoute = "/api/account/google/pending-sign-up";

const english = {
  title: "Sign up with Google",
  sentence: "Google confirmed your e-mail address. Read and accept the two documents to create your account.",
  checking: "Checking your Google sign-up…",
  ended: [
    "There is no Google sign-up to finish here: it was already finished, or it waited too long.",
    "Start again from the sign-up page.",
  ].join(" "),
  back: "Back to sign up",
  addressLabel: "E-mail address",
  consent: "I accept the Terms of Service and the Privacy Policy. Both open in a new tab.",
  create: "Create account",
  tryAgain: "Try again",
  consentRequired: "Accept the terms and the privacy policy to create an account.",
  documentsChanged: [
    "The terms or the privacy policy changed while this page was open.",
    "Reload the page, read them again and create your account.",
  ].join(" "),
  rateLimited: "Too many attempts. Wait a few minutes and try again.",
  failed: "The server failed to answer. Try again.",
} as const;

const spanish = {
  title: "Crear cuenta con Google",
  sentence: "Google confirmó tu correo electrónico. Lee y acepta los dos documentos para crear tu cuenta.",
  ended: [
    "Aquí no hay ningún registro con Google por terminar: ya se terminó o esperó demasiado tiempo.",
    "Empieza de nuevo desde la página de registro.",
  ].join(" "),
  back: "Volver al registro",
  create: "Crear cuenta",
  consentRequired: "Acepta los términos y la política de privacidad para crear una cuenta.",
} as const;

/**
 * The one request the form sends in the English interface: the acceptance, the two version names and the language,
 * and nothing of the address or of the Google account.
 */
const acceptance = {
  operation: "googleSignUp",
  body: {
    acceptsDocuments: true,
    termsVersion: documentVersions.terms,
    privacyVersion: documentVersions.privacy,
    language: "en",
  },
} as const;

/**
 * The trace id line of an answer the mock worker refuses with a problem code or with field errors.
 */
const refusedTraceIdLine = "Trace ID: 00-mock-trace-02";

/**
 * The trace id line of the `failed` answer of the mock worker.
 */
const failedTraceIdLine = "Trace ID: 00-mock-trace-01";

const textColumnPx = 560;

const formColumnPx = 400;

const narrowPx = 320;

/**
 * How long a request needs to reach the mock worker, with room to spare.
 */
const arrivalMs = 120;

const pendingMock = { pendingSignUp: "pending" } as const satisfies AccountMock;

/**
 * Counts the requests for the pending sign-up the page sends from now on. The mock worker still answers each one.
 *
 * @returns A function that gives the count so far.
 */
const countPendingRequests = (): (() => number) => {
  const watched = vi.spyOn(globalThis, "fetch");
  const isPendingRequest = ([input]: Parameters<typeof fetch>): boolean =>
    (input instanceof Request ? input.url : String(input)).endsWith(pendingRoute);
  onTestFinished(() => {
    watched.mockRestore();
  });

  return () => watched.mock.calls.filter(isPendingRequest).length;
};

/**
 * Puts a mock in place and opens the page, as the load of the page after the trip to Google does.
 *
 * @param mock - The state of the account API; a pending sign-up when absent.
 * @returns The page, the router, the query client, and the locators and readers of the parts of the page. The
 * status block is read from its element: it has no role, and its text changes with every answer.
 */
const openPage = async (mock: AccountMock = pendingMock) => {
  await applyAccountMock(mock);
  const rendered = await renderScreen(<GoogleSignUpScreen />, { path: pagePath });
  const { screen } = rendered;
  const formElement = (): Element | null => screen.container.querySelector("form");

  return {
    ...rendered,
    title: screen.getByRole("heading", { level: 1, name: english.title, exact: true }),
    consent: screen.getByRole("checkbox", { name: english.consent, exact: true }),
    create: screen.getByRole("button", { name: english.create, exact: true }),
    createInSpanish: screen.getByRole("button", { name: spanish.create, exact: true }),
    back: screen.getByRole("link", { name: english.back, exact: true }),
    retry: screen.getByRole("button", { name: english.tryAgain, exact: true }),
    alert: screen.getByRole("alert"),
    formElement,
    form: () => page.elementLocator(formElement() ?? screen.container),
    blockElement: (): Element | null => screen.container.querySelector("div[aria-busy]"),
    everyText: (): string => screen.container.textContent,
  };
};

type Opened = Awaited<ReturnType<typeof openPage>>;

/**
 * Opens the page with a pending sign-up and waits for the form.
 *
 * @param mock - What the mock answers besides the pending sign-up.
 * @returns What {@link openPage} gives.
 */
const openForm = async (mock: AccountMock = {}): Promise<Opened> => {
  const opened = await openPage({ ...pendingMock, ...mock });

  await expect.element(opened.consent).toBeVisible();
  return opened;
};

/**
 * Opens the form, ticks the box and presses "Create account". It does not wait for the answer.
 *
 * @param answer - What the mock answers to the sign-up; success when absent.
 * @returns What {@link openPage} gives.
 */
const sendAcceptance = async (answer: AccountCallAnswer = "ok"): Promise<Opened> => {
  const opened = await openForm({ calls: { googleSignUp: answer } });

  await opened.consent.click();
  await opened.create.click();
  return opened;
};

/**
 * Opens the page with a request for the pending sign-up that fails, waits for "Try again", and presses it after the
 * next answer was put in place. The transport repeats a request the server failed, so the requests are counted from
 * the press on: the count tells what "Try again" asked.
 *
 * @param next - What the route of the pending sign-up answers to the second request.
 * @returns What {@link openPage} gives, and the count of the requests for the pending sign-up since the press.
 */
const openAndTryAgain = async (next: NonNullable<AccountMock["pendingSignUp"]>) => {
  const opened = await openPage({ pendingSignUp: "failed" });

  await expect.element(opened.retry).toBeVisible();
  const askedSincePress = countPendingRequests();
  await applyAccountMock({ pendingSignUp: next });
  await opened.retry.click();
  return { ...opened, askedSincePress };
};

/**
 * Gives a request that should not have been sent the time to arrive.
 *
 * @returns The sign-ups the mock worker took.
 */
const signUpsAfterWait = async () => {
  await new Promise((resolve) => {
    setTimeout(resolve, arrivalMs);
  });
  return sentAccountRequests().filter(({ operation }) => operation === "googleSignUp");
};

/**
 * Expects the ended view: the ended text as the one alert of the page, the link back to the sign-up page, and no
 * form, no "Try again" and no trace id line.
 *
 * @param opened - The page.
 * @returns A promise that settles when the view is on the page.
 */
const expectEndedView = async ({ alert, back, retry, formElement, everyText }: Opened): Promise<void> => {
  await expect.element(alert).toHaveTextContent(english.ended);
  await expect.element(alert).toHaveAttribute("data-tone", "problem");
  await expect.element(back).toHaveAttribute("href", "/sign-up");
  await expect.element(retry).not.toBeInTheDocument();
  expect(alert.elements()).toHaveLength(1);
  expect(formElement()).toBeNull();
  expect(everyText()).toBe(`${english.title}${english.ended}${english.back}`);
};

/**
 * Sets the size of the window for one test.
 *
 * @param widthPx - The width.
 * @returns A promise that settles when the window has the width.
 */
const resizeTo = async (widthPx: number): Promise<void> => {
  onTestFinished(async () => {
    await page.viewport(414, 896);
  });
  await page.viewport(widthPx, 900);
};

const boxOf = (element: Element | null | undefined): DOMRect => (element ?? document.body).getBoundingClientRect();

const expectNoSidewaysScroll = (): void => {
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(document.documentElement.clientWidth);
};

test("while the pending sign-up is asked the page shows its title and one checking line, and no more", async () => {
  const pendingRequests = countPendingRequests();
  const { screen, title, blockElement, formElement, everyText } = await openPage({ pendingSignUp: "loading" });
  const status = screen.getByRole("status");

  await expect.element(status).toHaveTextContent(english.checking);
  await expect.element(status).toHaveAttribute("data-tone", "progress");
  await expect.element(title).toBeVisible();
  expect(blockElement()?.getAttribute("aria-busy")).toBe("true");
  expect(boxOf(blockElement()).width).toBeLessThanOrEqual(textColumnPx);
  expect(boxOf(status.element()).top - boxOf(title.element()).bottom).toBe(24);
  expect(everyText()).toBe(`${english.title}${english.checking}`);
  expect(formElement()).toBeNull();
  expect(screen.getByRole("alert").elements()).toHaveLength(0);
  expect(screen.container.querySelectorAll("a, button, input")).toHaveLength(0);
  expect(screen.getByRole("heading").elements()).toHaveLength(1);
  expect(document.activeElement).toBe(document.body);
  expect(pendingRequests()).toBe(1);
});

test("a pending sign-up shows the sentence, the address, the box not ticked, the button and the link", async () => {
  const pendingRequests = countPendingRequests();
  const { screen, title, consent, create, back, alert, form, everyText } = await openForm();

  await expect.element(title).toBeVisible();
  await expect.element(screen.getByText(english.sentence, { exact: true })).toBeVisible();
  await expect.element(screen.getByRole("term")).toHaveTextContent(english.addressLabel);
  await expect.element(screen.getByRole("definition")).toHaveTextContent(mockPendingSignUpAddress);
  await expect.element(consent).not.toBeChecked();
  await expect.element(consent).not.toHaveAttribute("aria-invalid");
  await expect.element(create).toHaveAttribute("type", "submit");
  await expect.element(create).toHaveAttribute("aria-disabled", "false");
  await expect.element(back).toHaveAttribute("href", "/sign-up");
  await expect.element(form()).toHaveAttribute("aria-busy", "false");
  await expect.element(form().getByRole("status")).toBeEmptyDOMElement();
  expect(alert.elements()).toHaveLength(0);
  expect(screen.getByRole("textbox").elements()).toHaveLength(0);
  expect(screen.getByRole("heading").elements()).toHaveLength(1);
  expect(everyText()).not.toMatch(/password/iu);
  expect(document.activeElement).toBe(document.body);
  expect(pendingRequests()).toBe(1);
  expect(await signUpsAfterWait()).toEqual([]);
});

test("the parts of the form state sit under each other with the spacing of the account pages", async () => {
  const { screen, title, consent, create, back, formElement } = await openForm();
  const sentence = boxOf(screen.getByText(english.sentence, { exact: true }).element());
  const pair = boxOf(screen.container.querySelector("dl"));
  const value = boxOf(screen.getByRole("definition").element());
  const term = boxOf(screen.getByRole("term").element());
  const boxRow = boxOf(consent.element().parentElement);
  const button = boxOf(create.element());

  expect(sentence.top - boxOf(title.element()).bottom).toBe(8);
  expect(pair.top - sentence.bottom).toBe(24);
  expect(value.top - term.bottom).toBe(4);
  expect(boxOf(formElement()).top - pair.bottom).toBe(24);
  expect(boxRow.top).toBe(boxOf(formElement()).top);
  expect(button.top - boxRow.bottom).toBe(24);
  expect(boxOf(back.element()).top - button.bottom).toBe(16);
  expect(button.width).toBeLessThan(boxOf(formElement()).width);
});

test("the consent label is the one of the sign-up form: two links that open the documents in a new tab", async () => {
  const { screen } = await openForm();

  for (const [name, href] of [
    ["Terms of Service", "/terms"],
    ["Privacy Policy", "/privacy"],
  ] as const) {
    const link = screen.getByRole("link", { name, exact: true });

    await expect.element(link).toHaveAttribute("href", href);
    await expect.element(link).toHaveAttribute("target", "_blank");
  }
});

test("Tab goes through the box, the two document links, 'Create account' and 'Back to sign up'", async () => {
  const { screen, consent, create, back } = await openForm();
  const stops = [
    consent,
    screen.getByRole("link", { name: "Terms of Service", exact: true }),
    screen.getByRole("link", { name: "Privacy Policy", exact: true }),
    create,
    back,
  ];

  for (const stop of stops) {
    await userEvent.tab();
    await expect.element(stop).toHaveFocus();
  }
});

test("with no pending sign-up the ended text is an alert that comes after the first paint", async () => {
  const opened = await openPage({ pendingSignUp: "loading" });
  const { screen, title, alert } = opened;
  const status = screen.getByRole("status");
  await expect.element(status).toHaveTextContent(english.checking);
  const [titleBefore, statusBefore] = [title.element(), status.element()];
  expect(alert.elements()).toHaveLength(0);

  resetMockScenarios();

  await expectEndedView(opened);
  await expect.element(status).toBeEmptyDOMElement();
  expect(status.element()).toBe(statusBefore);
  expect(title.element()).toBe(titleBefore);
  expect(opened.blockElement()?.getAttribute("aria-busy")).toBe("false");
  expect(boxOf(opened.back.element()).top - boxOf(alert.element()).bottom).toBe(16);
  expect(document.activeElement).toBe(document.body);
});

test("a page opened with no pending sign-up asks once and shows the ended view", async () => {
  const pendingRequests = countPendingRequests();
  const opened = await openPage({ pendingSignUp: "none" });

  await expectEndedView(opened);
  expect(pendingRequests()).toBe(1);
  expect(await signUpsAfterWait()).toEqual([]);
});

test.for(mockedRequestKindCases)(
  "a request for the pending sign-up of the kind $kind shows its text, its trace id line and 'Try again'",
  async (row) => {
    const { screen, retry, blockElement, formElement } = await openPage({ pendingSignUp: row.answer });

    await expectRequestProblem(screen, row);
    await expect.element(retry).toHaveAttribute("aria-disabled", "false");
    expect(blockElement()?.getAttribute("aria-busy")).toBe("false");
    expect(blockElement()?.querySelector("[role='alert']")?.getAttribute("data-tone")).toBe("problem");
    expect(document.activeElement).toBe(document.body);
    expect(screen.container.querySelectorAll("a, input")).toHaveLength(0);
    expect(formElement()).toBeNull();
  },
);

test("'Try again' is 16 px under the message of the failed request and keeps its own width", async () => {
  const { retry, title, blockElement } = await openPage({ pendingSignUp: "failed" });

  await expect.element(retry).toBeVisible();
  const lines = [...(blockElement()?.querySelectorAll("p") ?? [])];
  const alertLine = lines.find((line) => line.getAttribute("role") === "alert");

  expect(lines.at(-1)?.textContent).toBe(failedTraceIdLine);
  expect(boxOf(alertLine).top - boxOf(title.element()).bottom).toBe(24);
  expect(boxOf(retry.element()).top - boxOf(lines.at(-1)).bottom).toBe(16);
  expect(boxOf(retry.element()).width).toBeLessThan(boxOf(blockElement()).width);
});

test("'Try again' asks again: the block is busy, the button waits, and a second press asks nothing", async () => {
  const { screen, retry, blockElement, askedSincePress } = await openAndTryAgain("loading");
  const block = page.elementLocator(blockElement() ?? screen.container);

  await expectRunningRequest({ block, button: retry, text: english.checking });
  await expect.poll(askedSincePress).toBe(1);
  expect(screen.getByRole("alert").elements()).toHaveLength(0);

  await retry.click({ force: true });
  await userEvent.keyboard("{Enter}");
  await signUpsAfterWait();

  expect(askedSincePress()).toBe(1);
  await expectRunningRequest({ block, button: retry, text: english.checking });
  await expect.element(retry).toHaveFocus();
});

test("'Try again' stays in its place while the page asks again: the trace id line stays above it", async () => {
  const { retry } = await openPage({ pendingSignUp: "failed" });
  await expect.element(retry).toBeVisible();
  await applyAccountMock({ pendingSignUp: "loading" });

  await expectRetryStaysInPlace(retry, english.checking);
});

test("when 'Try again' finds a pending sign-up, the form shows and the title has focus", async () => {
  const { title, consent, retry, back } = await openAndTryAgain("pending");

  await expect.element(consent).not.toBeChecked();
  await expect.element(retry).not.toBeInTheDocument();
  await expect.element(back).toBeVisible();
  await expect.element(title).toHaveFocus();
});

test("when 'Try again' finds no pending sign-up, the ended view shows and the title has focus", async () => {
  const opened = await openAndTryAgain("none");

  await expectEndedView(opened);
  await expect.element(opened.title).toHaveFocus();
});

test("when 'Try again' fails again, a new alert shows and focus stays on the button", async () => {
  const { retry, alert, blockElement } = await openPage({ pendingSignUp: "failed" });
  await expect.element(retry).toBeVisible();
  const [firstAlert] = alert.elements();
  const askedSincePress = countPendingRequests();

  await retry.click();

  await expect.poll(() => firstAlert?.isConnected).toBe(false);
  await expect.poll(askedSincePress).toBeGreaterThan(0);
  await expect.element(alert).toHaveTextContent(english.failed);
  await expect.element(retry).toHaveFocus();
  expect(blockElement()?.getAttribute("aria-busy")).toBe("false");
});

test("a submit without the tick sends nothing, shows the consent error and moves focus to the box", async () => {
  const { screen, consent, create, alert, router } = await openForm();

  await create.click();

  await expect.element(consent).toHaveAccessibleDescription(english.consentRequired);
  await expect.element(consent).toHaveFocus();
  await expect.element(consent).not.toBeChecked();
  await expect.element(screen.getByText(english.consentRequired, { exact: true })).toBeVisible();
  expect(alert.elements()).toHaveLength(0);
  expect(screen.container.querySelectorAll("[aria-invalid='true']")).toHaveLength(1);
  expect(await signUpsAfterWait()).toEqual([]);
  expect(router.history.location.href).toBe(pagePath);
});

test("with focus already on the box the consent error is an alert, and a second submit a new alert", async () => {
  const { consent, alert } = await openForm();

  await userEvent.tab();
  await userEvent.keyboard("{Enter}");
  await expect.element(alert).toHaveTextContent(english.consentRequired);
  const [firstAlert] = alert.elements();
  await userEvent.keyboard("{Enter}");

  await expect.poll(() => firstAlert?.isConnected).toBe(false);
  await expect.element(alert).toHaveTextContent(english.consentRequired);
  await expect.element(consent).toHaveFocus();
  expect(alert.elements()).toHaveLength(1);
  expect(await signUpsAfterWait()).toEqual([]);
});

test("the consent error leaves when the box is ticked", async () => {
  const { consent, create, everyText } = await openForm();
  await create.click();
  await expect.element(consent).toHaveAccessibleDescription(english.consentRequired);

  await consent.click();

  await expect.element(consent).toBeChecked();
  await expect.element(consent).not.toHaveAttribute("aria-invalid");
  expect(everyText()).not.toContain(english.consentRequired);
});

test("a submit with the tick sends one request: the acceptance, the two versions and the language", async () => {
  const { everyText } = await sendAcceptance();

  await expect.poll(() => sentAccountRequests()).toEqual([acceptance]);
  expect(JSON.stringify(sentAccountRequests())).not.toContain(mockPendingSignUpAddress);
  expect(everyText()).not.toContain(english.consentRequired);
});

test("the Spanish interface sends the language es", async () => {
  const { consent, createInSpanish } = await openForm();
  await consent.click();

  await setLanguage("es");
  await createInSpanish.click();

  await expect
    .poll(() => sentAccountRequests())
    .toEqual([{ ...acceptance, body: { ...acceptance.body, language: "es" } }]);
});

requestTests({
  operation: "googleSignUp",
  start: async () => {
    const { consent, create, form } = await openForm();

    await consent.click();
    await create.click();
    return { block: form(), button: create, submitAgain: () => create.click({ force: true }) };
  },
});

test("a running sign-up keeps focus on the button, and Enter on it sends nothing more", async () => {
  const { create, form } = await sendAcceptance("loading");

  await expectRunningRequest({ block: form(), button: create });
  await expect.poll(sentAccountRequests).toHaveLength(1);
  await userEvent.keyboard("{Enter}");

  expect(await signUpsAfterWait()).toEqual([acceptance]);
  await expect.element(create).toHaveFocus();
});

test("after a sign-up that went well the session is asked again and the page shows no text", async () => {
  const { queryClient, alert, form, create } = await sendAcceptance();

  await expect
    .poll(() => queryClient.getQueryData(sessionQueryOptions().queryKey))
    .toMatchObject({ state: "SignedIn" });
  await expect.element(create).toHaveAttribute("aria-disabled", "false");
  await expect.element(form().getByRole("status")).toBeEmptyDOMElement();
  expect(alert.elements()).toHaveLength(0);
  expect(sentAccountRequests()).toEqual([acceptance]);
});

test("an accepted sign-up whose session request failed is not sent again: a press asks the session", async () => {
  const { queryClient, consent, create, form, everyText } = await openForm({ session: "failed" });
  await consent.click();

  await create.click();

  await expect.element(form().getByRole("alert")).toHaveTextContent(english.failed);
  expect(everyText()).toContain(failedTraceIdLine);
  expect(queryClient.getQueryData(sessionQueryOptions().queryKey)).toBeUndefined();
  await expect.element(create).toHaveAttribute("aria-disabled", "false");
  await expect.element(consent).toBeChecked();

  await applyAccountMock({ session: "signed-in" });
  await create.click();

  await expect
    .poll(() => queryClient.getQueryData(sessionQueryOptions().queryKey))
    .toMatchObject({ state: "SignedIn" });
  await expect.element(form().getByRole("alert")).not.toBeInTheDocument();
  expect(await signUpsAfterWait()).toEqual([acceptance]);
});

test("a sign-up that waited too long shows the ended view in place of the form, with focus on the title", async () => {
  const opened = await sendAcceptance("GoogleSignUpExpired");
  const titleBefore = opened.title.element();

  await expectEndedView(opened);
  await expect.element(opened.title).toHaveFocus();
  expect(opened.title.element()).toBe(titleBefore);
  expect(sentAccountRequests()).toEqual([acceptance]);
});

test.for([
  { code: "DocumentsChanged", text: english.documentsChanged },
  { code: "RateLimited", text: english.rateLimited },
] as const)("the code $code shows its text in the form message, with no trace id line", async ({ code, text }) => {
  const { consent, create, form, everyText, back } = await sendAcceptance(code);
  const alert = form().getByRole("alert");

  await expect.element(alert).toHaveTextContent(text);
  await expect.element(alert).toHaveAttribute("data-tone", "problem");
  await expect.element(create).toHaveFocus();
  await expect.element(create).toHaveAttribute("aria-disabled", "false");
  await expect.element(consent).toBeChecked();
  await expect.element(back).toBeVisible();
  expect(everyText()).not.toMatch(/Trace ID/u);
});

test("a field error of the server for the acceptance shows the consent error on the box", async () => {
  const { consent, form, everyText } = await sendAcceptance([{ field: "acceptsDocuments", code: "Required" }]);

  await expect.element(consent).toHaveAccessibleDescription(english.consentRequired);
  await expect.element(consent).toHaveFocus();
  await expect.element(form().getByRole("status")).toBeEmptyDOMElement();
  expect(form().getByRole("alert").elements()).toHaveLength(0);
  expect(everyText()).not.toMatch(/Trace ID/u);
});

test.for([
  { name: "a code the page has no text for", answer: "RequestHeaderMissing" },
  { name: "a field error for a field the form does not have", answer: [{ field: "email", code: "Invalid" }] },
] as const)("$name shows the failed text with the trace id line", async ({ answer }) => {
  const { consent, form, everyText } = await sendAcceptance(answer);

  await expect.element(form().getByRole("alert")).toHaveTextContent(english.failed);
  await expect.element(consent).not.toHaveAttribute("aria-invalid");
  expect(everyText()).toContain(refusedTraceIdLine);
});

test("the texts of the form state follow the language", async () => {
  const { screen, create, createInSpanish } = await openForm();
  await create.click();

  await setLanguage("es");

  await expect.element(screen.getByRole("heading", { level: 1, name: spanish.title, exact: true })).toBeVisible();
  await expect.element(screen.getByText(spanish.sentence, { exact: true })).toBeVisible();
  await expect.element(screen.getByText(spanish.consentRequired, { exact: true })).toBeVisible();
  await expect.element(createInSpanish).toBeVisible();
  await expect.element(screen.getByRole("link", { name: spanish.back, exact: true })).toBeVisible();
});

test("the ended text follows the language", async () => {
  const { alert, screen } = await openPage({ pendingSignUp: "none" });
  await expect.element(alert).toHaveTextContent(english.ended);

  await setLanguage("es");

  await expect.element(alert).toHaveTextContent(spanish.ended);
  await expect.element(screen.getByRole("link", { name: spanish.back, exact: true })).toBeVisible();
});

test("in a wide window the form is at most 400 px wide, and a long message wraps inside it", async () => {
  await resizeTo(1280);
  const { form, formElement, consent } = await sendAcceptance("DocumentsChanged");
  const alert = form().getByRole("alert");

  await expect.element(alert).toHaveTextContent(english.documentsChanged);
  const message = boxOf(alert.element());
  const label = boxOf(consent.element().parentElement);
  const oneLine = Number.parseFloat(getComputedStyle(alert.element()).lineHeight);

  expect(boxOf(formElement()).width).toBe(formColumnPx);
  expect(message.right).toBeLessThanOrEqual(boxOf(formElement()).right);
  expect(message.height).toBeGreaterThan(oneLine * 1.5);
  expect(label.right).toBeLessThanOrEqual(boxOf(formElement()).right);
  expectNoSidewaysScroll();
});

test("in a wide window the sentence and the address stay inside 560 px, and a long address breaks", async () => {
  await resizeTo(1280);
  const { screen } = await openForm();
  const value = screen.getByRole("definition").element();
  const oneLine = Number.parseFloat(getComputedStyle(value).lineHeight);

  value.textContent = `${"a-very-long-name-".repeat(12)}@example.test`;

  expect(boxOf(screen.getByText(english.sentence, { exact: true }).element()).width).toBeLessThanOrEqual(textColumnPx);
  expect(boxOf(value).width).toBeLessThanOrEqual(textColumnPx);
  expect(boxOf(value).height).toBeGreaterThan(oneLine * 1.5);
  expect(value.scrollWidth).toBeLessThanOrEqual(value.clientWidth);
  expectNoSidewaysScroll();
});

test("in a wide window the ended text is at most 560 px wide and wraps", async () => {
  await resizeTo(1280);
  const { alert } = await openPage({ pendingSignUp: "none" });

  await expect.element(alert).toHaveTextContent(english.ended);
  const oneLine = Number.parseFloat(getComputedStyle(alert.element()).lineHeight);

  expect(boxOf(alert.element()).width).toBeLessThanOrEqual(textColumnPx);
  expect(boxOf(alert.element()).height).toBeGreaterThan(oneLine * 1.5);
  expectNoSidewaysScroll();
});

test("at 320 px in Spanish the form state with its error line has no sideways scroll", async () => {
  await resizeTo(narrowPx);
  const { screen, formElement, createInSpanish } = await openForm();
  await setLanguage("es");

  await createInSpanish.click();

  await expect.element(screen.getByText(spanish.consentRequired, { exact: true })).toBeVisible();
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(narrowPx);
  expect(boxOf(formElement()).right).toBeLessThanOrEqual(narrowPx);
  expect(boxOf(screen.getByRole("definition").element()).right).toBeLessThanOrEqual(narrowPx);
});

test("at 320 px in Spanish the ended view has no sideways scroll", async () => {
  await resizeTo(narrowPx);
  const { alert } = await openPage({ pendingSignUp: "none" });
  await setLanguage("es");

  await expect.element(alert).toHaveTextContent(spanish.ended);

  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(narrowPx);
  expect(boxOf(alert.element()).right).toBeLessThanOrEqual(narrowPx);
});
