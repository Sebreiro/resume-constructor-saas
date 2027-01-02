import type { QueryClient } from "@tanstack/react-query";
import { expect, test } from "vitest";
import {
  applyAccountMock,
  applyLibraryMock,
  applyResumesMock,
  dropUserData,
  markSessionStale,
  mockEmptyLibrary,
  releaseHeldLibraryRequests,
  releaseHeldResumeRequests,
  sentResumeRequests,
  sessionQueryOptions,
} from "@/api";
import type { LibraryResponseDto, ResumeResponseDto } from "@/api";
import { fullResume, resumeLibrary, waitForArrival } from "@/shared/testing";
import {
  alert,
  box,
  button,
  choices,
  content,
  openLoaded,
  otherResume,
  readsNow,
  saidText,
  savedLine,
  savingLine,
  shownText,
  title,
} from "./composer-test-page";

/**
 * Plays the moment in which the browser shows the tab again.
 */
const showTabAgain = () => document.dispatchEvent(new Event("visibilitychange", { bubbles: true }));

const sessionState = (queryClient: QueryClient) => queryClient.getQueryState(sessionQueryOptions().queryKey);

const [fortranId, skillId] = ["01990000-0000-7000-8000-000000000082", "01990000-0000-7000-8000-000000000f01"];

/**
 * The resume after another tab ticked Fortran.
 */
const tickedElsewhere: ResumeResponseDto = {
  ...fullResume,
  revision: 30,
  items: [...fullResume.items, { itemId: fortranId, isShown: true }],
};

/**
 * The library after another tab added skills to its first group, before the ones that are there.
 */
const withNewSkills = (library: LibraryResponseDto, count: number): LibraryResponseDto => ({
  ...library,
  skillGroups: library.skillGroups.map((group, at) =>
    at > 0
      ? group
      : {
          ...group,
          skills: [
            ...Array.from({ length: count }, (_skill, number) => ({
              id: `${skillId.slice(0, -2)}${String(number + 10)}`,
              version: 1,
              createdAt: "2027-01-02T09:00:00+00:00",
              name: `Added skill ${String(number + 1)}`,
            })),
            ...group.skills,
          ],
        },
  ),
});

const elsewhereText = "The page now shows newer saved changes.";

test("at a return to the tab the session is asked first, and nothing else before its answer", async () => {
  const { queryClient } = await openLoaded();
  await applyAccountMock({ session: "loading" });
  showTabAgain();
  await expect.poll(() => sessionState(queryClient)?.fetchStatus).toBe("fetching");

  await waitForArrival();

  expect(readsNow()).toEqual({ library: 1, resume: 1 });
  await queryClient.cancelQueries();
  await applyAccountMock({ session: "signed-in" });
  showTabAgain();
  await expect.poll(readsNow).toEqual({ library: 2, resume: 2 });
});

test("a session that cannot be read at a return to the tab changes nothing and reads nothing", async () => {
  const { queryClient } = await openLoaded();
  await applyAccountMock({ session: "failed" });
  showTabAgain();
  await expect.poll(() => sessionState(queryClient)?.status).toBe("error");

  await waitForArrival();

  expect(readsNow()).toEqual({ library: 1, resume: 1 });
  expect(alert.elements()).toHaveLength(0);
  await expect.element(content).toBeVisible();
});

