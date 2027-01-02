import { StrictMode, useEffect, useState } from "react";
import type { ReactElement } from "react";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyAccountMock, sentAccountRequests } from "@/api";
import type { AccountCallAnswer } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { expectRequestProblem, expectRunningRequest, mockedRequestKindCases, requestTests } from "@/shared/testing";
import { expectRetryStaysInPlace, renderScreen } from "@/shared/testing";
import { VerifyEmailScreen } from "./verify-email-screen";

const accountId = "0b9d7e52-4a1f-4f6e-9c38-5d2a7e1b6f04";

const token = "CfDJ8-Qm_7vT-2_hR5-verify_token";

const pagePath = "/verify-email";

const linkAddress = `${pagePath}#id=${accountId}&token=${token}`;

const address = "ada@example.test";

const verifyRequest = { operation: "verifyEmail", body: { accountId, token } } as const;

const laterLink = {
  accountId: "7a3c5e19-8d2b-4f60-b1a4-9e6d0c2f5b83",
  token: "CfDJ8-Lw_5nB-7_later_verify_token",
} as const;

const laterRequest = { operation: "verifyEmail", body: laterLink } as const;

const english = {
  title: "E-mail verification",
  checking: "Verifying your e-mail address…",
  verified: [
    "Your e-mail address is verified. You can sign in now.",
    "If a second e-mail from us has arrived, open its link first to set your password.",
  ].join(" "),
  linkInvalid: [
    "This link does not work: it was already used, is too old, or is incomplete.",
    "If your address is already verified, sign in. If not, ask for a new e-mail below.",
  ].join(" "),
  goToSignIn: "Go to sign in",
  tryAgain: "Try again",
  fieldLabel: "E-mail address",
  sendAgain: "Send the e-mail again",
  sent: [
    "Done. If the address still needs verifying, a new e-mail is on its way.",
    "E-mails are sent at most once a minute.",
  ].join(" "),
  required: "Enter your e-mail address.",
  rateLimited: "Too many attempts. Wait a few minutes and try again.",
  failed: "The server failed to answer. Try again.",
} as const;

const spanish = {
  verified: [
    "Tu correo electrónico está verificado. Ya puedes iniciar sesión.",
    "Si te llegó un segundo correo nuestro, abre primero su enlace para crear tu contraseña.",
  ].join(" "),
  linkInvalid: [
    "Este enlace no funciona: ya se usó, es demasiado antiguo o está incompleto.",
    "Si tu correo ya está verificado, inicia sesión. Si no, pide un nuevo correo aquí abajo.",
  ].join(" "),
  goToSignIn: "Ir a iniciar sesión",
  sendAgain: "Volver a enviar el correo",
} as const;

/**
 * The width of the text column of the page, in CSS pixels: the verified text is at most this wide.
 */
const columnPx = 560;

/**
 * The space between the status block and the small form under it, in CSS pixels.
 */
const formGap = 24;

/**
 * The space between the title and the status line, in CSS pixels, as on the start screen.
 */
const statusGap = 24;

/**
 * The space between the last line of the message and "Try again", in CSS pixels, as on the start screen.
 */
const retryGap = 16;

const gateLabel = "Open the page";

/**
 * How long a request needs to reach the mock worker, with room to spare.
 */
const arrivalMs = 150;

type Opened = Awaited<ReturnType<typeof openPage>>;

/**
 * The props of {@link MountProbe}.
 */
interface MountProbeProps {
  /** Called each time the probe is mounted. */
  readonly onMount: () => void;
}

/**
 * A part that tells each time it is mounted.
 *
 * @param props - The listener.
 * @returns One paragraph.
 */
const MountProbe = ({ onMount }: MountProbeProps) => {
  useEffect(onMount, [onMount]);

  return <p>{english.title}</p>;
};

/**
 * The props of {@link StrictGate}.
 */
interface StrictGateProps {
  /** What the gate mounts inside the strict mode after a press on its button. */
  readonly content: ReactElement;
}

