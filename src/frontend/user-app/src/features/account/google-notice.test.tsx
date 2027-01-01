import { StrictMode, useLayoutEffect, useRef } from "react";
import type { ReactNode } from "react";
import { expect, onTestFinished, test, vi } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider, setLanguage, useTranslation } from "@/shared/i18n";
import { GoogleNotice } from "./google-notice";
import { googleResultLook } from "./google-result";
import type { GoogleResultCode } from "./google-result";

/**
 * The English text of each result code.
 */
const english: Readonly<Record<GoogleResultCode, string>> = {
  cancelled: "The Google sign-in was cancelled. Nothing was changed.",
  failed: "The sign-in with Google did not work. Try again.",
  "email-not-verified": [
    "Google does not confirm the e-mail address of this Google account, so it cannot be used here.",
    "Verify the address at Google, or use an e-mail address and a password.",
  ].join(" "),
  "account-exists": [
    "An account with the e-mail address of this Google account already exists,",
    "and this Google account is not connected to it.",
    "Sign in with your password, or reset it, and then connect Google on the account page.",
  ].join(" "),
  "google-in-use": [
    "This Google account is already connected to another Resume Constructor account.",
    "Disconnect it there first, or choose another Google account.",
  ].join(" "),
  connected: "Google is connected. You can now sign in with Google. Your other devices are signed out.",
};

/**
 * The Spanish text of each result code.
 */
const spanish: Readonly<Record<GoogleResultCode, string>> = {
  cancelled: "Se canceló el inicio de sesión con Google. No se cambió nada.",
  failed: "El inicio de sesión con Google no funcionó. Vuelve a intentarlo.",
  "email-not-verified": [
    "Google no confirma el correo electrónico de esta cuenta de Google, así que no se puede usar aquí.",
    "Verifica el correo en Google o usa un correo electrónico y una contraseña.",
  ].join(" "),
  "account-exists": [
    "Ya existe una cuenta con el correo electrónico de esta cuenta de Google,",
    "y esta cuenta de Google no está conectada a ella.",
    "Inicia sesión con tu contraseña, o restablécela, y después conecta Google en la página de tu cuenta.",
  ].join(" "),
  "google-in-use": [
    "Esta cuenta de Google ya está conectada a otra cuenta de Resume Constructor.",
    "Desconéctala allí primero o elige otra cuenta de Google.",
  ].join(" "),
  connected: [
    "Google está conectado. Ya puedes iniciar sesión con Google.",
    "Se cerró la sesión en tus otros dispositivos.",
  ].join(" "),
};

const everyCode = Object.keys(english) as readonly GoogleResultCode[];

const problemCodes = ["failed", "email-not-verified", "account-exists"] as const;

const signInCodes = ["cancelled", ...problemCodes] as const;

/**
 * The widest the design contract lets the notice be, in pixels.
 */
const noticeWidthPx = 560;

const narrowWidthPx = 320;

/**
 * What the notice holds at one moment: the text of each status element and of each alert.
 */
interface Held {
  /** The text of each element with the role `status`. */
  readonly statuses: readonly string[];

  /** The text of each element with the role `alert`. */
  readonly alerts: readonly string[];
}

const atRest: Held = { statuses: [""], alerts: [] };

const textsOf = (root: Element, role: "status" | "alert"): readonly string[] =>
  [...root.querySelectorAll(`[role='${role}']`)].map((element) => element.textContent);

const heldIn = (root: Element): Held => ({ statuses: textsOf(root, "status"), alerts: textsOf(root, "alert") });

/**
 * The props of {@link FirstRender}.
 */
interface FirstRenderProps {
  /** Called once with the element around the content, when the first render is on the page. */
  readonly onRendered: (root: Element) => void;

  /** The part to look at. */
  readonly children: ReactNode;
}

/**
 * Shows a part and reports what its first render put on the page. The report is made in a layout effect of the
 * parent, which runs after the first render is on the page and before any effect of the part runs, so it holds
 * what the part renders before its effects write anything.
 *
 * @param props - The callback and the part.
 * @returns The part inside one element.
 */
const FirstRender = ({ onRendered, children }: FirstRenderProps) => {
  const rootRef = useRef<HTMLDivElement>(null);

  useLayoutEffect(() => {
    if (rootRef.current !== null) {
      onRendered(rootRef.current);
    }
  }, [onRendered]);

  return <div ref={rootRef}>{children}</div>;
};

