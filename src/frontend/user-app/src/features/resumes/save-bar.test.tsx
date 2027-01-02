import { useState } from "react";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { ApiHttpError, ApiNetworkError, ApiTimeoutError, ApiValidationError } from "@/api";
import type { ResumeChangePhase } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { pressByKey, renderScreen, waitForArrival } from "@/shared/testing";
import { SaveBar } from "./save-bar";
import type { SaveState } from "./save-bar";

const inPhase = (phase: ResumeChangePhase, error?: unknown): SaveState => ({ phase, error });

const onTryAgain = vi.fn<() => void>();

const onClose = vi.fn<() => void>();

/**
 * The bar with a button that is none of it and leads from one state to the next.
 */
const TestBar = ({ states }: { readonly states: readonly SaveState[] }) => {
  const [shown, setShown] = useState(states);
  const [now, ...later] = shown;

  return (
    <>
      {now && <SaveBar resumeId="$resumeId" save={now} onTryAgain={onTryAgain} onClose={onClose} />}
      <button
        type="button"
        onClick={() => {
          setShown(later);
        }}
      >
        Next
      </button>
    </>
  );
};

const next = page.getByRole("button", { name: "Next", exact: true });

const tryAgain = page.getByRole("button", { name: "Try again", exact: true });

const alert = page.getByRole("alert");

const openBar = async (...states: readonly SaveState[]) => {
  onTryAgain.mockClear();
  onClose.mockClear();
  const { screen, router } = await renderScreen(<TestBar states={states} />, { path: "/resumes/$resumeId" });
  await expect.element(page.getByRole("link").first()).toBeVisible();
  return { bar: screen.container, router };
};

const [green, muted, red] = ["rgb(24, 118, 58)", "rgb(85, 93, 104)", "rgb(192, 48, 61)"];

const failedText = "Your last changes may not be saved. The page shows what was saved before them.";

const elsewhereText =
  "This resume or your library was changed in another tab or on another device. The page now shows what is saved. " +
  "Your last changes are not part of it: make them again if you still want them.";

const lost = new ApiNetworkError();

const lostText = "The app cannot reach the server. Check your connection and try again.";

/**
 * What the bar shows in each phase. A phase without an entry does not compile.
 */
const phases = {
  rest: { en: "All changes are saved.", es: "Todos los cambios están guardados.", dot: green, buttons: [] },
  sending: { en: "Saving…", es: "Guardando…", dot: muted, buttons: [] },
  retrying: { en: "Saving…", es: "Guardando…", dot: muted, buttons: ["Try again"] },
  readingAgain: { en: "Saving…", es: "Guardando…", dot: muted, buttons: [] },
  failed: { en: `${failedText} ${lostText}`, es: /^Puede que tus últimos cambios/u, dot: red, buttons: ["Try again"] },
  refused: { en: elsewhereText, es: /cambió en otra pestaña/u, dot: red, buttons: ["Got it"] },
} as const satisfies Readonly<Record<ResumeChangePhase, unknown>>;

const phaseNames = Object.keys(phases) as readonly ResumeChangePhase[];

test.for(phaseNames)("in the phase %s the bar has its text, its dot and its button", async (phase) => {
  const { en, es, dot, buttons } = phases[phase];

  const { bar } = await openBar(inPhase(phase, lost));

  const line = page.getByText(en, { exact: true });
  await expect.element(line).toBeVisible();
  expect(getComputedStyle(line.element(), "::before").backgroundColor).toBe(dot);
  expect(Array.from(bar.querySelectorAll("button"), ({ textContent }) => textContent)).toEqual([...buttons, "Next"]);
  expect(bar.querySelectorAll("[role='alert']")).toHaveLength(dot === red ? 1 : 0);
  expect(bar.querySelectorAll("[role='status'], [aria-live], output")).toHaveLength(0);

  await setLanguage("es");

  await expect.element(page.getByText(es)).toBeVisible();
});

