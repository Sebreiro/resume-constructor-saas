import { createRef, useMemo, useSyncExternalStore } from "react";
import type { ReactNode } from "react";
import { beforeEach, expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { ApiNetworkError } from "@/api";
import type { ResumeChangePhase } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { applyChange, changesOf, choicesOf, resolveResume } from "@/shared/resume";
import type { LibraryInput, ResumeInput, ResumePress } from "@/shared/resume";
import {
  pressByKey,
  renderScreen,
  libraryOf,
  libraryItems,
  resumeOf,
  ticked,
  resumeLibrary,
  fullResume,
} from "@/shared/testing";
import { ComposerFrame } from "./composer-frame";
import type { SaveOutcome } from "./use-joined-announcements";

/**
 * What the page is drawn from. With a node the body is that node.
 */
interface Given {
  readonly title: string;
  readonly library: LibraryInput;
  readonly resume: ResumeInput;
  readonly save: SaveOutcome;
  readonly node: ReactNode;
}

const inPhase = (phase: ResumeChangePhase, error?: unknown): SaveOutcome => ({ phase, error, isDropped: false });

const atRest = inPhase("rest");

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

/**
 * The address of the page with the pattern of the app as its id, so the router of the test has one route for it.
 */
const address = "/resumes/$resumeId";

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
        resumeId="$resumeId"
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
  const rendered = await renderScreen(<TestPage />, { path: address });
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
  given.give({ save: inPhase("sending") });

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
    given.give({ save: inPhase(phase) });
    await expect.element(page.getByRole("alert")).toBeVisible();
    expect(sizes()).toEqual([0, 0]);
  }
});

/**
 * Scrolls the page until the top of an element stands at a place in the window.
 */
const bringTo = (locator: Locator, top: number): number => {
  window.scrollBy(0, placeOf(locator).top - top);
  const place = placeOf(locator).top;
  expect(Math.abs(place - top)).toBeLessThan(1);
  return place;
};

/**
 * Expects an element where it was in the window, to one pixel.
 */
const expectAt = (locator: Locator, top: number): void => {
  expect(Math.abs(placeOf(locator).top - top)).toBeLessThanOrEqual(1);
};

const spaceUnderBar = (element: Element | null): number =>
  (element?.getBoundingClientRect().top ?? Number.NaN) - bar().getBoundingClientRect().bottom;

/**
 * Expects an element under the bar with a space between them, to one pixel: a browser can scroll by whole pixels only.
 */
const expectSpace = (locator: Locator, space: number): void => {
  expect(Math.abs(spaceUnderBar(found(locator)) - space)).toBeLessThanOrEqual(1);
};

const failed = inPhase("failed", new ApiNetworkError());

const refused = inPhase("refused");

const alert = page.getByRole("alert");

const heightOfBar = (): number => bar().getBoundingClientRect().height;

test.for([414, 1000])("at %d pixels no row moves when the bar gets higher and lower again", async (width) => {
  await openPage({}, width);
  const top = bringTo(box("Fortran"), 300);
  const height = heightOfBar();

  given.give({ save: failed });
  await expect.element(alert).toBeVisible();

  expect(heightOfBar()).toBeGreaterThan(height + 40);
  expectAt(box("Fortran"), top);

  given.give({ save: atRest });
  await expect.element(alert).not.toBeInTheDocument();

  expect(heightOfBar()).toBe(height);
  expectAt(box("Fortran"), top);
});

test("a change that goes back in the step in which the bar gets higher leaves the rows in their place", async () => {
  await openPage();
  const before = given.now().resume;
  await pressByKey(button("Move down Work experience"));
  await expect.poll(() => given.now().resume).not.toBe(before);
  const top = bringTo(box("Wrote the stock list."), 300);

  given.give({ save: failed, resume: before });
  await expect.element(alert).toBeVisible();

  expect(sectionLinkTexts()[1]).toBe("Work experience");
  expect(placeOf(box("Wrote the stock list.")).top - top).toBeLessThanOrEqual(1);
});

