import { page } from "vitest/browser";
import { expect, test } from "vitest";
import {
  applyAccountMock,
  applyLibraryMock,
  applyResumesMock,
  mockEmptyLibrary,
  releaseHeldLibraryRequests,
  releaseHeldResumeRequests,
  resumesQueryOptions,
} from "@/api";
import { fullResume, pressByKey, resumeLibrary, waitForArrival } from "@/shared/testing";
import { focusPageTitle } from "@/shared/ui";
import {
  alert,
  box,
  button,
  choices,
  content,
  fillServer,
  openComposer,
  openLoaded,
  otherResume,
  readsNow,
  savedLine,
  savingLine,
  sentOperations,
  shownText,
  title,
} from "./composer-test-page";

const loadingLine = page.getByText("Loading this resume…", { exact: true });

const heldChanges = {
  showResumeItems: "loading",
  orderResumeItems: "loading",
  orderResumeSections: "loading",
} as const;

const shows = (text: string) => (): boolean => shownText().includes(text);

/**
 * Tells whether the content has one text and another one after it.
 */
const inOrder = (first: string, second: string) => (): boolean => {
  const [left, right] = [shownText().indexOf(first), shownText().indexOf(second)];
  return left >= 0 && left < right;
};

const not = (isSo: () => boolean) => (): boolean => !isSo();

const berthPlan = "Moved the berth plan to a new service.";

/**
 * Each way to change a resume: what is pressed, and what the content says after it and not before it.
 */
const presses: readonly (readonly [what: string, press: () => Promise<void>, isDone: () => boolean])[] = [
  ["a tick", () => box("Fortran").click(), shows("Fortran")],
  ["a tick that is taken away", () => box("PostgreSQL").click(), not(shows("PostgreSQL"))],
  ["a move of an item", () => pressByKey(button("Move down Dutch")), inOrder("English", "Dutch")],
  ["a move of a section", () => pressByKey(button("Move down Work experience")), inOrder("Summaries", "Lead engineer")],
  ["a tick of a new item", () => box(berthPlan).click(), shows(berthPlan)],
];

test.for(presses)("%s is in the content before its answer, after it, and after a reload", async ([, press, isDone]) => {
  const { screen, queue } = await openLoaded({ calls: heldChanges });
  expect(isDone()).toBe(false);

  await press();

  await expect.poll(isDone).toBe(true);
  await expect.element(savingLine).toBeVisible();
  expect(queue.stateOf(fullResume.id).waiting).toHaveLength(1);
  const shown = shownText();
  await expect.poll(sentOperations).toHaveLength(1);
  releaseHeldResumeRequests();
  await expect.element(savedLine).toBeVisible();
  expect(shownText()).toBe(shown);

  await screen.unmount();
  await openComposer();
  await expect.element(content).toBeVisible();
  expect(shownText()).toBe(shown);
});

test.for([
  ["Leave out", () => button(`Leave out ${berthPlan}`).click()],
  ["Leave out all new items", () => button("Leave out all new items").click()],
] as const)("%s takes the mark away for good and leaves the content", async ([, press]) => {
  const { screen, queue } = await openLoaded();
  const shown = shownText();
  await expect.element(box(berthPlan)).toHaveAccessibleDescription("New");

  await press();

  await expect.element(box(berthPlan)).not.toHaveAccessibleDescription("New");
  await expect.poll(queue.hasUnsaved).toBe(false);
  await screen.unmount();
  await openComposer();
  await expect.element(box(berthPlan)).toBeInTheDocument();
  await expect.element(box(berthPlan)).not.toHaveAccessibleDescription("New");
  await expect.element(box(berthPlan)).not.toBeChecked();
  expect(shownText()).toBe(shown);
});

/**
 * Reads every choice of the page in its order, and whether it is ticked.
 */
const choiceTexts = (): readonly string[] =>
  [...document.querySelectorAll<HTMLInputElement>("#choices input")].map(
    ({ id, checked }) => `${id} ${String(checked)}`,
  );

test("another resume of the same library stays as it was", async () => {
  const first = await openLoaded({}, { resumeId: otherResume.id });
  const shown = choiceTexts();
  await first.screen.unmount();
  const second = await openComposer();
  await expect.element(content).toBeVisible();

  await box("Fortran").click();
  await pressByKey(button("Move down Work experience"));
  await expect.poll(second.queue.hasUnsaved).toBe(false);

  await second.screen.unmount();
  await openComposer({ resumeId: otherResume.id });
  await expect.element(title).toHaveTextContent(otherResume.name);
  await expect.element(choices).toBeVisible();
  expect(choiceTexts()).toEqual(shown);
  expect(shownText()).toContain("Nothing is shown yet.");
});