/**
 * Shows a button first, and after a press on it the content inside the strict mode. React mounts a part twice only
 * when the strict mode comes new into a tree that is already on the page: a strict mode inside a tree that is new
 * in the same render changes nothing. So the gate is on the page first, and its content comes later.
 *
 * @param props - The content.
 * @returns The button, or the content inside the strict mode.
 */
const StrictGate = ({ content }: StrictGateProps) => {
  const [isOpen, setIsOpen] = useState(false);

  return isOpen ? (
    <StrictMode>{content}</StrictMode>
  ) : (
    <button
      type="button"
      onClick={() => {
        setIsOpen(true);
      }}
    >
      {gateLabel}
    </button>
  );
};

/**
 * Renders a part at the address of a link as the development build of the app mounts it: mounted, taken off and
 * mounted again, so every effect of it runs twice.
 *
 * @param content - The part.
 * @returns The page, the router and the query client.
 */
const renderMountedTwice = async (content: ReactElement) => {
  const rendered = await renderScreen(<StrictGate content={content} />, { path: linkAddress });

  await rendered.screen.getByRole("button", { name: gateLabel }).click();

  return rendered;
};

/**
 * Waits as long as a request needs to reach the mock worker, so a request the page should not have sent would be in
 * the list.
 *
 * @returns The account calls the mock worker took.
 */
const arrivedRequests = async () => {
  await new Promise((resolve) => {
    setTimeout(resolve, arrivalMs);
  });

  return sentAccountRequests();
};

/**
 * Opens the page at an address and gives a test its parts. It waits until the fragment has left the address.
 *
 * @param path - The address; the address of a link when absent.
 * @returns The page, the router, the query client, the status block with the readers of its state, and the locators
 * of the other parts. The block is read from its element: a locator of an element with no role is made from its
 * text, which changes with every answer.
 */
const openPage = async (path: string = linkAddress) => {
  const rendered = await renderScreen(<VerifyEmailScreen />, { path });
  const { screen, router } = rendered;
  const title = screen.getByRole("heading", { level: 1, name: english.title, exact: true });

  await expect.element(title).toBeVisible();
  await expect.poll(() => router.history.location.href).toBe(pagePath);
  const blockElement = screen.container.querySelector("[aria-busy]") ?? screen.container;

  return {
    ...rendered,
    title,
    blockElement,
    busy: () => blockElement.getAttribute("aria-busy"),
    blockAlert: () => blockElement.querySelector("[role='alert']"),
    status: screen.getByRole("status").first(),
    retry: screen.getByRole("button", { name: english.tryAgain }),
    signInLink: screen.getByRole("link", { name: english.goToSignIn, exact: true }),
    field: screen.getByRole("textbox", { name: english.fieldLabel }),
    sendAgain: screen.getByRole("button", { name: english.sendAgain }),
  };
};

/**
 * Opens the page with a link whose verification request gets the given answer.
 *
 * @param answer - The answer of the verification call.
 * @returns What {@link openPage} gives.
 */
const openWithAnswer = async (answer: AccountCallAnswer): Promise<Opened> => {
  await applyAccountMock({ calls: { verifyEmail: answer } });

  return openPage();
};

/**
 * Opens the page with a link whose verification request fails, waits for the failure, and presses "Try again" after
 * the next answer was put in place.
 *
 * @param nextAnswer - The answer of the second verification call.
 * @returns What {@link openPage} gives.
 */
const openAndTryAgain = async (nextAnswer: AccountCallAnswer): Promise<Opened> => {
  const opened = await openWithAnswer("failed");

  await expect.element(opened.retry).toBeVisible();
  await applyAccountMock({ calls: { verifyEmail: nextAnswer } });
  await opened.retry.click();

  return opened;
};

/**
 * Opens the page with no link, so the small form is on the page at once, and gives a test the form.
 *
 * @returns What {@link openPage} gives, the small form, and the readers of its status element and its alert.
 */
const openSmallForm = async () => {
  const opened = await openPage(pagePath);

  await expect.element(opened.field).toBeVisible();
  const formElement = opened.screen.container.querySelector("form") ?? document.body;

  return {
    ...opened,
    formElement,
    formStatus: () => formElement.querySelector("[role='status']"),
    formAlert: () => formElement.querySelector("[role='alert']"),
  };
};