test.for([
  ["no answer in time", new ApiTimeoutError(), "The server did not answer in time. Try again."],
  ["an unknown error", undefined, undefined],
  [
    "a refusal without a text",
    new ApiHttpError(500, { traceId: "trace-of-the-failure" }),
    "The server failed to answer. Try again.",
  ],
] as const)("after %s the reason stands behind the text of the failure", async ([, error, reason]) => {
  await openBar(inPhase("failed", error));

  await expect.element(alert).toHaveTextContent(reason === undefined ? failedText : `${failedText} ${reason}`);
  const trace = page.getByText("Trace ID: trace-of-the-failure", { exact: true });
  expect(trace.elements()).toHaveLength(error instanceof ApiHttpError ? 1 : 0);
  expect(alert.element().textContent).not.toContain("Trace ID");
});

test("an answer that cannot be read has no reason, because its text asks to reload the page", async () => {
  await openBar(inPhase("failed", new ApiValidationError([])));

  await expect.element(alert).toBeVisible();
  expect(alert.element().textContent).toBe(failedText);
});

test("too many changes have their own reason and no trace id", async () => {
  await openBar(inPhase("failed", new ApiHttpError(429, { traceId: "trace", code: "RateLimited", errors: [] })));

  await expect.element(alert).toBeVisible();
  expect(alert.element().textContent).toBe(`${failedText} Too many attempts. Wait a few minutes and try again.`);
  expect(page.getByText(/Trace ID/u).elements()).toHaveLength(0);
});

test("a second failure is a new alert, also with the same text and with no phase between them", async () => {
  await openBar(inPhase("failed", lost), inPhase("failed", lost), inPhase("rest"));
  await expect.element(alert).toBeVisible();
  const first = alert.element();

  await next.click();

  await expect.poll(() => first.isConnected).toBe(false);
  expect(alert.element().textContent).toBe(first.textContent);
  await next.click();
  await expect.element(page.getByText("All changes are saved.", { exact: true })).toBeVisible();
  expect(alert.elements()).toHaveLength(0);
});

test("Try again stays and waits while it runs, and then starts nothing", async () => {
  await openBar(inPhase("failed", lost), inPhase("retrying"));
  await pressByKey(tryAgain);
  await expect.poll(() => onTryAgain).toHaveBeenCalledTimes(1);
  const button = tryAgain.element();

  await next.click();

  await expect.element(tryAgain).toHaveAttribute("aria-disabled", "true");
  expect(tryAgain.element()).toBe(button);
  await pressByKey(tryAgain);
  await waitForArrival();
  expect(onTryAgain).toHaveBeenCalledTimes(1);
});

test("a key that is held down presses Try again once", async () => {
  await openBar(inPhase("failed", lost));
  tryAgain.element().focus();

  await userEvent.keyboard("{Enter>4/}");

  await expect.poll(() => onTryAgain).toHaveBeenCalled();
  await waitForArrival();
  expect(onTryAgain).toHaveBeenCalledTimes(1);
});

test("Got it is handed out", async () => {
  await openBar(inPhase("refused"));

  await page.getByRole("button", { name: "Got it", exact: true }).click();

  await expect.poll(() => onClose).toHaveBeenCalledTimes(1);
  expect(onTryAgain).not.toHaveBeenCalled();
});

test("the links lead to the two regions of this page, and the one to the content leaves in a wide window", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(959, 800);
  const { bar } = await openBar(inPhase("rest"));
  const shownLinks = (): readonly (readonly (string | null)[])[] =>
    Array.from(bar.querySelectorAll("a"))
      .filter((link) => link.checkVisibility())
      .map((link) => [link.textContent, link.getAttribute("href"), link.getAttribute("aria-current")]);
  const toSections = ["To the sections", "/resumes/%24resumeId#choices", null];

  expect(shownLinks()).toEqual([toSections, ["To the content", "/resumes/%24resumeId#content", null]]);

  await page.viewport(960, 800);
  await expect.poll(shownLinks).toEqual([toSections]);
});
