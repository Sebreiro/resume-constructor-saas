import { useQuery } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { Navigate } from "@tanstack/react-router";
import { page } from "vitest/browser";
import { expect, onTestFinished } from "vitest";
import {
  applyAccountMock,
  applyLibraryMock,
  applyResumesMock,
  dropUserData,
  isSessionLostError,
  markSessionStale,
  mockFilledLibrary,
  sessionQueryOptions,
} from "@/api";
import type { LibraryMock, ResumeResponseDto, ResumesMock } from "@/api";
import { renderScreen } from "@/shared/testing";
import { ResumesScreen } from "./resumes-screen";

/**
 * Makes the id of a resume of {@link testResume}.
 *
 * @param number - The number of the resume, from 1 to 999; no two resumes of a test share it.
 * @returns The id.
 */
export const testResumeId = (number: number): string =>
  `01980000-0000-7000-8000-000000a0${String(number).padStart(4, "0")}`;

/**
 * Makes a stored resume that shows nothing yet.
 *
 * @param number - The number of the resume, which makes its id: see {@link testResumeId}.
 * @param values - The name, and what else differs from a resume in its first version.
 * @returns The resume.
 */
export const testResume = (
  number: number,
  values: Partial<ResumeResponseDto> & Pick<ResumeResponseDto, "name">,
): ResumeResponseDto => ({
  id: testResumeId(number),
  version: 1,
  createdAt: new Date(2027, 0, number, 9, 5).toISOString(),
  revision: 1,
  items: [],
  sections: [],
  ...values,
});

/**
 * The page behind a guard as the app has it: a signed-out answer moves to the sign-in page, and each account gets a
 * page of its own.
 */
const GuardedResumes = () => {
  const { data } = useQuery(sessionQueryOptions());

  if (data?.state === "SignedOut") {
    return <Navigate to="/sign-in" replace />;
  }
  return <ResumesScreen key={data?.email} />;
};

/**
 * Does with the session what the query client of the app does: a request that says that the session is gone asks for it
 * again, and every answer with data of a user is dropped as soon as the session answer names another account or none.
 *
 * @param queryClient - The query client of the test.
 * @returns A function that ends it.
 */
const followSession = (queryClient: QueryClient): (() => void) => {
  const accountNow = () => queryClient.getQueryData(sessionQueryOptions().queryKey)?.email;
  let lastAccount = accountNow();

  return queryClient.getQueryCache().subscribe((event) => {
    const account = accountNow();
    const isAnother = lastAccount !== undefined && account !== lastAccount;
    lastAccount = account;
    if (isAnother) {
      dropUserData(queryClient);
    }
    if (event.type === "updated" && event.action.type === "error" && isSessionLostError(event.action.error)) {
      void markSessionStale(queryClient);
    }
  });
};

/**
 * What {@link renderResumes} puts in place before the page is drawn.
 */
export interface ResumesPageMock extends ResumesMock {
  /** What the route of the library answers; a library with items when absent. */
  readonly library?: LibraryMock["library"];
}

/**
 * Draws the page of the resumes for a signed-in user. As in the app, every answer with data of a user is dropped as
 * soon as the session answer names another account or none.
 *
 * @param mock - The resumes of the server, the answers of its routes, and the library.
 * @returns What `renderScreen` returns.
 */
export const renderResumes = async ({ library = mockFilledLibrary, ...mock }: ResumesPageMock = {}) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library });
  await applyResumesMock(mock);
  const rendered = await renderScreen(<GuardedResumes />, { path: "/resumes" });
  onTestFinished(followSession(rendered.queryClient));
  return rendered;
};

/**
 * Finds a button by its whole name.
 *
 * @param name - The name, for a button of a row with the name of its resume.
 * @returns The button.
 */
export const button = (name: string) => page.getByRole("button", { name, exact: true });

/**
 * The title of the page.
 */
export const pageTitle = page.getByRole("heading", { level: 1, name: "Your resumes", exact: true });

/**
 * The field of both forms.
 */
export const nameField = page.getByRole("textbox", { name: "Name of the resume", exact: true });

/**
 * The button that opens the form for a new resume.
 */
export const newResume = button("New resume");

/**
 * Reads the names of the resumes on the page, in their order.
 *
 * @returns The text of each link of the list.
 */
export const namesNow = (): readonly (string | null)[] =>
  page
    .getByRole("listitem")
    .getByRole("link")
    .elements()
    .map(({ textContent }) => textContent);

/**
 * Waits for the list, so the page has asked for everything it needs.
 *
 * @param names - The names of the resumes in their order.
 * @returns A promise that settles when the page shows them.
 */
export const expectNames = async (names: readonly string[]): Promise<void> => {
  await expect.element(newResume).toBeVisible();
  await expect.poll(namesNow).toEqual(names);
};