/**
 * Types an address into the field of the small form, when one is given, and presses Enter in it.
 *
 * @param opened - The page.
 * @param text - The address; the field is left as it is when absent.
 * @returns A promise that settles after the key press.
 */
const submitSmallForm = async ({ field }: Opened, text = ""): Promise<void> => {
  await field.click();
  await userEvent.keyboard(`${text}{Enter}`);
};

/**
 * Expects the view of a link that does not work: its sentence as the alert of the status block, the small form
 * 24 px under the block, then the link to the sign-in page, and neither a trace id line nor "Try again".
 *
 * @param opened - The page.
 * @returns A promise that settles when the view is on the page.
 */
const expectLinkView = async (opened: Opened): Promise<void> => {
  const { screen, blockElement, blockAlert, field, sendAgain, signInLink, retry } = opened;

  await expect.poll(() => blockAlert()?.textContent).toBe(english.linkInvalid);
  expect(blockAlert()?.getAttribute("data-tone")).toBe("problem");
  await expect.element(field).toHaveValue("");
  await expect.element(sendAgain).toHaveAttribute("type", "submit");
  await expect.element(signInLink).toBeVisible();
  await expect.element(retry).not.toBeInTheDocument();

  const form = screen.container.querySelector("form");
  const formTop = form?.getBoundingClientRect().top ?? Number.NaN;

  expect(formTop - blockElement.getBoundingClientRect().bottom).toBe(formGap);
  expect(form?.compareDocumentPosition(signInLink.element())).toBe(Node.DOCUMENT_POSITION_FOLLOWING);
  expect(document.body.textContent).not.toMatch(/Trace ID/u);
};

/**
 * Expects that no value of the link is in a text of the page, in the address or in the browser's storage.
 *
 * @param opened - The page.
 */
const expectLinkValuesGone = ({ router }: Opened): void => {
  const everywhere = [
    document.body.textContent,
    router.history.location.href,
    window.location.href,
    JSON.stringify([window.localStorage, window.sessionStorage]),
  ].join("\n");

  expect(everywhere).not.toContain(token);
  expect(everywhere).not.toContain(accountId);
};

test("the strict mode of a test mounts a page twice", async () => {
  const onMount = vi.fn<() => void>();

  const { screen } = await renderMountedTwice(<MountProbe onMount={onMount} />);

  await expect.element(screen.getByText(english.title, { exact: true })).toBeVisible();
  expect(onMount).toHaveBeenCalledTimes(2);
});

test("the page sends its request by itself, with the id and the token of the link, and shows it running", async () => {
  const opened = await openWithAnswer("loading");
  const { screen, busy, status, retry } = opened;

  await expect.element(status).toHaveTextContent(english.checking);
  await expect.element(status).toHaveAttribute("data-tone", "progress");
  await expect.poll(busy).toBe("true");
  await expect.poll(() => sentAccountRequests()).toEqual([verifyRequest]);
  await expect.element(retry).not.toBeInTheDocument();
  expect(screen.getByRole("alert").elements()).toHaveLength(0);
  expect(screen.getByRole("heading", { level: 1 }).elements()).toHaveLength(1);
  expect(document.activeElement).toBe(document.body);
  expectLinkValuesGone(opened);
});

test("the request is sent once when the page is mounted twice", async () => {
  const { screen, router } = await renderMountedTwice(<VerifyEmailScreen />);

  await expect.element(screen.getByRole("status").first()).toHaveTextContent(english.verified);
  expect(await arrivedRequests()).toEqual([verifyRequest]);
  expect(router.history.location.href).toBe(pagePath);
});