test.for([
  { what: "has space", space: 20, change: {} },
  { what: "has space while its change goes back", space: 20, change: { resume: { ...fullResume } } },
  { what: "is covered a little while its change goes back", space: 4, change: { resume: { ...fullResume } } },
])("a row with focus that $what stands 16 pixels under the higher bar", async ({ space, change }) => {
  await openPage();
  found(box("Fortran")).focus();
  bringTo(box("Fortran"), heightOfBar() + space);

  given.give({ save: failed, ...change });
  await expect.element(alert).toBeVisible();

  expectSpace(box("Fortran"), 16);
  await expect.element(box("Fortran")).toHaveFocus();
});

test("in a low window the bar takes half of it, and its text scrolls in the bar", async () => {
  await openPage({}, 320, 400);
  found(box("Fortran")).focus();
  bringTo(box("Fortran"), 150);

  given.give({ save: refused });
  await expect.element(alert).toBeVisible();

  const inside = bar().firstElementChild;
  expect(heightOfBar()).toBe(200);
  expect(inside?.scrollHeight).toBeGreaterThan((inside?.clientHeight ?? Number.NaN) + 20);
  expectSpace(box("Fortran"), 16);
  found(toSections).focus();
  await expect.poll(() => placeOf(toSections).bottom).toBeLessThanOrEqual(200);
  expect(placeOf(toSections).top).toBeGreaterThanOrEqual(0);
});

test.for([atRest, failed])(
  "what a link leads to and what Tab goes back to is free of the bar: $phase",
  async (save) => {
    await openPage({ save }, 414, 600);
    const places: [string, number][] = [];

    for (const [name, heading] of [
      ["Skills", choices.getByRole("heading", { name: "Skills", exact: true })],
      ["Volunteering", box("Volunteering")],
      ["To the content", content.getByRole("heading", { name: "Content", exact: true })],
      ["To the sections", choices.getByRole("heading", { name: "Choose items", exact: true })],
    ] as const) {
      await link(name).click();
      await expect.element(heading).toHaveFocus();
      places.push([name, spaceUnderBar(found(heading))]);
    }
    expect(places.filter(([, space]) => space < 15.5 || space > 60)).toEqual([]);

    found(box("Fortran")).focus();
    for (let at = 0; at < 20; at += 1) {
      await userEvent.tab({ shift: true });
      places.push([document.activeElement?.id ?? "", spaceUnderBar(document.activeElement)]);
    }
    expect(new Set(places.map(([name]) => name)).size).toBeGreaterThan(10);
    expect(places.filter(([, space]) => space < 15.5)).toEqual([]);
  },
);

const made = libraryItems();

const numbers = Array.from({ length: 200 }, (_, at) => String(at + 1));

/**
 * A library whose first section is followed by one with 200 items, and a resume that shows everything of it.
 */
const longPage = {
  library: libraryOf({
    spokenLanguages: [made.language("Dutch"), made.language("Danish")],
    projects: numbers.map((number) => made.project(`project ${number}`)),
    certifications: [made.certification("license"), made.certification("badge"), made.certification("course")],
  }),
  resume: resumeOf(
    ticked("Dutch", "Danish", ...numbers.map((number) => `project ${number}`), "license", "badge", "course"),
  ),
};

test.for([
  { what: "past one item", name: "The badge", given: longPage },
  { what: "past a section of 200 items", name: "Languages", given: longPage },
  { what: "past a whole job", name: "Example Harbour Systems", given: atFirst },
  { what: "past an own section", name: "Volunteering", given: atFirst },
])("a button that moves $what stays in its place and keeps focus, down and up", async ({ name, given: start }) => {
  await openPage(start, 414, 700);
  const [down, up] = [button(`Move down ${name}`), button(`Move up ${name}`)];
  const before = given.now().resume;
  found(down).focus();
  const top = bringTo(down, 350);
  const atStart = window.scrollY;

  await userEvent.keyboard("{Enter}");
  await expect.poll(() => given.now().resume).not.toBe(before);
  await expect.poll(() => window.scrollY).toBeGreaterThan(atStart + 30);
  expectAt(down, top);
  await expect.element(down).toHaveFocus();

  found(up).focus();
  const topOfUp = placeOf(up).top;
  await userEvent.keyboard("{Enter}");
  await expect.poll(() => Math.abs(window.scrollY - atStart)).toBeLessThanOrEqual(1);
  expectAt(up, topOfUp);
  await expect.element(up).toHaveFocus();
});

