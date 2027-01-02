import { useQuery } from "@tanstack/react-query";
import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { libraryQueryOptions, markSessionStale, sessionQueryOptions } from "@/api";
import {
  applyAccountMock,
  applyLibraryMock,
  libraryReads,
  mockEmptyLibrary,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
} from "@/api";
import type { LibraryMockAnswer } from "@/api";
import { renderScreen, waitForArrival } from "@/shared/testing";
import { isInSight, makeTallPage } from "./item-form-cases";
import { LibraryScreen } from "./library-screen";
import { button, heading } from "./library-test-page";

const title = heading("Your library");

const work = heading("Work experience");

const elsewhere = button("Elsewhere");

const sessionKey = sessionQueryOptions().queryKey;

/**
 * The library page under something that stands for the header. As in the app, another account gets a page of its own.
 */
const PageOfAccount = () => {
  const { data: session } = useQuery(sessionQueryOptions());

  return (
    <>
      <button type="button">Elsewhere</button>
      <LibraryScreen key={session?.email} />
    </>
  );
};

/**
 * Opens an address of the library page for a signed-in user, in a window that is lower than the page.
 *
 * @param path - The address.
 * @param library - What the route of the library answers.
 * @returns The router and the query client, and the function that reads the library again.
 */
const openAt = async (path: string, library: LibraryMockAnswer = mockFilledLibrary) => {
  await makeTallPage(300);
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library });
  const { router, queryClient } = await renderScreen(<PageOfAccount />, { path });

  return {
    router,
    queryClient,
    readAgain: () => queryClient.refetchQueries({ queryKey: libraryQueryOptions().queryKey }),
  };
};

const topOf = (part: typeof work): number => Math.round(part.element().getBoundingClientRect().top);

/**
 * Sees that the page was opened at the work experience: its heading has focus and stands at the top of the window.
 */
const expectAtWork = async (): Promise<void> => {
  await expect.element(work).toHaveFocus();
  await expect.poll(() => topOf(work)).toBe(16);
};

/**
 * Sees that nothing moves focus or the view from where they are, in the time an answer would need.
 *
 * @param step - What must not move them.
 */
const expectNothingMovesDuring = async (step: () => Promise<unknown>): Promise<void> => {
  const placeNow = () => ({ focused: document.activeElement, scrolled: window.scrollY });
  const before = placeNow();

  await step();
  await waitForArrival();

  expect(placeNow()).toEqual(before);
};

/**
 * Gives a button focus and waits until the view is at it: WebKit brings it into the window after the call only.
 *
 * @param place - The button.
 */
const goTo = async (place: typeof elsewhere): Promise<void> => {
  place.element().focus();
  await expect.poll(() => isInSight(place)).toBe(true);
};

test("opens the page at the section of the address, once", async () => {
  const { readAgain } = await openAt("/library#experience");
  await expectAtWork();
  await goTo(elsewhere);

  await expectNothingMovesDuring(readAgain);

  await expect.element(elsewhere).toHaveFocus();
});

test.for(["/library#nothing", "/library#", "/library"])("opens %s without a section", async (path) => {
  await openAt(path);
  await expect.element(work).toBeVisible();

  await waitForArrival();

  expect(page.getByRole("alert").elements()).toEqual([]);
  expect([document.activeElement, window.scrollY]).toEqual([document.body, 0]);
});

test("leaves the user alone who put focus somewhere else while the library was loading", async () => {
  await openAt("/library#experience", { late: mockFilledLibrary });
  await expect.element(page.getByText("Loading your library…", { exact: true })).toBeVisible();
  elsewhere.element().focus();
  await expect.poll(libraryReads).toBe(1);

  await expectNothingMovesDuring(async () => {
    releaseHeldLibraryRequests();
    await expect.element(work).toBeInTheDocument();
  });
});

/**
 * Opens an address whose library cannot be read, and presses "Try again" once it can.
 *
 * @param path - The address.
 * @param meanwhile - What the user does before the library is there.
 */