test("verified: the green dot, the message and the link to sign-in", async () => {
  const opened = await openPage();
  const { screen, busy, status, signInLink, retry } = opened;

  await expect.element(status).toHaveTextContent(english.verified);
  await expect.element(status).toHaveAttribute("data-tone", "success");
  await expect.poll(busy).toBe("false");
  await expect.element(retry).not.toBeInTheDocument();
  expect(screen.getByRole("alert").elements()).toHaveLength(0);
  expect(screen.container.querySelector("form")).toBeNull();
  expect(document.activeElement).toBe(document.body);
  expect(sentAccountRequests()).toEqual([verifyRequest]);
  expectLinkValuesGone(opened);

  await signInLink.click();

  await expect.element(screen.getByText("/sign-in", { exact: true })).toBeVisible();
});

test("a link the server refuses shows 'the link does not work', the small form and the link to sign-in", async () => {
  const opened = await openWithAnswer("LinkInvalid");

  await expectLinkView(opened);
  expect(document.activeElement).toBe(document.body);
  expect(sentAccountRequests()).toEqual([verifyRequest]);

  await opened.signInLink.click();

  await expect.element(opened.screen.getByText("/sign-in", { exact: true })).toBeVisible();
});

test("with no token in the address the page shows the same view and sends no verification request", async () => {
  const opened = await openSmallForm();

  await expectLinkView(opened);
  await submitSmallForm(opened, address);

  await expect
    .poll(() => sentAccountRequests())
    .toEqual([{ operation: "resendVerification", body: { email: address } }]);
});

test("a fragment with a token and no id shows the same view, and the token leaves the address", async () => {
  const opened = await openPage(`${pagePath}#token=${token}`);

  await expectLinkView(opened);
  expectLinkValuesGone(opened);
});

test("a link pasted into the page that has no link is verified, and its fragment leaves the address", async () => {
  const opened = await openSmallForm();
  const { screen, router } = opened;

  await router.navigate({ to: ".", hash: `id=${accountId}&token=${token}` });

  await expect.element(screen.getByRole("status").first()).toHaveTextContent(english.verified);
  await expect.poll(() => router.history.location.href).toBe(pagePath);
  expect(screen.container.querySelector("form")).toBeNull();
  expect(screen.getByRole("alert").elements()).toHaveLength(0);
  expect(await arrivedRequests()).toEqual([verifyRequest]);
  expectLinkValuesGone(opened);
});

test.for([
  { name: "a link the server refused", first: "LinkInvalid" },
  { name: "a verified link", first: "ok" },
  { name: "a failed request", first: "failed" },
  { name: "a request that still runs", first: "loading" },
] as const)("a new link pasted into the page after $name is sent with its own id and token", async ({ first }) => {
  const { screen, router, retry } = await openWithAnswer(first);
  await expect.poll(() => sentAccountRequests()).toEqual([verifyRequest]);
  await applyAccountMock({ calls: { verifyEmail: "ok" } });

  await router.navigate({ to: ".", hash: `id=${laterLink.accountId}&token=${laterLink.token}` });

  await expect.element(screen.getByRole("status").first()).toHaveTextContent(english.verified);
  await expect.element(retry).not.toBeInTheDocument();
  await expect.poll(() => router.history.location.href).toBe(pagePath);
  expect(screen.container.querySelector("form")).toBeNull();
  expect(screen.getByRole("alert").elements()).toHaveLength(0);
  expect(await arrivedRequests()).toEqual([verifyRequest, laterRequest]);
  expect(document.body.textContent).not.toContain(laterLink.token);
});

test.for(mockedRequestKindCases)(
  "a verification request of the kind $kind shows its text, its trace id line and 'Try again'",
  async (row) => {
    const { screen, busy, blockAlert, retry } = await openWithAnswer(row.answer);

    await expectRequestProblem(screen, row);
    await expect.element(retry).toHaveAttribute("aria-disabled", "false");
    await expect.poll(busy).toBe("false");
    expect(blockAlert()?.getAttribute("data-tone")).toBe("problem");
    expect(screen.container.querySelector("form")).toBeNull();
    expect(screen.getByRole("link").elements()).toHaveLength(0);
    expect(document.activeElement).toBe(document.body);
  },
);

