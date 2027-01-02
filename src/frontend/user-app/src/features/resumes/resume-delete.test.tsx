import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import {
  button,
  expectNames,
  nameField,
  namesNow,
  newResume,
  pageTitle,
  renderResumes,
  testResume,
} from "./resumes-test-page";
import {
  expectRequestProblem,
  expectRunningRequest,
  mockedRequestKindCases,
  pressByKey,
  waitForArrival,
} from "@/shared/testing";
import {
  applyAccountMock,
  applyLibraryMock,
  applyResumesMock,
  markSessionStale,
  mockFilledLibrary,
  mockResumes,
  releaseHeldLibraryRequests,
  releaseHeldResumeRequests,
  resumeChangesOf,
  resumeReads,
  sentLibraryRequests,
  sentResumeRequests,
} from "@/api";
import type { ResumesMock } from "@/api";

const [lead, architect] = mockResumes;

const deleteLead = button("Delete Lead engineer");

const confirm = button("Delete the resume");

const keep = button("Keep it");

const names = [lead.name, architect.name];

const question = page.getByRole("group", { name: /^Delete “/u });

const deleted = page.getByRole("status").filter({ hasText: "Deleted." });

const changedText = "This was changed in another tab or on another device. Read it again above before you delete it.";

/**
 * Opens the question for the first resume with the keyboard.
 *
 * @param calls - What the routes answer after the question was opened.
 * @param resumes - The resumes of the server; two when absent.
 * @returns What the page was drawn with.
 */
const openQuestion = async (calls: ResumesMock["calls"] = {}, resumes: ResumesMock["resumes"] = mockResumes) => {
  const rendered = await renderResumes({ resumes });
  await expectNames(resumes.map(({ name }) => name));
  await pressByKey(deleteLead);
  await expect.element(question).toHaveFocus();
  await applyResumesMock({ calls });
  return rendered;
};

/**
 * Expects the page after the first of two resumes was deleted: the other one is left, and the page says it.
 */
const expectDeleted = async (): Promise<void> => {
  await expectNames([architect.name]);
  await expect.element(deleted).toBeInTheDocument();
  await expect.element(pageTitle).toHaveFocus();
};

const sentVersions = () => sentResumeRequests().map(({ operation, id, version }) => ({ operation, id, version }));

test("the question names the resume and its moment, and Keep it gives the button focus again", async () => {
  await renderResumes({ resumes: [testResume(2, { name: "Lead engineer" })] });
  await expectNames(["Lead engineer"]);
  await expect.element(deleteLead).toHaveAccessibleDescription("Made on January 2, 2027, 09:05");

  await pressByKey(deleteLead);

  await expect.element(question).toHaveFocus();
  await expect
    .element(question)
    .toHaveAccessibleName(
      "Delete “\u2068Lead engineer\u2069”, made on January 2, 2027, 09:05? Your library stays as it is. " +
        "You cannot undo this.",
    );
  await userEvent.keyboard("{Enter}");
  await userEvent.tab();
  await expect.element(confirm).toHaveFocus();

  await pressByKey(keep);

  await expect.element(deleteLead).toHaveFocus();
  expect(question.elements()).toHaveLength(0);
  await waitForArrival();
  expect(sentResumeRequests()).toEqual([]);
});

test("a deleted resume leaves the list, the page says so, and the title has focus", async () => {
  await openQuestion({ deleteResume: "loading" });

  await pressByKey(confirm);
  await expectRunningRequest({ block: question, button: confirm, text: "Deleting…" });
  await pressByKey(confirm);
  await pressByKey(keep);
  await expect.element(newResume).toHaveAttribute("aria-disabled", "true");
  releaseHeldResumeRequests();

  await expectDeleted();
  await expect.element(newResume).toHaveAttribute("aria-disabled", "false");
  expect(question.elements()).toHaveLength(0);
  expect(sentVersions()).toEqual([{ operation: "deleteResume", id: lead.id, version: 1 }]);
  expect(resumeReads().list).toBe(2);
  expect(sentLibraryRequests()).toEqual([]);
});

test("a user who went to another button while the resume was deleted stays there", async () => {
  await openQuestion({ deleteResume: "loading" });
  await pressByKey(confirm);
  await expect.poll(() => sentResumeRequests().length).toBe(1);
  newResume.element().focus();

  releaseHeldResumeRequests();

  await expectNames([architect.name]);
  await expect.element(deleted).toBeInTheDocument();
  await expect.element(newResume).toHaveFocus();
});

