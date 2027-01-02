import { expect, test } from "vitest";
import { userEvent } from "vitest/browser";
import { applyAccountMock, applyResumesMock, releaseHeldResumeRequests, sessionQueryOptions } from "@/api";
import type { LibraryResponseDto, ResumeResponseDto } from "@/api";
import { fullResume, generatedCase, pressByKey, resumeLibrary, waitForArrival } from "@/shared/testing";
import {
  alert,
  answerAll,
  box,
  button,
  choices,
  content,
  openComposer,
  openLoaded,
  readsNow,
  saidText,
  savedLine,
  savingLine,
  sentOperations,
  shownText,
  title,
} from "./composer-test-page";

const id = fullResume.id;

const failedText = "Your last changes may not be saved.";

const elsewhereText = "was changed in another tab or on another device.";

const tickTools = (name: "Fortran" | "PostgreSQL"): Promise<void> => box(name).click();

const moveDutch = (): Promise<void> => pressByKey(button("Move down Dutch"));

/**
 * Reads whether Fortran and PostgreSQL are in the content and whether Dutch stands before English there.
 */
const contentNow = () => {
  const text = shownText();
  return {
    fortran: text.includes("Fortran"),
    postgres: text.includes("PostgreSQL"),
    dutchFirst: text.indexOf("Dutch") < text.indexOf("English"),
  };
};

/**
 * Presses three times; the first change is stored and the second one fails.
 */
const failSecondOfThree = async () => {
  const opened = await openLoaded({ calls: { showResumeItems: "loading" } });
  await tickTools("Fortran");
  await tickTools("PostgreSQL");
  await moveDutch();
  await expect.poll(contentNow).toEqual({ fortran: true, postgres: false, dutchFirst: false });
  await expect.poll(sentOperations).toEqual(["showResumeItems"]);
  await applyResumesMock({ calls: { showResumeItems: "failed" } });
  releaseHeldResumeRequests();
  await expect.element(alert.filter({ hasText: failedText })).toBeVisible();
  await applyResumesMock({ calls: { showResumeItems: "ok" } });
  return opened;
};

test("the change that fails goes back with the one behind it, and Try again sends both in their order", async () => {
  await failSecondOfThree();
  await expect.poll(contentNow).toEqual({ fortran: true, postgres: true, dutchFirst: true });
  await expect.element(box("PostgreSQL")).toBeChecked();
  expect(sentOperations()).toHaveLength(2);

  await pressByKey(button("Try again"));

  await expect.element(savedLine).toBeVisible();
  expect(contentNow()).toEqual({ fortran: true, postgres: false, dutchFirst: false });
  expect(sentOperations().slice(2)).toEqual(["showResumeItems", "orderResumeItems"]);
  await expect.poll(saidText).toBe("All changes are saved.");
});

test("a new press takes the failed changes along, and the region says so", async () => {
  await failSecondOfThree();

  await box("Crafts").click();

  await expect.element(savedLine).toBeVisible();
  expect(contentNow()).toEqual({ fortran: true, postgres: false, dutchFirst: false });
  expect(shownText()).toContain("Bookbinding");
  expect(sentOperations().slice(2)).toEqual(["showResumeItems", "orderResumeItems", "showResumeItems"]);
  await expect.poll(saidText).toMatch(/^Your earlier changes are being sent again too\./u);
});

/**
 * The resume after another tab took the ticks of the languages away.
 */
const changedElsewhere: ResumeResponseDto = {
  ...fullResume,
  revision: 40,
  items: fullResume.items.filter(({ itemId }) => !resumeLibrary.spokenLanguages.some((one) => one.id === itemId)),
};

/**
 * Opens the page, changes the resume in another tab, and presses; the server refuses what the press sends.
 */
const pressAfterChangeElsewhere = async (refusal: "NotFound" | "OrderChanged") => {
  const opened = await openLoaded();
  await applyResumesMock({
    resumes: [changedElsewhere],
    calls: { orderResumeItems: refusal, getResume: "loading" },
  });
  await moveDutch();
  await expect.poll(readsNow).toMatchObject({ resume: 2 });
  return opened;
};