test("the status line is 24 px under the title, and 'Try again' 16 px under the message", async () => {
  const { title, blockElement, blockAlert, retry } = await openWithAnswer("failed");

  await expect.element(retry).toBeVisible();
  const lines = [...blockElement.querySelectorAll("p")];
  const lastLineBottom = lines.at(-1)?.getBoundingClientRect().bottom ?? Number.NaN;
  const alertTop = blockAlert()?.getBoundingClientRect().top ?? Number.NaN;

  expect(alertTop - title.element().getBoundingClientRect().bottom).toBe(statusGap);
  expect(retry.element().getBoundingClientRect().top - lastLineBottom).toBe(retryGap);
  expect(retry.element().getBoundingClientRect().width).toBeLessThan(blockElement.getBoundingClientRect().width);
});

test.for(["email", "accountId"] as const)(
  "a verification the server refuses for the value of %s shows the failed text and 'Try again'",
  async (field) => {
    const { screen, blockAlert, retry } = await openWithAnswer([{ field, code: "Invalid" }]);

    await expect.poll(() => blockAlert()?.textContent).toContain(english.failed);
    await expect.element(retry).toHaveAttribute("aria-disabled", "false");
    expect(screen.container.querySelector("form")).toBeNull();
    expect(document.body.textContent).toContain("Trace ID: 00-mock-trace-02");
  },
);

test("'Try again' sends the same request again, and a second press sends nothing", async () => {
  const { screen, blockElement, retry } = await openAndTryAgain("loading");
  const block = page.elementLocator(blockElement);

  await expectRunningRequest({ block, button: retry, text: english.checking });
  await expect.poll(() => sentAccountRequests()).toEqual([verifyRequest, verifyRequest]);
  expect(screen.getByRole("alert").elements()).toHaveLength(0);

  await retry.click({ force: true });
  await userEvent.keyboard("{Enter}");

  expect(await arrivedRequests()).toEqual([verifyRequest, verifyRequest]);
  await expectRunningRequest({ block, button: retry, text: english.checking });
  await expect.element(retry).toHaveFocus();
});

test.for([
  { name: "a request that failed", answer: "failed" },
  { name: "a refused value of the link", answer: [{ field: "accountId", code: "Invalid" }] },
] as const)(
  "after $name 'Try again' stays in its place while its request runs, under the trace id line",
  async (row) => {
    const { retry } = await openWithAnswer(row.answer);
    await expect.element(retry).toBeVisible();
    await applyAccountMock({ calls: { verifyEmail: "loading" } });

    await expectRetryStaysInPlace(retry, english.checking);
    await expect.poll(sentAccountRequests).toHaveLength(2);
    expect(await arrivedRequests()).toEqual([verifyRequest, verifyRequest]);
  },
);

test("when 'Try again' succeeds, the verified view shows and the title has focus", async () => {
  const { status, title, retry, signInLink } = await openAndTryAgain("ok");

  await expect.element(status).toHaveTextContent(english.verified);
  await expect.element(retry).not.toBeInTheDocument();
  await expect.element(signInLink).toBeVisible();
  await expect.element(title).toHaveFocus();
  expect(sentAccountRequests()).toEqual([verifyRequest, verifyRequest]);
});

test("when 'Try again' meets a refused link, the link view shows and the title has focus", async () => {
  const opened = await openAndTryAgain("LinkInvalid");

  await expectLinkView(opened);
  await expect.element(opened.title).toHaveFocus();
});

test("when 'Try again' fails again, a new alert shows and focus stays on the button", async () => {
  const opened = await openWithAnswer("failed");
  const { busy, blockAlert, retry } = opened;
  await expect.element(retry).toBeVisible();
  const firstAlert = blockAlert();

  await retry.click();

  await expect.poll(() => sentAccountRequests()).toEqual([verifyRequest, verifyRequest]);
  await expect.poll(busy).toBe("false");
  await expect.element(retry).toHaveFocus();
  expect(firstAlert?.textContent).toBe(english.failed);
  expect(blockAlert()?.textContent).toBe(english.failed);
  expect(blockAlert()).not.toBe(firstAlert);
});