const tryAgainAt = async (path: string, meanwhile?: () => Promise<void>): Promise<void> => {
  await openAt(path, "failed");
  await expect.element(page.getByRole("alert")).toBeVisible();
  const readsBefore = libraryReads();
  await applyLibraryMock({ library: { late: mockFilledLibrary } });
  await button("Try again").click();
  await expect.poll(() => button("Try again").element().getAttribute("aria-disabled")).toBe("true");
  await expect.poll(libraryReads).toBe(readsBefore + 1);
  await meanwhile?.();
  releaseHeldLibraryRequests();
};

test.for([
  { address: "/library#experience", place: work },
  { address: "/library", place: title },
])("after 'Try again' focus goes to the place of the address: $address", async ({ address, place }) => {
  await tryAgainAt(address);

  await expect.element(work).toBeInTheDocument();
  await expect.element(place).toHaveFocus();
});

test.for(["/library#experience", "/library"])(
  "after 'Try again' on %s the user stays in the header who went there meanwhile",
  async (address) => {
    let scrolled = 0;
    await tryAgainAt(address, async () => {
      await goTo(elsewhere);
      scrolled = window.scrollY;
    });

    await expect.element(work).toBeInTheDocument();
    await waitForArrival();
    await expect.element(elsewhere).toHaveFocus();
    expect(window.scrollY).toBe(scrolled);
  },
);

test("a library that comes back after a failed read does not open the section a second time", async () => {
  const { readAgain } = await openAt("/library#experience");
  await expectAtWork();
  await applyLibraryMock({ library: "failed" });
  await readAgain();
  await expect.element(title).toHaveFocus();
  await applyLibraryMock({ library: mockFilledLibrary });

  await button("Try again").click();

  await expect.element(work).toBeInTheDocument();
  await waitForArrival();
  await expect.element(title).toHaveFocus();
});

test.for([
  { what: "the address the page was opened with", path: "/library#experience" },
  { what: "the address of a link that was pressed", path: "/library" },
])("another account on the page gets the title and not the section: $what", async ({ path }) => {
  const { queryClient, router } = await openAt(path);
  await expect.element(work).toBeInTheDocument();
  await page.getByRole("link", { name: "Work experience", exact: true }).click();
  await expectAtWork();
  expect(router.state.location.hash).toBe("experience");
  const first = title.element();
  await applyAccountMock({ session: "signed-in-as-another" });
  await applyLibraryMock({ library: { ...mockEmptyLibrary, libraryId: "01980000-0000-7000-8000-000000000002" } });

  await markSessionStale(queryClient);
  await queryClient.refetchQueries({ queryKey: libraryQueryOptions().queryKey });

  await expect.element(page.getByText(/^No jobs yet\./u)).toBeInTheDocument();
  await waitForArrival();
  expect(first.isConnected).toBe(false);
  await expect.element(work).not.toHaveFocus();
});

test("another library on the same page gives focus to the title and does not open the section again", async () => {
  const { readAgain } = await openAt("/library#experience");
  await expectAtWork();
  await applyLibraryMock({ library: { ...mockEmptyLibrary, libraryId: "01980000-0000-7000-8000-000000000002" } });

  await readAgain();

  await expect.element(page.getByText(/^No jobs yet\./u)).toBeInTheDocument();
  await waitForArrival();
  await expect.element(title).toHaveFocus();
});

test("the next visit opens the page at the section again", async () => {
  const { router } = await openAt("/library#experience");
  await expectAtWork();
  await router.navigate({ to: "/terms" });
  await expect.element(title).not.toBeInTheDocument();

  await router.navigate({ to: "/library", hash: "experience" });

  await expectAtWork();
});

test("a tab that is shown again asks the session and moves neither focus nor the view", async () => {
  const { queryClient } = await openAt("/library#experience");
  await expectAtWork();
  await goTo(button("Edit Profile"));
  const answersBefore = queryClient.getQueryState(sessionKey)?.dataUpdateCount ?? 0;

  await expectNothingMovesDuring(async () => {
    document.dispatchEvent(new Event("visibilitychange", { bubbles: true }));
    await expect.poll(() => queryClient.getQueryState(sessionKey)?.dataUpdateCount).toBe(answersBefore + 1);
  });

  await expect.element(button("Edit Profile")).toHaveFocus();
});