test("an item made after the resume is marked, and it is in the content only when it is ticked", async () => {
  await openLoaded();
  await expect.element(page.getByText(/^1 item is new since this resume was made\./u)).toBeVisible();
  await expect.element(box(berthPlan)).toHaveAccessibleDescription("New");
  expect(shownText()).not.toContain(berthPlan);

  await box(berthPlan).click();

  await expect.poll(shownText).toContain(berthPlan);
  await expect.element(box(berthPlan)).not.toHaveAccessibleDescription("New");
  await expect.element(savedLine).toBeVisible();
});

test("an item that was changed in the library has its new words when the page opens again", async () => {
  const { screen } = await openLoaded();
  expect(shownText()).toContain("Dutch");
  await screen.unmount();
  const [dutch, ...languages] = resumeLibrary.spokenLanguages;
  await applyLibraryMock({
    library: { ...resumeLibrary, spokenLanguages: dutch ? [{ ...dutch, name: "Flemish" }, ...languages] : [] },
  });

  await openComposer();

  await expect.element(box("Flemish Native")).toBeChecked();
  expect(shownText()).toContain("Flemish");
  expect(shownText()).not.toContain("Dutch");
});

test("opened by its address the page has its own title first, and opened from the list the name", async () => {
  await fillServer({ calls: { getResume: "loading" } });
  const { queryClient, router } = await openComposer();
  await expect.element(title).toHaveTextContent("Resume");
  await expect.poll(readsNow).toEqual({ library: 1, resume: 1 });
  releaseHeldResumeRequests();
  await expect.element(title).toHaveTextContent(fullResume.name);
  await router.navigate({ to: "/resumes" });
  await applyResumesMock({ resumes: [{ ...fullResume, name: "Harbour master" }] });
  await queryClient.query(resumesQueryOptions());

  await router.navigate({ to: "/resumes/$resumeId", params: { resumeId: fullResume.id } });

  await expect.element(title).toHaveTextContent("Harbour master");
  await expect.element(loadingLine).toBeVisible();
  await expect.poll(readsNow).toEqual({ library: 2, resume: 2 });
  releaseHeldResumeRequests();
  await expect.element(content).toBeVisible();
});

/**
 * Expects what stands over the body in every state of the page.
 */
const expectFrame = async (): Promise<void> => {
  await expect
    .element(page.getByText("Tick what this resume shows. Each tick and each move is saved at once."))
    .toBeVisible();
  await expect.element(page.getByRole("link", { name: "Back to your resumes", exact: true })).toBeVisible();
  await expect.element(page.getByRole("link", { name: "Edit your library", exact: true }).first()).toBeVisible();
};

test.for([
  {
    part: "session",
    breakPart: () => applyAccountMock({ session: "failed" }),
    mendPart: () => applyAccountMock({ session: "signed-in" }),
    asks: { library: 1, resume: 1 },
  },
  {
    part: "library",
    breakPart: () => applyLibraryMock({ library: "failed" }),
    mendPart: () => applyLibraryMock({ library: resumeLibrary }),
    asks: { library: 1, resume: 0 },
  },
  {
    part: "resume",
    breakPart: () => applyResumesMock({ calls: { getResume: "failed" } }),
    mendPart: () => applyResumesMock({ calls: { getResume: "ok" } }),
    asks: { library: 0, resume: 1 },
  },
])("when the $part cannot be read, Try again asks only what failed", async ({ breakPart, mendPart, asks }) => {
  await fillServer();
  await breakPart();
  await openComposer();
  await expect.element(alert).toBeVisible();
  await expectFrame();
  expect([choices, content, savedLine].map((part) => part.elements().length)).toEqual([0, 0, 0]);
  const before = readsNow();
  await mendPart();

  await pressByKey(button("Try again"));

  await expect.element(content).toBeVisible();
  await expect.element(title).toHaveFocus();
  expect(readsNow()).toEqual({
    library: before.library + asks.library,
    resume: before.resume + asks.resume,
  });
});

test.for(["library", "resume"] as const)("while the %s is late nothing of the other one is shown", async (late) => {
  await fillServer(late === "library" ? { library: { late: resumeLibrary } } : { calls: { getResume: "loading" } });
  await openComposer();
  await expect.poll(readsNow).toEqual({ library: 1, resume: 1 });

  await waitForArrival();

  await expect.element(loadingLine).toBeVisible();
  await expectFrame();
  expect([choices, content, savedLine, alert].map((part) => part.elements().length)).toEqual([0, 0, 0, 0]);
  releaseHeldResumeRequests();
  releaseHeldLibraryRequests();
  await expect.element(content).toBeVisible();
});