test("the small form has one empty field, and a submit of it sends nothing and shows its error line", async () => {
  const opened = await openSmallForm();
  const { screen, field, formStatus, formAlert } = opened;

  await expect.element(field).toHaveValue("");
  await expect.element(field).toHaveAttribute("autocomplete", "email");
  expect(screen.getByRole("textbox").elements()).toHaveLength(1);
  expect(formStatus()?.textContent).toBe("");

  await submitSmallForm(opened);

  await expect.poll(() => formAlert()?.textContent).toBe(english.required);
  await expect.element(field).toHaveFocus();
  await expect.element(field).toHaveAttribute("aria-invalid", "true");
  expect(await arrivedRequests()).toEqual([]);
});

test("the small form sends one resend request with the trimmed address and shows the sent text", async () => {
  const opened = await openSmallForm();
  const { blockAlert, formStatus, formAlert, status } = opened;

  await submitSmallForm(opened, `  ${address} `);

  await expect.poll(() => formStatus()?.textContent).toBe(english.sent);
  expect(formStatus()?.getAttribute("data-tone")).toBe("success");
  expect(blockAlert()?.textContent).toBe(english.linkInvalid);
  expect(status.element().textContent).toBe("");
  expect(formAlert()).toBeNull();
  expect(sentAccountRequests()).toEqual([{ operation: "resendVerification", body: { email: address } }]);
});

test("the small form shows 'too many attempts' in its own form message", async () => {
  await applyAccountMock({ calls: { resendVerification: "RateLimited" } });
  const opened = await openSmallForm();
  const { blockAlert, formAlert, field } = opened;

  await submitSmallForm(opened, address);

  await expect.poll(() => formAlert()?.textContent).toBe(english.rateLimited);
  expect(blockAlert()?.textContent).toBe(english.linkInvalid);
  await expect.element(field).toHaveValue(address);
  expect(document.body.textContent).not.toMatch(/Trace ID/u);
});

requestTests({
  operation: "resendVerification",
  start: async () => {
    const opened = await openSmallForm();

    await submitSmallForm(opened, address);

    return {
      block: page.elementLocator(opened.formElement),
      button: opened.sendAgain,
      submitAgain: () => submitSmallForm(opened),
    };
  },
});

test.for([
  { name: "a verification that went well", answer: "ok" },
  { name: "a link the server refuses", answer: "LinkInvalid" },
  { name: "a failed request", answer: "failed" },
  { name: "a request with no connection", answer: "offline" },
] as const)("the token is in no message and not in the address after $name", async ({ answer }) => {
  const opened = await openWithAnswer(answer);

  await expect.poll(() => sentAccountRequests()).toEqual([verifyRequest]);
  await expect.poll(opened.busy).toBe("false");
  await expect.poll(() => opened.status.element().textContent).not.toBe(english.checking);

  expectLinkValuesGone(opened);
});

test("the verified text follows the language", async () => {
  const { status } = await openPage();

  await expect.element(status).toHaveTextContent(english.verified);

  await setLanguage("es");

  await expect.element(status).toHaveTextContent(spanish.verified);
});

test("in a wide window the verified text is at most 560 px wide and wraps", async () => {
  onTestFinished(async () => {
    await page.viewport(414, 896);
  });
  await page.viewport(1280, 800);
  const { status } = await openPage();

  await expect.element(status).toHaveTextContent(english.verified);
  const text = status.element().getBoundingClientRect();
  const oneLine = Number.parseFloat(getComputedStyle(status.element()).lineHeight);

  expect(text.width).toBeLessThanOrEqual(columnPx);
  expect(text.height).toBeGreaterThan(oneLine * 1.5);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(document.documentElement.clientWidth);
});

test("the texts of the link view follow the language", async () => {
  const { screen, blockAlert } = await openSmallForm();

  await setLanguage("es");

  await expect.poll(() => blockAlert()?.textContent).toBe(spanish.linkInvalid);
  await expect.element(screen.getByRole("button", { name: spanish.sendAgain })).toBeVisible();
  await expect.element(screen.getByRole("link", { name: spanish.goToSignIn, exact: true })).toBeVisible();
});