test.for(["NotFound", "OrderChanged"] as const)(
  "after %s the page shows what is stored and says why",
  async (refusal) => {
    const { queryClient } = await pressAfterChangeElsewhere(refusal);
    await expect.element(savingLine).toBeVisible();
    expect(alert.elements()).toHaveLength(0);
    expect(shownText()).toContain("Dutch");

    releaseHeldResumeRequests();

    await expect.element(alert.filter({ hasText: elsewhereText })).toBeVisible();
    expect(shownText()).not.toContain("Dutch");
    await expect.element(box("Dutch Native")).not.toBeChecked();
    expect(queryClient.getQueryState(sessionQueryOptions().queryKey)?.dataUpdateCount).toBe(2);
    expect([readsNow(), sentOperations()]).toEqual([{ library: 2, resume: 2 }, ["orderResumeItems"]]);
    await waitForArrival();
    expect(saidText()).toBe("");

    await pressByKey(button("Got it"));

    await expect.element(savedLine).toBeVisible();
    expect(alert.elements()).toHaveLength(0);
  },
);

test("when the read after a refusal fails, Try again reads once more and sends nothing that was refused", async () => {
  await openLoaded();
  await applyResumesMock({
    resumes: [changedElsewhere],
    calls: { orderResumeItems: "OrderChanged", getResume: "failed" },
  });
  await moveDutch();
  await expect.element(alert.filter({ hasText: failedText })).toBeVisible();
  await expect.poll(contentNow).toMatchObject({ dutchFirst: true });
  await applyResumesMock({ calls: { orderResumeItems: "ok", getResume: "ok" } });

  await pressByKey(button("Try again"));

  await expect.element(alert.filter({ hasText: elsewhereText })).toBeVisible();
  expect(shownText()).not.toContain("Dutch");
  expect(sentOperations()).toEqual(["orderResumeItems"]);
});

test("a session that cannot be read after a refusal is a failed read, and nothing else is asked", async () => {
  await openLoaded({ calls: { orderResumeItems: "OrderChanged" } });
  await applyAccountMock({ session: "failed" });

  await moveDutch();

  await expect.element(alert.filter({ hasText: failedText })).toBeVisible();
  expect(readsNow()).toEqual({ library: 1, resume: 1 });
  await applyAccountMock({ session: "signed-in" });
  await pressByKey(button("Try again"));
  await expect.element(alert.filter({ hasText: elsewhereText })).toBeVisible();
  expect([readsNow(), sentOperations()]).toEqual([{ library: 2, resume: 2 }, ["orderResumeItems"]]);
});

test("a resume that is gone when a change is sent shows the page of one that is not there", async () => {
  const { queue } = await openLoaded();
  await applyResumesMock({ resumes: [] });

  await tickTools("Fortran");

  await expect.element(title).toHaveTextContent("Resume not found");
  await expect.element(title).toHaveFocus();
  expect([choices, content, savedLine, alert].flatMap((part) => part.elements())).toEqual([]);
  expect(queue.hasUnsaved()).toBe(false);
  expect(queue.stateOf(id)).toMatchObject({ phase: "rest" });
});

test("a page that is left and opened again shows the change that is still on its way", async () => {
  const { router, queue } = await openLoaded({ calls: { showResumeItems: { late: "failed" } } });
  await tickTools("Fortran");
  await expect.poll(sentOperations).toHaveLength(1);
  await router.navigate({ to: "/resumes" });
  await expect.element(content).not.toBeInTheDocument();

  await router.navigate({ to: "/resumes/$resumeId", params: { resumeId: id } });

  await expect.poll(contentNow).toMatchObject({ fortran: true });
  await expect.element(savingLine).toBeVisible();

  releaseHeldResumeRequests();

  await expect.element(alert.filter({ hasText: failedText })).toBeVisible();
  expect(contentNow()).toMatchObject({ fortran: false });
  await router.navigate({ to: "/resumes" });
  await applyResumesMock({ calls: { showResumeItems: "ok" } });
  await router.navigate({ to: "/resumes/$resumeId", params: { resumeId: id } });
  await expect.element(alert.filter({ hasText: failedText })).toBeVisible();

  await pressByKey(button("Try again"));

  await expect.element(savedLine).toBeVisible();
  expect(contentNow()).toMatchObject({ fortran: true });
  expect(queue.hasUnsaved()).toBe(false);
});