test("the title keeps its element and its focus while the page loads", async () => {
  await fillServer({ calls: { getResume: "loading" } });
  await openComposer();
  await expect.element(title).toHaveTextContent("Resume");
  const element = title.element();
  focusPageTitle();
  await expect.poll(() => readsNow().resume).toBe(1);

  releaseHeldResumeRequests();

  await expect.element(content).toBeVisible();
  await expect.element(title).toHaveTextContent(fullResume.name);
  expect(title.element()).toBe(element);
  await expect.element(title).toHaveFocus();
});

test("a library without an item shows its hint with the way to it", async () => {
  await openLoaded({ library: mockEmptyLibrary });

  await expect.element(choices.getByText(/^Your library has nothing to tick yet\./u)).toBeVisible();
  await expect.element(choices.getByRole("link", { name: "Edit your library", exact: true })).toBeVisible();
  await expect.element(savedLine).toBeVisible();
});

test("a new resume says under the head that it shows nothing yet", async () => {
  await openLoaded({}, { resumeId: otherResume.id });

  await expect.element(content.getByText("Ines Halloran", { exact: true })).toBeVisible();
  await expect.element(content.getByText(/^Nothing is shown yet\./u)).toBeVisible();
});

const volunteering = `section-${resumeLibrary.customSections[0]?.id ?? ""}`;

const topOfSection = (id: string): number =>
  Math.round(document.getElementById(id)?.getBoundingClientRect().top ?? Number.NaN);

const isAtSection = (id: string) => (): boolean => topOfSection(id) >= 0 && topOfSection(id) < 200;

/**
 * Tells whether the title is in the window. WebKit brings what gets focus there only after the call.
 */
const isTitleInSight = (): boolean => {
  const { top, bottom } = title.element().getBoundingClientRect();
  return top >= 0 && bottom <= window.innerHeight;
};

test.for(["skills", volunteering])("an address with #%s opens the page at that section, once", async (id) => {
  const { queryClient } = await openLoaded({}, { hash: `#${id}`, size: [1000, 400] });

  await expect.poll(isAtSection(id)).toBe(true);
  expect(document.getElementById(id)?.contains(document.activeElement)).toBe(true);
  focusPageTitle();
  await expect.poll(isTitleInSight).toBe(true);
  const scrolled = window.scrollY;
  await queryClient.refetchQueries();
  await waitForArrival();

  await expect.element(title).toHaveFocus();
  expect(window.scrollY).toBe(scrolled);
});

test("Back goes from one section to the one before, and focus stays", async () => {
  const { router } = await openLoaded({}, { size: [1000, 400] });
  const sections = page.getByRole("navigation", { name: "Sections of this resume", exact: true });
  await sections.getByRole("link", { name: "Skills", exact: true }).click();
  await expect.poll(isAtSection("skills")).toBe(true);
  await sections.getByRole("link", { name: "Volunteering", exact: true }).click();
  await expect.poll(isAtSection(volunteering)).toBe(true);
  const focused = document.activeElement;

  router.history.back();

  await expect.poll(isAtSection("skills")).toBe(true);
  expect(router.state.location.hash).toBe("skills");
  expect(document.activeElement).toBe(focused);
});

test("an address with an own section that is gone opens the page without a section", async () => {
  await openLoaded({}, { hash: "#section-01990000-0000-7000-8000-0000000000c9" });

  await waitForArrival();
  expect(window.scrollY).toBe(0);
  expect(document.activeElement).toBe(document.body);
});

test.for([
  ["an unknown id", "01990000-0000-7000-8000-0000000000ff", 1],
  ["an id that is no id", "my-resume", 0],
  ["a path to somewhere else", "..%2Faccount", 0],
] as const)("%s shows the page of a resume that is not there", async ([, resumeId, reads]) => {
  await fillServer();

  await openComposer({ resumeId, size: [320, 600] });

  await expect.element(title).toHaveTextContent("Resume not found");
  await expect.element(title).toHaveFocus();
  await expect
    .element(page.getByText("This resume no longer exists, or the address is wrong. Your library is as it was."))
    .toBeVisible();
  await waitForArrival();
  expect(
    page
      .getByRole("link")
      .elements()
      .map(({ textContent }) => textContent),
  ).toEqual(["Back to your resumes"]);
  expect([savedLine, choices, content, alert].map((part) => part.elements().length)).toEqual([0, 0, 0, 0]);
  expect(readsNow().resume).toBe(reads);
  expect(document.documentElement.scrollWidth).toBe(document.documentElement.clientWidth);
});