test.for(["library", "resume"] as const)(
  "while the %s is held at a return to the tab nothing of the other one is shown, and both come in one step",
  async (held) => {
    await openLoaded();
    const added = withNewSkills(resumeLibrary, 1);
    const addedId = added.skillGroups[0]?.skills[0]?.id ?? "";
    await applyLibraryMock({ library: held === "library" ? { late: added } : added });
    await applyResumesMock({
      resumes: [{ ...tickedElsewhere, items: [...tickedElsewhere.items, { itemId: addedId, isShown: true }] }],
      calls: held === "resume" ? { getResume: "loading" } : {},
    });
    const steps = new Set<string>();
    const watcher = new MutationObserver(() => {
      const [fortran, one] = [fortranId, addedId].map((id) =>
        document.querySelector<HTMLInputElement>(`#choice-${id}`),
      );
      steps.add(`Fortran ${String(fortran?.checked)}, the new one ${String(one?.checked)}`);
    });
    watcher.observe(document.body, { subtree: true, childList: true, attributes: true });
    showTabAgain();
    await expect.poll(readsNow).toEqual({ library: 2, resume: 2 });

    await waitForArrival();

    await expect.element(box("Fortran")).not.toBeChecked();
    expect(box("Added skill 1").elements()).toHaveLength(0);

    releaseHeldLibraryRequests();
    releaseHeldResumeRequests();

    await expect.element(box("Added skill 1")).toBeChecked();
    await expect.element(box("Fortran")).toBeChecked();
    watcher.disconnect();
    expect([...steps].toSorted().filter((step) => !step.includes("undefined"))).toEqual([
      "Fortran true, the new one true",
    ]);
    await expect.poll(saidText).toBe(elsewhereText);
  },
);

test("a press that is on its way stays on top of what another tab stored", async () => {
  await openLoaded({ calls: { showResumeItems: { late: "failed" } } });
  await box("PostgreSQL").click();
  await expect.poll(sentResumeRequests).toHaveLength(1);
  await applyResumesMock({ resumes: [tickedElsewhere] });

  showTabAgain();

  await expect.element(box("Fortran")).toBeChecked();
  await expect.element(box("PostgreSQL")).not.toBeChecked();
  expect(shownText()).not.toContain("PostgreSQL");
  await expect.element(savingLine).toBeVisible();

  releaseHeldResumeRequests();

  await expect.element(alert).toBeVisible();
  await expect.element(box("PostgreSQL")).toBeChecked();
});

test.for(["library", "resume"] as const)("a failed read of the %s at a return to the tab is silent", async (failed) => {
  const { queryClient } = await openLoaded();
  const shown = shownText();
  await applyLibraryMock({ library: failed === "library" ? "failed" : withNewSkills(resumeLibrary, 1) });
  await applyResumesMock({
    resumes: [tickedElsewhere],
    calls: failed === "resume" ? { getResume: "failed" } : {},
  });
  showTabAgain();
  await expect.poll(readsNow).toEqual(failed === "library" ? { library: 4, resume: 2 } : { library: 2, resume: 4 });

  await expect.poll(() => queryClient.isFetching()).toBe(0);
  await waitForArrival();

  expect(shownText()).toBe(shown);
  expect([alert.elements().length, saidText()]).toEqual([0, ""]);
  await expect.element(box("Fortran")).not.toBeChecked();
  await expect.element(savedLine).toBeVisible();
});

test("a resume that another tab deleted shows the page of one that is not there", async () => {
  const { queue } = await openLoaded({ calls: { showResumeItems: { late: "failed" } } });
  await box("Fortran").click();
  await applyResumesMock({ resumes: [] });

  showTabAgain();

  await expect.element(title).toHaveTextContent("Resume not found");
  await expect.element(title).toHaveFocus();
  expect(queue.hasUnsaved()).toBe(false);
  expect(alert.elements()).toHaveLength(0);
});

test.for([
  { what: "had no such line", resume: otherResume, before: 0, after: /^2 items are new/u },
  { what: "had one", resume: fullResume, before: 1, after: /^3 items are new/u },
])("items that another tab added are marked on a page that $what", async ({ resume, before, after }) => {
  await openLoaded({}, { resumeId: resume.id });
  const line = choices.getByText(/new since this resume was made\./u);
  expect(line.elements()).toHaveLength(before);
  await applyLibraryMock({ library: withNewSkills(resumeLibrary, 2) });

  showTabAgain();

  await expect.element(choices.getByText(after)).toBeVisible();
  await expect.element(box("Added skill 2")).toHaveAccessibleDescription("New");
  await expect.element(box("Added skill 2")).not.toBeChecked();
  expect(shownText()).not.toContain("Added skill");
  await expect.element(button("Go to the first new item")).toBeVisible();
  await expect.element(button("Leave out all new items")).toBeVisible();
});