const topOf = (element: Element): number => element.getBoundingClientRect().top;

test.for(["Fortran", "Move down TypeScript"])(
  "on an address with a section, %s stays in its place at its press, and the rows do when it fails",
  async (name) => {
    await openLoaded(
      { calls: { showResumeItems: { late: "failed" }, orderResumeItems: { late: "failed" } } },
      { hash: "#skills", size: [414, 800] },
    );
    const control = name === "Fortran" ? box(name) : button(name);
    await expect.poll(() => document.getElementById("skills")?.contains(document.activeElement)).toBe(true);
    control.element().focus({ preventScroll: true });
    window.scrollBy(0, topOf(control.element()) - 400);
    await expect.poll(() => Math.abs(topOf(control.element()) - 400)).toBeLessThan(1);
    const [element, top] = [control.element(), topOf(control.element())];
    const stays = name === "Fortran" ? element : box("Tools").element();

    await userEvent.keyboard(name === "Fortran" ? " " : "{Enter}");
    await expect.element(savingLine).toBeVisible();
    expect(Math.abs(topOf(element) - top)).toBeLessThanOrEqual(1);
    await expect.poll(sentOperations).toHaveLength(1);
    const topOfOther = topOf(stays);
    releaseHeldResumeRequests();
    await expect.element(alert).toBeVisible();

    expect(Math.abs(topOf(stays) - topOfOther)).toBeLessThanOrEqual(1);
    expect(document.activeElement).toBe(element);
  },
);

/**
 * Writes a generated library and its resume as the server would send them: each id in the form of the contract, and
 * each item with a version. A section that the contract does not know is left out.
 */
const asAnswers = (seed: number): { library: LibraryResponseDto; resume: ResumeResponseDto } => {
  const idOf = (name: string): string => `01990000-0000-7000-8000-${name.replaceAll(/\D/gu, "").padStart(12, "9")}`;
  const answerOf = (_key: string, value: unknown): unknown => {
    if (typeof value !== "object" || value === null || Array.isArray(value)) {
      return value;
    }
    const ids = Object.entries(value).filter(([key]) => key === "id" || key === "itemId");
    return { ...value, ...Object.fromEntries(ids.map(([key, name]) => [key, idOf(String(name))])), version: 1 };
  };
  const { library, resume } = generatedCase(seed);
  const sections = resume.sections.filter(({ section }) => section !== "Hobbies");
  const made = { ...resume, sections, id: "77", name: `Seed ${String(seed)}`, revision: 1 };
  return JSON.parse(JSON.stringify({ library, resume: made }, answerOf)) as ReturnType<typeof asAnswers>;
};

test.for(Array.from({ length: 50 }, (_case, at) => at + 1))(
  "generated resume %i: what a press shows before the answer is what stays after it",
  async (seed) => {
    const { library, resume } = asAnswers(seed);
    const calls = { showResumeItems: "loading", orderResumeItems: "loading", orderResumeSections: "loading" } as const;
    const { queue, screen } = await openLoaded({ library, resumes: [resume], calls }, { resumeId: resume.id });
    const boxes = [...document.querySelectorAll<HTMLInputElement>("#choices input")];
    const moves = [...document.querySelectorAll<HTMLElement>("#choices button[aria-label^='Move']")];
    const available = moves.filter((move) => move.getAttribute("aria-disabled") !== "true");
    const pressed = [boxes[seed % boxes.length], available[seed % available.length], boxes.at(-1)];

    for (const control of pressed) {
      control?.click();
      await new Promise(requestAnimationFrame);
    }

    const pageNow = () => [
      shownText(),
      ...[...document.querySelectorAll<HTMLInputElement>("#choices input")].map(
        (one) => `${one.id} ${String(one.checked)}`,
      ),
    ];
    const shown = pageNow();
    await answerAll(queue);
    await expect.element(savedLine).toBeVisible();
    expect(pageNow()).toEqual(shown);

    await screen.unmount();
    await openComposer({ resumeId: resume.id });
    await expect.element(content).toBeVisible();
    expect(pageNow()).toEqual(shown);
  },
);