test("a button that is pressed twenty times at one point of the window stays under the pointer", async () => {
  await openPage(longPage, 414, 700);
  const down = button("Move down The project 1");
  const top = bringTo(down, 400);
  const { left, width, height } = placeOf(down);

  for (const number of numbers.slice(1, 21)) {
    await userEvent.click(document.documentElement, {
      position: { x: left + width / 2, y: top + height / 2 + window.scrollY },
    });
    await expect
      .poll(() => found(box("The project 1")).compareDocumentPosition(found(box(`The project ${number}`))))
      .toBe(Node.DOCUMENT_POSITION_PRECEDING);
    expectAt(down, top);
  }
});

test("a pressed button that the bar covers a little stays in its place too", async () => {
  await openPage();
  const down = button("Move down Volunteering");
  found(down).focus();
  const top = bringTo(down, heightOfBar() + 4);

  await userEvent.keyboard("{Enter}");

  await expect.poll(() => sectionLinkTexts()[4]).toBe("Volunteering");
  expectAt(down, top);
});

test.for([
  ["Try again", failed, { save: inPhase("sending") }],
  ["Try again", failed, { save: refused, resume: { ...fullResume } }],
  ["Got it", refused, { save: atRest }],
] as const)("when %s leaves with focus on it, focus is on the first link of the bar", async ([name, now, later]) => {
  await openPage({ save: now });
  bringTo(box("Fortran"), 400);
  found(button(name)).focus();
  const top = placeOf(box("Fortran")).top;

  given.give(later);

  await expect.element(toSections).toHaveFocus();
  expect(button(name).elements()).toHaveLength(0);
  expectAt(box("Fortran"), top);
});

test("when a button of the bar leaves without focus, focus stays where it is", async () => {
  await openPage({ save: failed });
  found(box("Fortran")).focus();

  given.give({ save: atRest });

  await expect.element(button("Try again")).not.toBeInTheDocument();
  await expect.element(box("Fortran")).toHaveFocus();
});

test("when a button of the bar leaves and focus is nowhere, it stays nowhere", async () => {
  await openPage({ save: refused });

  given.give({ save: atRest });

  await expect.element(savedLine).toBeVisible();
  expect(button("Got it").elements()).toHaveLength(0);
  expect(document.body).toBe(document.activeElement);
});

/** The shared library after a change elsewhere: one job more at the top and no summary any more. */
const changedLibrary: LibraryInput = {
  ...resumeLibrary,
  summaries: [],
  jobs: [made.job("dockyard", made.role("welder", made.bullet("seam"))), ...resumeLibrary.jobs],
};

test("after a change elsewhere the first choice in the window stays in its place", async () => {
  await openPage({}, 414, 600);
  const top = bringTo(box("TypeScript"), heightOfBar() + 30);

  given.give({ library: changedLibrary });

  await expect.element(box("The seam")).toBeInTheDocument();
  expect(choices.getByRole("heading", { name: "Summaries", exact: true }).elements()).toHaveLength(0);
  expectAt(box("TypeScript"), top);
});

test("with no choice in the window the content stays in its place", async () => {
  await openPage({}, 414, 300);
  const top = bringTo(content, 100);

  given.give({ library: changedLibrary });

  await expect.element(box("The seam")).toBeInTheDocument();
  expectAt(content, top);
});

const without = (...ids: readonly string[]): ResumeInput => ({
  ...fullResume,
  items: fullResume.items.filter(({ itemId }) => !ids.includes(itemId)),
});

const [tools] = resumeLibrary.skillGroups;

