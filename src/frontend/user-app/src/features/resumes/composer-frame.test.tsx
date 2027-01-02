import { createRef, useMemo, useSyncExternalStore } from "react";
import type { ReactNode } from "react";
import { beforeEach, expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { setLanguage } from "@/shared/i18n";
import { applyChange, changesOf, choicesOf, resolveResume } from "@/shared/resume";
import type { LibraryInput, ResumeInput, ResumePress } from "@/shared/resume";
import { fullResume, libraryOf, pressByKey, renderScreen, resumeLibrary, resumeOf } from "@/shared/testing";
import { ComposerFrame } from "./composer-frame";
import type { SaveState } from "./save-bar";

/**
 * What the page is drawn from. With a node the body is that node.
 */
interface Given {
  readonly title: string;
  readonly library: LibraryInput;
  readonly resume: ResumeInput;
  readonly save: SaveState;
  readonly node: ReactNode;
}

const atRest: SaveState = { phase: "rest", error: undefined };

const atFirst: Given = {
  title: "Lead engineer, ports",
  library: resumeLibrary,
  resume: fullResume,
  save: atRest,
  node: undefined,
};

/**
 * The values of the page outside of it, as the cache and the queue hold them, so a test changes them without a press.
 */
const given = (() => {
  const listeners = new Set<() => void>();
  let now = atFirst;
  return {
    now: () => now,
    give: (part: Partial<Given>): void => {
      now = { ...now, ...part };
      [...listeners].forEach((listener) => {
        listener();
      });
    },
    follow: (listener: () => void) => {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
  };
})();

const announceRef = createRef<(text: string) => void>();

const onPress = vi.fn((press: ResumePress): void => {
  const { library, resume } = given.now();
  given.give({ resume: changesOf(library, resume, press).reduce(applyChange, resume) });
});

const buttons = { onTryAgain: vi.fn<() => void>(), onClose: vi.fn<() => void>() };

/**
 * The composer with the room that every page of the app has around it. A press changes the resume at once and stores
 * nothing.
 */
const TestPage = () => {
  const { title, library, resume, save, node } = useSyncExternalStore(given.follow, given.now);
  const choices = useMemo(() => choicesOf(library, resume), [library, resume]);
  const content = useMemo(() => resolveResume(library, resume), [library, resume]);

  return (
    <main style={{ maxWidth: 1120, margin: "0 auto", padding: "16px 24px 48px" }}>
      <ComposerFrame
        title={title}
        resumeId="one"
        announceRef={announceRef}
        body={
          node === undefined
            ? { kind: "loaded", choices, content, save, onPress, ...buttons }
            : { kind: "instead", node }
        }
      />
    </main>
  );
};

beforeEach(() => {
  given.give(atFirst);
  vi.clearAllMocks();
});

const title = page.getByRole("heading", { level: 1 });

/**
 * Opens the page in a window of a size, for values that are not the ones of the shared fixtures where a test says so.
 */
const openPage = async (part: Partial<Given> = {}, width = 414, height = 800) => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(width, height);
  given.give(part);
  const rendered = await renderScreen(<TestPage />, { path: "/resumes/one" });
  await expect.element(title).toBeVisible();
  return rendered;
};

const found = (locator: Locator): ReturnType<Locator["element"]> => {
  const [element, ...more] = locator.elements();
  if (element === undefined || more.length > 0) {
    throw new Error(`The page has ${String(more.length)} more or none of ${locator.selector}.`);
  }
  return element;
};

const placeOf = (locator: Locator): DOMRect => found(locator).getBoundingClientRect();

const choices = page.getByRole("region", { name: /^(?:Choose items|Elige elementos)$/u });

const content = page.getByRole("region", { name: /^(?:Content|Contenido)$/u });

const link = (name: string): Locator => page.getByRole("link", { name, exact: true });

const button = (name: string): Locator => page.getByRole("button", { name, exact: true });

const box = (name: string): Locator => choices.getByRole("checkbox", { name, exact: true });

const sentence = page.getByText("Tick what this resume shows. Each tick and each move is saved at once.");

const loading = <p>The node in its place</p>;

const savedLine = page.getByText(/^(?:All changes are saved|Todos los cambios están guardados)\.$/u);

const toSections = page.getByRole("link", { name: /^(?:To the sections|A las secciones)$/u });

const bar = (): Element => {
  const element = found(toSections).closest("div")?.parentElement;
  if (element === null || element === undefined) {
    throw new Error("The link to the sections is in no bar.");
  }
  return element;
};

const sectionLinkTexts = (): readonly (string | null)[] =>
  page
    .getByRole("navigation", { name: "Sections of this resume" })
    .getByRole("link")
    .elements()
    .map((element) => element.textContent);

test("a press goes out once and changes the choices, the content and the bar of one page", async () => {
  await openPage();
  await expect.element(savedLine).toBeVisible();

  await box("Fortran").click();
  given.give({ save: { phase: "sending", error: undefined } });

  await expect.element(box("Fortran")).toBeChecked();
  await expect.element(content.getByText("Fortran", { exact: true })).toBeVisible();
  await expect.element(page.getByText("Saving…", { exact: true })).toBeVisible();
  expect(savedLine.elements()).toHaveLength(0);
  expect(onPress.mock.calls).toEqual([
    [{ kind: "tick", itemId: resumeLibrary.skillGroups[0]?.skills[1]?.id, isShown: true }],
  ]);
});

test("at rest the page has one status, which is empty, and no alert", async () => {
  await openPage();

  const statuses = page.getByRole("status").elements();
  expect(statuses.map(({ textContent }) => textContent)).toEqual([""]);
  expect(page.getByRole("alert").elements()).toHaveLength(0);
  expect(found(title).nextElementSibling).toBe(statuses[0]);
});

/**
 * Gives the parts that stand over the body, which every state of the page has.
 */
const partsOverBody = (): readonly (Element | undefined)[] => [
  found(title),
  found(page.getByRole("status")),
  found(sentence),
  found(link("Back to your resumes")),
  page.getByRole("link", { name: "Edit your library", exact: true }).elements()[0],
];

test("the title keeps its element and its focus when the resume comes and when it leaves", async () => {
  await openPage({ node: loading, title: "Resume" });
  const before = partsOverBody();
  const expectSameParts = async () => {
    partsOverBody().forEach((part, at) => {
      expect(part).toBe(before[at]);
    });
    await expect.element(title).toHaveFocus();
  };
  found(title).focus();

  given.give({ node: undefined, title: atFirst.title });

  await expect.element(choices).toBeVisible();
  await expect.element(title).toHaveTextContent(atFirst.title);
  await expectSameParts();

  given.give({ node: loading });

  await expect.element(choices).not.toBeInTheDocument();
  await expectSameParts();
});

test("with a node in the place of the resume there is no bar, no choices and no content", async () => {
  await openPage({ node: loading });

  expect(partsOverBody()).not.toContain(undefined);
  await expect.element(page.getByText("The node in its place")).toBeVisible();
  expect(page.getByRole("heading").elements()).toHaveLength(1);
  expect(page.getByRole("link").elements()).toHaveLength(2);
  expect(page.getByRole("region").elements()).toHaveLength(0);
  expect(savedLine.elements()).toHaveLength(0);
});

test("an empty library has the bar, a sentence and the head of the content, and no section links", async () => {
  await openPage({ library: libraryOf({ profile: { fullName: "Iris Falk" } }), resume: resumeOf() });

  await expect.element(savedLine).toBeVisible();
  await expect.element(choices.getByText(/^Your library has nothing to tick yet/u)).toBeVisible();
  await expect.element(choices.getByRole("link", { name: "Edit your library", exact: true })).toBeVisible();
  await expect.element(content.getByText("Iris Falk")).toBeVisible();
  await expect.element(content.getByText(/^Nothing is shown yet/u)).toBeVisible();
  expect(page.getByRole("navigation").elements()).toHaveLength(0);
  expect(choices.getByRole("button").elements()).toHaveLength(0);
});

test("Tab goes from the links under the title through the bar, the new items and the sections on", async () => {
  await openPage();
  const stops: (string | undefined)[] = [];
  found(title).focus();

  for (let at = 0; at < 18; at += 1) {
    await userEvent.tab();
    const stop = document.activeElement;
    stops.push(stop instanceof HTMLInputElement ? "a choice" : (stop?.textContent ?? undefined));
  }

  expect(stops).toEqual(
    [
      "Back to your resumes",
      "Edit your library",
      "To the sections",
      "To the content",
      "Go to the first new item",
      "Leave out all new items",
      ...sectionLinkTexts(),
      "a choice",
    ].slice(0, 18),
  );
  expect(sectionLinkTexts()).toHaveLength(11);
});

test("after the choices Tab goes to the content, which has a stop of its own in a wide window", async () => {
  await openPage({}, 1000);
  found(choices.getByRole("link", { name: "Edit your library", exact: true })).focus();

  await userEvent.tab();

  await expect.element(page.getByRole("group", { name: "Content", exact: true })).toHaveFocus();
});

test.for([
  [960, 488.4, 399.6],
  [1168, 602.8, 493.2],
  [1400, 602.8, 493.2],
] as const)("at %d pixels the choices and the content stand side by side, 11 to 9", async ([width, left, right]) => {
  await openPage({}, width);

  expect(placeOf(choices).width).toBeCloseTo(left, 0);
  expect(placeOf(content).width).toBeCloseTo(right, 0);
  expect(placeOf(content).left - placeOf(choices).right).toBeCloseTo(24, 0);
  expect(placeOf(content).top).toBe(placeOf(choices).top);
  expect(placeOf(choices).top - bar().getBoundingClientRect().bottom).toBeCloseTo(16, 0);
  expect(placeOf(toSections).height).toBeGreaterThan(0);
  expect(link("To the content").elements()).toHaveLength(0);
});

test("below 960 pixels the content stands under the choices, and the bar leads to it", async () => {
  await openPage({}, 959);

  expect(placeOf(content).top - placeOf(choices).bottom).toBeCloseTo(48, 0);
  expect(placeOf(content).width).toBe(placeOf(choices).width);

  await link("To the content").click();

  await expect.element(content.getByRole("heading", { name: "Content", exact: true })).toHaveFocus();
  expect(placeOf(content).top).toBeLessThan(200);
});

test("the links name the head and each section in the order of the resume, also after a move", async () => {
  await openPage();
  const atFirstShown =
    "Name and contacts, Work experience, Summaries, Volunteering, Skills, Education, Reading, Languages, " +
    "Certifications, Projects, Prizes";
  expect(sectionLinkTexts().join(", ")).toBe(atFirstShown);

  await pressByKey(button("Move down Work experience"));

  await expect
    .poll(() => sectionLinkTexts().slice(0, 3))
    .toEqual(["Name and contacts", "Summaries", "Work experience"]);
  await link("Volunteering").click();
  await expect.element(box("Volunteering")).toHaveFocus();
});

test.for([414, 1000])("at %d pixels the bar stays at the top of the window while the page scrolls", async (width) => {
  await openPage({}, width, 600);
  expect(bar().getBoundingClientRect().top).toBeGreaterThan(100);

  window.scrollTo(0, 2000);

  await expect.poll(() => window.scrollY).toBe(2000);
  expect(bar().getBoundingClientRect().top).toBe(0);
  const { left, width: barWidth, height } = bar().getBoundingClientRect();
  const onTop = document.elementFromPoint(left + barWidth / 2, height - 2);
  expect(bar().contains(onTop)).toBe(true);
});

test.for(["en", "es"] as const)("at 320 pixels the bar wraps and nothing scrolls sideways, in %s", async (language) => {
  await setLanguage(language);
  await openPage({ title: "W".repeat(200) }, 320);
  const sizes = () =>
    [document.documentElement, bar().firstElementChild].map((box) => (box?.scrollWidth ?? 0) - (box?.clientWidth ?? 0));

  expect(sizes()).toEqual([0, 0]);
  expect(placeOf(toSections).top).toBeGreaterThanOrEqual(placeOf(savedLine).bottom);

  for (const phase of ["failed", "refused"] as const) {
    given.give({ save: { phase, error: undefined } });
    await expect.element(page.getByRole("alert")).toBeVisible();
    expect(sizes()).toEqual([0, 0]);
  }
});
