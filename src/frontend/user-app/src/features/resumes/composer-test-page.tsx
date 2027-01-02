import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { expect, onTestFinished } from "vitest";
import { page } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  applyResumesMock,
  libraryReads,
  releaseHeldResumeRequests,
  resumeChangesOf,
  resumeReads,
  sentResumeRequests,
  sessionQueryOptions,
} from "@/api";
import type { LibraryMockAnswer, ResumeResponseDto, ResumesMock } from "@/api";
import { fullResume, renderScreen, resumeLibrary } from "@/shared/testing";
import { ComposerScreen } from "./composer-screen";

/**
 * For component tests only. A second resume over the library of {@link fullResume}, made later than every item of it,
 * in which nothing was ticked yet.
 */
export const otherResume: ResumeResponseDto = {
  id: "01990000-0000-7000-8000-0000000000e2",
  name: "Harbour pilot",
  version: 1,
  createdAt: "2027-01-02T08:00:00+00:00",
  revision: 1,
  items: [],
  sections: [],
};

/**
 * The composer as the app has it behind its guard: another account gets a page of its own, and a visitor sees none.
 */
const PageOfAccount = ({ resumeId }: { readonly resumeId: string }) => {
  const { data: session } = useQuery(sessionQueryOptions());
  const [owner, setOwner] = useState<{ readonly email?: string; readonly page: number }>({ page: 0 });

  if (typeof session?.email === "string" && session.email !== owner.email) {
    setOwner({ email: session.email, page: owner.email === undefined ? owner.page : owner.page + 1 });
  }

  return session?.state === "SignedOut" ? null : (
    <main style={{ maxWidth: 1120, margin: "0 auto", padding: "16px 24px 48px" }}>
      <ComposerScreen key={owner.page} resumeId={resumeId} />
    </main>
  );
};

/**
 * For component tests only. What {@link openComposer} opens. What is left out is as in the app on a usual day.
 */
export interface OpenComposerOptions {
  /** What the address holds as the id of the resume; {@link fullResume} when absent. */
  readonly resumeId?: string;

  /** The fragment of the address, with its sign. */
  readonly hash?: string;

  /** The size of the window in pixels; 1000 by 800 when absent. */
  readonly size?: readonly [width: number, height: number];
}

/**
 * For component tests only. Opens the page of a resume in a window, with what the mock server holds at this moment.
 * The cache of it is empty, as after a reload. When the test ends, no change waits any more.
 *
 * @param options - The id, the fragment and the size.
 * @returns The render result, the router, the query client and the queue of its changes.
 */
export const openComposer = async ({ resumeId = fullResume.id, hash = "", size }: OpenComposerOptions = {}) => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(...(size ?? [1000, 800]));
  const rendered = await renderScreen(<PageOfAccount resumeId={resumeId} />, { path: `/resumes/${resumeId}${hash}` });
  const queue = resumeChangesOf(rendered.queryClient);
  onTestFinished(() => {
    queue.dropAll();
  });
  return { ...rendered, queue };
};

/**
 * For component tests only. What the mock server holds and answers; the full library with its resume and
 * {@link otherResume} when nothing is said.
 */
export interface ComposerServer extends ResumesMock {
  /** What the route of the library answers. */
  readonly library?: LibraryMockAnswer;
}

/**
 * For component tests only. Signs a user in and fills the mock server.
 *
 * @param server - What the server holds and answers.
 */
export const fillServer = async ({
  library = resumeLibrary,
  resumes = [fullResume, otherResume],
  calls = {},
}: ComposerServer = {}): Promise<void> => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library });
  await applyResumesMock({ resumes, calls });
};

/**
 * For component tests only. Fills the mock server, opens the page of a resume and waits until it is there.
 *
 * @param server - What the server holds and answers.
 * @param options - Which resume, and in what window.
 * @returns What {@link openComposer} returns.
 */
export const openLoaded = async (server: ComposerServer = {}, options: OpenComposerOptions = {}) => {
  await fillServer(server);
  const opened = await openComposer(options);
  await expect.element(content).toBeVisible();
  return opened;
};

const exactly = (name: string) => ({ name, exact: true });

/** For component tests only. The title of the page. */
export const title = page.getByRole("heading", { level: 1 });

/** For component tests only. The region with the choices. */
export const choices = page.getByRole("region", exactly("Choose items"));

/** For component tests only. The region with what the resume shows. */
export const content = page.getByRole("region", exactly("Content"));

/** For component tests only. The word that nothing waits. */
export const savedLine = page.getByText("All changes are saved.", { exact: true });

/** For component tests only. The word that a change is on its way. */
export const savingLine = page.getByText("Saving…", { exact: true });

/** For component tests only. The word of a change that failed, and of a read that failed. */
export const alert = page.getByRole("alert");

/**
 * For component tests only. Finds a button of the page.
 *
 * @param name - Its whole name.
 * @returns The button.
 */
export const button = (name: string) => page.getByRole("button", exactly(name));

/**
 * For component tests only. Finds the checkbox of an item.
 *
 * @param name - Its whole name.
 * @returns The checkbox.
 */
export const box = (name: string) => choices.getByRole("checkbox", exactly(name));

/**
 * For component tests only. Reads what the resume shows now, as one text.
 *
 * @returns The text of the content.
 */
export const shownText = (): string => content.element().textContent;

/**
 * For component tests only. Reads what the announcement region says, without the signs around the names.
 *
 * @returns The text, empty when it says nothing.
 */
export const saidText = (): string =>
  page
    .getByRole("status")
    .first()
    .element()
    .textContent.replaceAll(/[\u2068\u2069]/gu, "");

/**
 * For component tests only. Lets the held answers to the changes go, one after the other, until none waits.
 *
 * @param queue - The queue of the page.
 */
export const answerAll = async (queue: ReturnType<typeof resumeChangesOf>): Promise<void> => {
  await expect
    .poll(() => {
      releaseHeldResumeRequests();
      return queue.hasUnsaved();
    })
    .toBe(false);
};

/**
 * For component tests only. Counts the reads that the mock server took since the test began.
 *
 * @returns How often the library was asked, and how often a resume.
 */
export const readsNow = () => ({ library: libraryReads(), resume: resumeReads().resume });

/**
 * For component tests only. Lists the changes that the mock server took since the test began.
 *
 * @returns The names of the operations, in the order in which they came.
 */
export const sentOperations = (): readonly string[] => sentResumeRequests().map(({ operation }) => operation);