/**
 * Renders the notice with a value of the address and gives a test its parts.
 *
 * @param value - The value the notice gets first.
 * @returns The page, the callback, what the first render held and its status element, a reader of what the notice
 * holds now, and a function that gives the notice another value.
 */
const renderNotice = async (value: string | undefined) => {
  const onRead = vi.fn<() => void>();
  const first: { held: Held | undefined; status: Element | null } = { held: undefined, status: null };
  const onRendered = (root: Element): void => {
    first.held = heldIn(root);
    first.status = root.querySelector("[role='status']");
  };
  const treeOf = (now: string | undefined) => (
    <I18nProvider>
      <FirstRender onRendered={onRendered}>
        <GoogleNotice value={now} onRead={onRead} />
      </FirstRender>
    </I18nProvider>
  );
  const screen = await render(treeOf(value));

  return {
    screen,
    onRead,
    first,
    held: () => heldIn(screen.container),
    heightPx: () => screen.container.getBoundingClientRect().height,
    give: async (next: string | undefined): Promise<void> => {
      await screen.rerender(treeOf(next));
    },
  };
};

/**
 * Sets the width of the viewport for one test.
 *
 * @param widthPx - The width.
 * @returns A promise that settles when the viewport has the width.
 */
const setWidth = async (widthPx: number): Promise<void> => {
  await page.viewport(widthPx, 800);
  onTestFinished(async () => {
    await page.viewport(414, 896);
  });
};

/**
 * The props of {@link KeyText}.
 */
interface KeyTextProps {
  /** The code whose text is shown. */
  readonly code: GoogleResultCode;
}

/**
 * Shows the text of the key of a result code, as a part of the feature reads it.
 *
 * @param props - The code.
 * @returns One paragraph with the text.
 */
const KeyText = ({ code }: KeyTextProps) => {
  const { t } = useTranslation("account");

  return <p>{t(googleResultLook(code, "signIn").key)}</p>;
};

test("without a value the notice is one empty status element, takes no room and reads nothing", async () => {
  const { onRead, first, held, heightPx } = await renderNotice(undefined);

  expect(first.held).toEqual(atRest);
  expect(held()).toEqual(atRest);
  expect(heightPx()).toBe(0);
  expect(onRead).not.toHaveBeenCalled();
});

test("a cancel is written after the first render into the status element that was there", async () => {
  const { screen, onRead, first, held } = await renderNotice("cancelled");
  const status = screen.getByRole("status");

  expect(first.held).toEqual(atRest);
  await expect.element(status).toHaveTextContent(english.cancelled);
  await expect.element(status).toHaveAttribute("data-tone", "progress");
  expect(status.element()).toBe(first.status);
  expect(held()).toEqual({ statuses: [english.cancelled], alerts: [] });
  expect(onRead).toHaveBeenCalledOnce();
});

test.for(problemCodes)("%s is an alert added after the first render, with no trace id line", async (code) => {
  const { screen, onRead, first, held } = await renderNotice(code);

  expect(first.held).toEqual(atRest);
  await expect.element(screen.getByRole("alert")).toHaveTextContent(english[code]);
  await expect.element(screen.getByRole("alert")).toHaveAttribute("data-tone", "problem");
  expect(held()).toEqual({ statuses: [""], alerts: [english[code]] });
  expect(screen.container.textContent).toBe(english[code]);
  expect(screen.getByText(/Trace ID/u).elements()).toHaveLength(0);
  expect(onRead).toHaveBeenCalledOnce();
});

test.for([
  { name: "an unknown value", value: "nonsense" },
  { name: "the code connected of the account page", value: "connected" },
  { name: "the code google-in-use of the account page", value: "google-in-use" },
  { name: "a code with a capital letter", value: "Failed" },
  { name: "an empty value", value: "" },
  { name: "markup around a code", value: "<img src=x onerror=alert(1)><b>failed</b>" },
])("$name writes nothing, takes no room and is read", async ({ value }) => {
  const { screen, onRead, first, held, heightPx } = await renderNotice(value);

  expect(first.held).toEqual(atRest);
  await expect.poll(() => onRead.mock.calls).toHaveLength(1);
  expect(held()).toEqual(atRest);
  expect(screen.container.textContent).toBe("");
  expect(screen.container.querySelectorAll("img, b, script")).toHaveLength(0);
  expect(heightPx()).toBe(0);
});