test("after the last resume the page says what comes first, and its words and the focus stay", async () => {
  await openQuestion({}, [lead]);
  await applyLibraryMock({ library: { late: mockFilledLibrary } });

  await pressByKey(confirm);
  await expect.element(page.getByRole("status").filter({ hasText: "Loading your resumes…" })).toBeVisible();
  await expect.element(pageTitle).toHaveFocus();
  await expect.element(deleted).toBeInTheDocument();
  releaseHeldLibraryRequests();

  await expect.element(page.getByText(/^No resumes yet\./u)).toBeVisible();
  await expect.element(pageTitle).toHaveFocus();
  await expect.element(deleted).toBeInTheDocument();
});

test.for([
  { name: "is not there any more", calls: {} },
  { name: "was changed and then deleted", calls: { deleteResume: "ItemChanged" } },
  { name: "was deleted by a request without an answer", calls: { deleteResume: "offline" } },
] as const)("a resume that $name counts as deleted", async ({ calls }) => {
  await openQuestion(calls);
  await applyResumesMock({ resumes: [architect] });

  await pressByKey(confirm);

  await expectDeleted();
  await expect.element(newResume).toHaveAttribute("aria-disabled", "false");
});

test("a deletion that turns out to be done later takes no open form away", async () => {
  await openQuestion({ deleteResume: "offline", listResumes: "loading" });
  await applyResumesMock({ resumes: [architect] });
  await pressByKey(confirm);
  await expect.element(question.getByRole("alert")).toBeVisible();
  await expect.poll(() => resumeReads().list).toBe(2);
  await pressByKey(keep);
  await pressByKey(button("Rename Architect, harbour"));
  await nameField.fill("Architect, Lisbon");

  releaseHeldResumeRequests();

  await expect.element(deleted).toBeInTheDocument();
  await expect.poll(namesNow).toEqual([]);
  await expect.element(nameField).toHaveValue("Architect, Lisbon");
  await expect.element(nameField).toHaveFocus();
});

test("a resume that was changed is shown as it is now and asked about again", async () => {
  await openQuestion();
  await applyResumesMock({ resumes: [{ ...lead, name: "Principal engineer", version: 4 }, architect] });

  await pressByKey(confirm);

  await expect.element(question.getByRole("alert")).toHaveTextContent(changedText);
  await expect.element(question).toHaveAccessibleName(/^Delete “\u2068Principal engineer\u2069”/u);
  expect(namesNow()).toEqual(["Principal engineer", architect.name]);
  await pressByKey(confirm);

  await expectDeleted();
  expect(sentVersions().map(({ version }) => version)).toEqual([1, 4]);
});

test.for(mockedRequestKindCases)("a deletion that fails keeps the question for another try: $kind", async (row) => {
  await openQuestion({ deleteResume: row.answer });

  await pressByKey(confirm);

  await expectRequestProblem(question, row);
  expect(namesNow()).toEqual(names);
  await applyResumesMock({ calls: { deleteResume: "ok" } });
  await pressByKey(confirm);

  await expectDeleted();
});

test("a deletion whose list cannot be read says that it is saved", async () => {
  await openQuestion({ listResumes: "failed" });

  await pressByKey(confirm);

  await expect
    .element(page.getByRole("alert"))
    .toHaveTextContent("Your change is saved, but your resumes could not be loaded again. Try again.");
  expect(namesNow()).toEqual([]);
  await expect.element(pageTitle).toHaveFocus();
});

test("an answer after a sign-out says nothing", async () => {
  const { router, queryClient } = await openQuestion({ deleteResume: "loading" });
  await pressByKey(confirm);
  await expect.poll(() => sentResumeRequests().length).toBe(1);
  await applyAccountMock({ session: "signed-out" });
  await markSessionStale(queryClient);
  await expect.poll(() => router.state.location.pathname).toBe("/sign-in");

  releaseHeldResumeRequests();
  await waitForArrival();

  expect(page.getByText("Deleted.").elements()).toHaveLength(0);
});

test("with the resume the changes leave that the app still held for it", async () => {
  const { queryClient } = await openQuestion({ showResumeItems: "failed" });
  const changes = resumeChangesOf(queryClient);
  changes.press(lead.id, [{ kind: "shown", isShown: false, itemIds: ["01980000-0000-7000-8000-000000000011"] }]);
  await expect.element(page.getByText(/^The last changes to this resume may not be saved/u)).toBeVisible();
  expect(changes.hasUnsaved()).toBe(true);

  await pressByKey(confirm);

  await expectNames([architect.name]);
  expect(changes.hasUnsaved()).toBe(false);
  expect(page.getByText(/may not be saved/u).elements()).toHaveLength(0);
});