test.for([
  {
    what: "the checkbox of its item",
    from: button("Move down TypeScript"),
    change: { resume: without(tools?.skills[0]?.id ?? "") },
    to: box("TypeScript"),
  },
  {
    what: "the heading of its section when the item is gone",
    from: box("TypeScript"),
    change: { library: { ...resumeLibrary, skillGroups: resumeLibrary.skillGroups.slice(1) } },
    to: choices.getByRole("heading", { name: "Skills", exact: true }),
  },
  {
    what: "the checkbox of its own section when the item is gone",
    from: box("Beach clean-up"),
    change: {
      library: {
        ...resumeLibrary,
        customSections: resumeLibrary.customSections.map((section) => ({
          ...section,
          items: section.items.slice(0, 1),
        })),
      },
    },
    to: box("Volunteering"),
  },
  {
    what: "the heading of the choices when the section is gone",
    from: box("TypeScript"),
    change: { library: { ...resumeLibrary, skillGroups: [] } },
    to: choices.getByRole("heading", { name: "Choose items", exact: true }),
  },
])("when a control with focus is gone, focus goes to $what", async ({ from, change, to }) => {
  await openPage({}, 414, 600);
  found(from).focus();

  given.give(change);

  await expect.element(to).toHaveFocus();
  expect(spaceUnderBar(found(to))).toBeGreaterThan(15.5);
  expect(placeOf(to).bottom).toBeLessThan(601);
});

test("when a control without focus is gone, focus stays nowhere", async () => {
  await openPage();

  given.give({ library: { ...resumeLibrary, skillGroups: [] } });

  await expect.element(box("TypeScript")).not.toBeInTheDocument();
  expect(document.activeElement).toBe(document.body);
});

test("the settings of the root come with the bar and leave when a node takes its place", async () => {
  const { style } = document.documentElement;
  await openPage();
  expect(style.getPropertyValue("--bar-height")).toBe(`${String(heightOfBar())}px`);
  expect(style.getPropertyValue("overflow-anchor")).toBe("none");

  given.give({ node: loading });

  await expect.element(choices).not.toBeInTheDocument();
  expect(document.documentElement.getAttribute("style") ?? "").toBe("");
});

/**
 * Moves the time by hand, and waits until the page has drawn what came of it.
 */
const passTime = async (milliseconds: number): Promise<void> => {
  await vi.advanceTimersByTimeAsync(milliseconds);
  await new Promise(requestAnimationFrame);
};

/**
 * Opens the page with a time that only the test moves.
 */
const openWithHeldTime = async (part: Partial<Given> = {}) => {
  const { screen } = await openPage(part);
  vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
  onTestFinished(() => {
    vi.useRealTimers();
  });
  return screen;
};

/**
 * Gives the text of the region without the signs around the names.
 */
const said = (): string => found(page.getByRole("status")).textContent.replaceAll(/[\u2068\u2069]/gu, "");

/**
 * Expects that the region speaks when half a second is over, and not before.
 */
const expectSaidAfterPause = async (text: string): Promise<void> => {
  await passTime(499);
  expect(said()).toBe("");
  await passTime(1);
  expect(said()).toBe(text);
};

const expectNothingSaid = async (): Promise<void> => {
  await passTime(1000);
  expect(said()).toBe("");
};

const volunteeringMoved = "Volunteering: now 4 of 9.";

const moveVolunteering = async (): Promise<void> => {
  const before = given.now().resume;
  await pressByKey(button("Move down Volunteering"));
  await expect.poll(() => given.now().resume).not.toBe(before);
};

const pressTools = async (isTicked: boolean): Promise<void> => {
  await box("Tools").click();
  await expect.poll(() => found(box("Tools")).matches(":checked")).toBe(isTicked);
};

test("a move is said half a second after the press, and the next press empties the region", async () => {
  await openWithHeldTime();

  await moveVolunteering();
  await expectSaidAfterPause(volunteeringMoved);

  await pressByKey(button("Move up Volunteering"));

  await expect.poll(said).toBe("");
  await expectSaidAfterPause("Volunteering: now 3 of 9.");
});

test("what quick presses did is said together, and two moves of the sections only once", async () => {
  await openWithHeldTime();

  await pressTools(false);
  await passTime(400);
  await pressByKey(button("Move down Work experience"));
  await passTime(400);
  await moveVolunteering();

  await expectSaidAfterPause("Tools: 2 ticked items under it are no longer shown. Volunteering: now 4 of 9.");
});