test.for(["cancelled", "failed"] as const)("the text of %s stays after the value is taken away", async (code) => {
  const { screen, onRead, first, give } = await renderNotice(code);
  await expect.poll(() => screen.container.textContent).toBe(english[code]);
  const line = screen.getByText(english[code], { exact: true }).element();

  await give(undefined);

  expect(first.held).toEqual(atRest);
  expect(screen.container.textContent).toBe(english[code]);
  expect(line.isConnected).toBe(true);
  expect(onRead).toHaveBeenCalledOnce();
});

test("a later unknown value is read too, and leaves the text that was written", async () => {
  const { screen, onRead, first, held, give } = await renderNotice("account-exists");
  await expect.poll(() => screen.container.textContent).toBe(english["account-exists"]);

  await give("nonsense");

  expect(first.held).toEqual(atRest);
  await expect.poll(() => onRead.mock.calls).toHaveLength(2);
  expect(held()).toEqual({ statuses: [""], alerts: [english["account-exists"]] });
});

test("mounted twice, as the development build mounts a part, the notice writes its text once", async () => {
  const onRead = vi.fn<() => void>();
  const screen = await render(
    <StrictMode>
      <I18nProvider>
        <GoogleNotice value="account-exists" onRead={onRead} />
      </I18nProvider>
    </StrictMode>,
  );

  await expect.poll(() => heldIn(screen.container)).toEqual({ statuses: [""], alerts: [english["account-exists"]] });
  expect(screen.container.textContent).toBe(english["account-exists"]);
  expect(onRead).toHaveBeenCalled();
});

/**
 * Changes the language to Spanish and expects the Spanish text of a code, and nothing else, in a container.
 *
 * @param container - The element that holds the text.
 * @param code - The result code.
 * @returns A promise that settles when the text was read.
 */
const expectSpanishAfterChange = async (container: Element, code: GoogleResultCode): Promise<void> => {
  await setLanguage("es");

  await expect.poll(() => container.textContent).toBe(spanish[code]);
};

test.for(signInCodes)("the text of %s follows a change of the language", async (code) => {
  const { screen, first } = await renderNotice(code);

  expect(first.held).toEqual(atRest);
  await expect.poll(() => screen.container.textContent).toBe(english[code]);
  await expectSpanishAfterChange(screen.container, code);
});

test.for(everyCode)("the text key of %s has a text in both languages", async (code) => {
  const screen = await render(
    <I18nProvider>
      <KeyText code={code} />
    </I18nProvider>,
  );

  expect(screen.container.textContent).toBe(english[code]);
  await expectSpanishAfterChange(screen.container, code);
});

test("in a wide window the notice is 560 px wide, and its longest text wraps inside it", async () => {
  await setWidth(1280);
  const { screen, first } = await renderNotice("account-exists");

  expect(first.held).toEqual(atRest);
  await expect.element(screen.getByRole("alert")).toHaveTextContent(english["account-exists"]);
  const alert = screen.getByRole("alert").element();
  const block = alert.parentElement?.parentElement ?? alert;

  expect(block.getBoundingClientRect().width).toBe(noticeWidthPx);
  expect(alert.getBoundingClientRect().right).toBeLessThanOrEqual(noticeWidthPx);
  expect(alert.getBoundingClientRect().height).toBeGreaterThan(parseFloat(getComputedStyle(alert).lineHeight));
  expect(alert.scrollWidth).toBeLessThanOrEqual(alert.clientWidth);
});

test("at 320 px in Spanish the longest text wraps, nothing is cut and nothing forces a sideways scroll", async () => {
  await setWidth(narrowWidthPx);
  await setLanguage("es");
  const { screen, first } = await renderNotice("account-exists");

  expect(first.held).toEqual(atRest);
  await expect.element(screen.getByRole("alert")).toHaveTextContent(spanish["account-exists"]);
  const alert = screen.getByRole("alert").element();

  expect(alert.getBoundingClientRect().right).toBeLessThanOrEqual(narrowWidthPx);
  expect(alert.getBoundingClientRect().height).toBeGreaterThan(2 * parseFloat(getComputedStyle(alert).lineHeight));
  expect(alert.scrollWidth).toBeLessThanOrEqual(alert.clientWidth);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(narrowWidthPx);
});