test("the choice at the top of the window stays there when twenty rows come above it", async () => {
  await openLoaded({}, { size: [414, 600] });
  const topNow = () => box("PostgreSQL").element().getBoundingClientRect().top;
  window.scrollBy(0, topNow() - 200);
  const top = topNow();
  const page20 = document.documentElement.scrollHeight;
  await applyLibraryMock({ library: withNewSkills(resumeLibrary, 20) });

  showTabAgain();

  await expect.element(box("Added skill 20")).toBeInTheDocument();
  expect(document.documentElement.scrollHeight).toBeGreaterThan(page20 + 500);
  expect(Math.abs(topNow() - top)).toBeLessThanOrEqual(1);
});

/**
 * What the second user has: a library with one contact and a resume with another name.
 */
const librarySecond: LibraryResponseDto = {
  ...mockEmptyLibrary,
  libraryId: "01990000-0000-7000-8000-0000000000aa",
  profile: { version: 1, fullName: "Wim Oda" },
};

/**
 * Ends the session of the first user as the app does it: the next answer drops what is stored for him.
 */
const endSession = async (queryClient: QueryClient, next: "signed-out" | "signed-in-as-another"): Promise<void> => {
  await applyAccountMock({ session: next });
  dropUserData(queryClient);
  await markSessionStale(queryClient);
};

/**
 * Lists the texts of the first user that the cache still holds.
 */
const storedWords = (queryClient: QueryClient): readonly string[] => {
  const stored = JSON.stringify(
    queryClient
      .getQueryCache()
      .getAll()
      .map(({ state }) => state.data ?? null),
  );
  return ["Dutch", "Ines Halloran", fullResume.name].filter((word) => stored.includes(word));
};

test("when the account changes while a press is held, nothing of the first user is drawn or sent", async () => {
  const { queryClient, queue } = await openLoaded({ calls: { showResumeItems: "loading" } });
  await box("Fortran").click();
  await box("PostgreSQL").click();
  await expect.poll(sentResumeRequests).toHaveLength(1);
  await applyLibraryMock({ library: librarySecond });
  await applyResumesMock({ resumes: [] });

  await endSession(queryClient, "signed-in-as-another");
  releaseHeldResumeRequests();

  await expect.element(title).toHaveTextContent("Resume not found");
  await waitForArrival();
  expect(sentResumeRequests()).toHaveLength(1);
  expect(queue.hasUnsaved()).toBe(false);
  expect(storedWords(queryClient)).toEqual([]);
  expect(document.body.textContent).not.toContain("Ines Halloran");
});

test.for([
  { next: "signed-out", order: ["library", "resume"] },
  { next: "signed-out", order: ["resume", "library"] },
  { next: "signed-in-as-another", order: ["library", "resume"] },
  { next: "signed-in-as-another", order: ["resume", "library"] },
] as const)(
  "two held answers store nothing after the session is $next, in the order $order",
  async ({ next, order }) => {
    const { queryClient } = await openLoaded();
    await applyLibraryMock({ library: { late: resumeLibrary } });
    await applyResumesMock({ resumes: [tickedElsewhere], calls: { getResume: "loading" } });
    showTabAgain();
    await expect.poll(readsNow).toEqual({ library: 2, resume: 2 });
    expect(storedWords(queryClient)).toHaveLength(3);
    await applyLibraryMock({ library: librarySecond });
    await applyResumesMock({ resumes: [], calls: { getResume: "ok" } });

    await endSession(queryClient, next);
    if (next === "signed-in-as-another") {
      await expect.element(title).toHaveTextContent("Resume not found");
    }
    const reads = readsNow();
    for (const part of order) {
      (part === "library" ? releaseHeldLibraryRequests : releaseHeldResumeRequests)();
      await waitForArrival();
    }

    expect(storedWords(queryClient)).toEqual([]);
    expect(readsNow()).toEqual(reads);
    expect(document.body.textContent).not.toContain(fullResume.name);
  },
);