test("a press that undoes the one before takes its text away", async () => {
  await openWithHeldTime();
  await pressTools(false);
  await passTime(400);

  await pressTools(true);

  await expectNothingSaid();
});

test("a tick of a single item says nothing and empties the region", async () => {
  await openWithHeldTime();
  await moveVolunteering();
  await passTime(500);
  expect(said()).toBe(volunteeringMoved);

  await box("Fortran").click();

  await expect.poll(said).toBe("");
  await expectNothingSaid();
});

test("a press on a button that is not available leaves the region and what waits", async () => {
  await openWithHeldTime();
  const atEnd = button("Move up Work experience");
  await moveVolunteering();
  await passTime(400);

  await pressByKey(atEnd);
  await passTime(100);

  expect(said()).toBe(volunteeringMoved);
  await pressByKey(atEnd);
  await passTime(1000);
  expect(said()).toBe(volunteeringMoved);
  expect(onPress).toHaveBeenCalledTimes(1);
});

test.for(["failed", "readingAgain", "refused"] as const)("the phase %s drops what waits", async (phase) => {
  await openWithHeldTime();
  await moveVolunteering();

  given.give({ resume: fullResume, save: inPhase(phase) });

  await expectNothingSaid();
  expect(vi.getTimerCount()).toBe(0);
});

test.for([
  ["went well", inPhase("rest"), "All changes are saved."],
  ["ended because the changes were dropped", { ...inPhase("rest"), isDropped: true }, ""],
  ["went on to another read", inPhase("readingAgain"), ""],
] as const)("when Try again %s, the region says so or nothing", async ([, save, expected]) => {
  await openWithHeldTime({ save: inPhase("retrying") });

  given.give({ save });
  await passTime(500);

  expect(said()).toBe(expected);
});

test("the rest after a press is not said", async () => {
  await openWithHeldTime({ save: inPhase("sending") });

  given.give({ save: atRest });

  await expectNothingSaid();
});

test("a press takes back the word that everything is saved", async () => {
  await openWithHeldTime({ save: inPhase("retrying") });
  given.give({ save: atRest });
  await passTime(400);

  await box("Fortran").click();
  await expect.element(box("Fortran")).toBeChecked();

  await expectNothingSaid();
});

test.for([
  ["Try again", "failed"],
  ["Got it", "refused"],
] as const)("%s empties the region", async ([name, phase]) => {
  await openWithHeldTime({ save: inPhase(phase) });
  announceRef.current?.("The page now shows newer saved changes.");
  await passTime(500);
  expect(said()).not.toBe("");

  await button(name).click();

  await expect.poll(said).toBe("");
});

test("Try again that waits already leaves the region", async () => {
  await openWithHeldTime({ save: inPhase("retrying") });
  announceRef.current?.("The page now shows newer saved changes.");
  await passTime(500);

  await pressByKey(button("Try again"));
  await passTime(1000);

  expect(said()).toBe("The page now shows newer saved changes.");
});

test("a text of the page waits with the ones of the presses and is said once", async () => {
  await openWithHeldTime();

  await moveVolunteering();
  announceRef.current?.("Your earlier changes are being sent again too.");
  announceRef.current?.("Your earlier changes are being sent again too.");
  await passTime(500);

  expect(said()).toBe(`${volunteeringMoved} Your earlier changes are being sent again too.`);
});

test("a change elsewhere says nothing by itself", async () => {
  await openWithHeldTime();

  given.give({ library: changedLibrary });
  await expect.element(box("The seam")).toBeInTheDocument();

  await expectNothingSaid();
});

test("after a node took the place of the resume, or the page left, nothing is said and no timer is left", async () => {
  const screen = await openWithHeldTime();
  await moveVolunteering();

  given.give({ node: loading });

  await expectNothingSaid();
  announceRef.current?.("The page now shows newer saved changes.");
  expect(vi.getTimerCount()).toBe(1);
  await screen.unmount();
  expect(vi.getTimerCount()).toBe(0);
  expect(announceRef.current).toBe(null);
});
