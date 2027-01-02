import { QueryClient } from "@tanstack/react-query";
import { expect, onTestFinished, test, vi } from "vitest";
import { page } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  applyResumesMock,
  dropUserData,
  mockFilledLibrary,
  mockResumes,
  releaseHeldResumeRequests,
  resumeChangesOf,
  sentResumeRequests,
} from "@/api";
import type { ResumeCallAnswer } from "@/api";
import { openAppAt } from "./app-harness";
import { queryClient } from "./query-client";
import { router } from "./router";
import { unsavedChanges } from "./unsaved-changes";

const [, { id: resumeId }] = mockResumes;

const queue = resumeChangesOf(queryClient);

const tick = { kind: "shown", isShown: true, itemIds: [mockFilledLibrary.contacts[0]?.id ?? ""] } as const;

const phase = () => queue.stateOf(resumeId).phase;

/**
 * Acts as a browser whose tab is about to close.
 *
 * @returns Whether the browser would ask the user first.
 */
const asksBeforeUnload = (): boolean => !window.dispatchEvent(new Event("beforeunload", { cancelable: true }));

/**
 * Counts the listeners of `beforeunload` that came since this call and did not go. A listener that stays there at rest
 * would keep the page out of the store of pages that "Back" shows at once.
 *
 * @returns A function that gives the count.
 */
const countListeners = (): (() => number) => {
  const added = vi.spyOn(window, "addEventListener");
  const removed = vi.spyOn(window, "removeEventListener");
  onTestFinished(() => {
    added.mockRestore();
    removed.mockRestore();
  });
  const listenersOf = (calls: readonly (readonly unknown[])[]) =>
    calls.filter(([type]) => type === "beforeunload").length;
  return () => listenersOf(added.mock.calls) - listenersOf(removed.mock.calls);
};

/**
 * Opens the start page as a signed-in user with two resumes, whose ticks get one answer, and presses three times.
 *
 * @param answer - The answer.
 * @returns The count of the listeners, and whether the browser asked before the press.
 */
const pressOnStartPage = async (answer: ResumeCallAnswer) => {
  onTestFinished(queue.dropAll);
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary });
  await applyResumesMock({ resumes: mockResumes, calls: { showResumeItems: answer } });
  await openAppAt("/");
  await expect.element(page.getByRole("button", { name: "Sign out", exact: true })).toBeVisible();
  const listeners = countListeners();
  const asked = asksBeforeUnload();
  queue.press(resumeId, [tick, tick, tick]);
  return { listeners, asked };
};

test("the browser asks while changes are sent and wait, on a page without a resume too", async () => {
  const { listeners, asked } = await pressOnStartPage("loading");
  await expect.poll(sentResumeRequests).toHaveLength(1);
  const whileSent = [asksBeforeUnload(), listeners()];

  await applyResumesMock({ calls: { showResumeItems: "ok" } });
  releaseHeldResumeRequests();
  await expect.poll(phase).toBe("rest");

  expect(asked).toBe(false);
  expect(whileSent).toEqual([true, 1]);
  expect([asksBeforeUnload(), listeners()]).toEqual([false, 0]);
});

test("the browser asks after a failure until the changes are stored", async () => {
  const { listeners } = await pressOnStartPage("failed");
  await expect.poll(phase).toBe("failed");
  const afterFailure = [asksBeforeUnload(), listeners()];

  await applyResumesMock({ calls: { showResumeItems: "ok" } });
  queue.tryAgain(resumeId);
  await expect.poll(phase).toBe("rest");

  expect(afterFailure).toEqual([true, 1]);
  expect([asksBeforeUnload(), listeners()]).toEqual([false, 0]);
});

test.for([
  { when: "a refusal", end: releaseHeldResumeRequests, last: "refused" },
  {
    when: "the data of the user is dropped",
    end: () => {
      dropUserData(queryClient);
    },
    last: "rest",
  },
])("the browser does not ask after $when, because nothing can be stored any more", async ({ end, last }) => {
  const { listeners } = await pressOnStartPage({ late: "NotFound" });
  await expect.poll(sentResumeRequests).toHaveLength(1);
  const whileSent = asksBeforeUnload();

  end();
  await expect.poll(phase).toBe(last);

  expect(whileSent).toBe(true);
  expect([asksBeforeUnload(), listeners()]).toEqual([false, 0]);
});

test("a link and 'Back' pass while a change is unsaved", async () => {
  await pressOnStartPage("failed");
  await expect.poll(phase).toBe("failed");
  const terms = page.getByRole("heading", { level: 1, name: "Terms of Service", exact: true });

  await page.getByRole("contentinfo").getByRole("link").first().click();
  await expect.element(terms).toBeVisible();
  const askedThere = asksBeforeUnload();
  router.history.back();
  await expect.element(terms).not.toBeInTheDocument();

  expect(router.state.location.pathname).toBe("/");
  expect([askedThere, asksBeforeUnload()]).toEqual([true, true]);
});

test("the rule starts with no listener, and its end takes the listener away", async () => {
  await applyAccountMock({ session: "signed-in" });
  await applyResumesMock({ resumes: mockResumes, calls: { showResumeItems: "loading" } });
  const client = new QueryClient();
  const changes = resumeChangesOf(client);
  onTestFinished(changes.dropAll);
  const listeners = countListeners();

  const end = unsavedChanges(client);
  const atRest = listeners();
  changes.press(resumeId, [tick]);
  const whileSent = listeners();
  end();

  expect([atRest, whileSent, listeners()]).toEqual([0, 1, 0]);
  expect(asksBeforeUnload()).toBe(false);
});
