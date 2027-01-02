import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import {
  applyAccountMock,
  applyResumesMock,
  mockResumes,
  releaseHeldResumeRequests,
  resumeChangesOf,
  resumeReads,
  sentLibraryRequests,
  sentResumeRequests,
} from "@/api";
import type { ResumeResponseDto, ResumesMock } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { pressByKey, waitForArrival } from "@/shared/testing";
import { button, expectNames, nameField, newResume, pageTitle, renderResumes, testResume } from "./resumes-test-page";

const save = button("Save");

const cancel = button("Cancel");

const form = page.getByRole("form", { name: "Rename resume", exact: true });

const savedNow = form.getByRole("group", { name: "Saved now", exact: true });

const renameLead = button("Rename Lead engineer");

const [lead, architect] = mockResumes;

const names = [lead.name, architect.name];

const changedText =
  "This was changed in another tab or on another device after you opened it. Your text is not saved yet. " +
  "Choose which one to keep.";

const goneText = "This resume no longer exists, so its new name cannot be saved. Press Cancel.";

const failedText = "The server failed to answer. Try again.";

const changedSince = "What you wrote first is saved. What you changed after that is not saved yet.";

/**
 * Opens the form for the first of two resumes with the keyboard and types a name.
 *
 * @param typed - What the field holds then.
 * @param calls - What the routes answer after the form was opened.
 * @returns What the page was drawn with.
 */
const typeName = async (typed: string, calls: ResumesMock["calls"] = {}) => {
  const rendered = await renderResumes({ resumes: mockResumes });
  await expectNames(names);
  await pressByKey(renameLead);
  await expect.element(nameField).toHaveFocus();
  await nameField.fill(typed);
  await applyResumesMock({ calls });
  return rendered;
};

const announced = (text: string) => page.getByRole("status").filter({ hasText: text });

const sentBodies = () => sentResumeRequests().map(({ body }) => body);

/**
 * Renames the first resume while a mock of another tab is in place, and expects the form with its text and no "Save".
 *
 * @param text - What the form says.
 * @param mock - What the other tab left behind.
 */
const expectBlocked = async (text: string, mock: ResumesMock): Promise<void> => {
  await applyResumesMock(mock);
  await pressByKey(save);

  await expect.element(form.getByRole("alert")).toHaveTextContent(text);
  await expect.element(nameField).toHaveValue("Head of engineering");
  await expect.element(save).toHaveAttribute("aria-disabled", "true");
};

/**
 * What the server holds after another tab stored another name for the first resume.
 *
 * @param name - The name.
 * @param version - Its version.
 * @returns The mock.
 */
const renamedTo = (name: string, version: number): ResumesMock => ({
  resumes: [{ ...lead, name, version }, architect],
});

const goneMock: ResumesMock = { resumes: [architect] };

test("the buttons of a resume have its name, and the line with its moment tells two of one name apart", async () => {
  const resumes: readonly ResumeResponseDto[] = [
    testResume(2, { name: "Architect" }),
    testResume(1, { name: "Architect" }),
  ];

  await renderResumes({ resumes });

  await expectNames(["Architect", "Architect"]);
  const buttons = button("Rename Architect");
  expect(buttons.elements()).toHaveLength(2);
  await expect.element(buttons.nth(0)).toHaveAccessibleDescription("Made on January 2, 2027, 09:05");
  await expect.element(buttons.nth(1)).toHaveAccessibleDescription("Made on January 1, 2027, 09:05");
});

test("a new name is saved with the seen version, and focus goes back to its button", async () => {
  await typeName("  Head   of engineering ");
  expect(renameLead.elements()).toHaveLength(0);
  expect(page.getByRole("listitem").nth(0).getByRole("link").elements()).toHaveLength(0);
  await expect.element(page.getByRole("listitem").nth(0).getByRole("form")).toBeVisible();

  await pressByKey(save);

  await expect.element(button("Rename Head of engineering")).toHaveFocus();
  await expectNames(["Head of engineering", architect.name]);
  await expect.element(announced("Saved.")).toBeInTheDocument();
  expect(sentResumeRequests()).toEqual([
    { operation: "renameResume", id: lead.id, body: { version: 1, name: "Head of engineering" } },
  ]);
  expect(resumeReads().list).toBe(2);
  expect(sentLibraryRequests()).toEqual([]);
});

test("Cancel and an unchanged name close the form and send nothing", async () => {
  await typeName("Head of engineering");

  await pressByKey(cancel);

  await expect.element(renameLead).toHaveFocus();
  await pressByKey(renameLead);
  await expect.element(nameField).toHaveValue(lead.name);
  await pressByKey(save);

  await expect.element(renameLead).toHaveFocus();
  await waitForArrival();
  expect(sentResumeRequests()).toEqual([]);
});

test("a changed name holds the press of another button, and an unchanged one gives way", async () => {
  await typeName("Head of engineering");

  await button("Rename Architect, harbour").click();

  await expect
    .element(form.getByRole("alert"))
    .toHaveTextContent("This text is not saved yet. Save it or press Cancel first.");
  await expect.element(save).toHaveFocus();
  await expect.element(nameField).toHaveValue("Head of engineering");

  await nameField.fill(lead.name);
  await button("Rename Architect, harbour").click();

  await expect.element(nameField).toHaveValue(architect.name);
  expect(form.elements()).toHaveLength(1);
});

test("a user who went to another button while the name was saved stays there", async () => {
  await typeName("Head of engineering", { renameResume: "loading" });
  await pressByKey(save);
  await expect.element(form).toHaveAttribute("aria-busy", "true");
  await expect.poll(() => sentResumeRequests().length).toBe(1);
  newResume.element().focus();
  await expect.element(newResume).toHaveAttribute("aria-disabled", "true");

  releaseHeldResumeRequests();

  await expectNames(["Head of engineering", architect.name]);
  await expect.element(newResume).toHaveFocus();
});

test("what is typed while the name is saved stays, and the next save sends the version after it", async () => {
  await typeName("Head of engineering", { renameResume: "loading" });
  await pressByKey(save);
  await expect.poll(() => sentResumeRequests().length).toBe(1);
  await nameField.fill("Head of engineering, Lisbon");

  await applyResumesMock({ calls: { renameResume: "ok" } });
  releaseHeldResumeRequests();

  await expect.element(form.getByRole("status")).toHaveTextContent(changedSince);
  await expect.element(nameField).toHaveValue("Head of engineering, Lisbon");
  await pressByKey(save);

  await expectNames(["Head of engineering, Lisbon", architect.name]);
  expect(sentBodies()).toEqual([
    { version: 1, name: "Head of engineering" },
    { version: 2, name: "Head of engineering, Lisbon" },
  ]);
});

test("what is typed while a resume is made stays in the form of the new resume", async () => {
  const { router } = await renderResumes({ resumes: mockResumes, calls: { createResume: "loading" } });
  await expectNames(names);
  await pressByKey(newResume);
  await nameField.fill("Backend roles");
  await pressByKey(button("Create the resume"));
  await expect.poll(() => sentResumeRequests().length).toBe(1);
  await nameField.fill("Backend roles, Lisbon");

  releaseHeldResumeRequests();

  await expect.element(form.getByRole("status")).toHaveTextContent(changedSince);
  await expect.element(nameField).toHaveValue("Backend roles, Lisbon");
  await expect.element(nameField).toHaveFocus();
  expect(router.state.location.pathname).toBe("/resumes");
  await pressByKey(save);

  await expectNames(["Backend roles, Lisbon", ...names]);
  expect(sentBodies()[1]).toEqual({ version: 1, name: "Backend roles, Lisbon" });
});

test("a name changed elsewhere is shown, and the saved text can be kept", async () => {
  await typeName("Head of engineering");

  await expectBlocked(changedText, renamedTo("Principal engineer", 2));
  await expect.element(savedNow.getByText("Principal engineer", { exact: true })).toBeVisible();

  await pressByKey(savedNow.getByRole("button", { name: "Use the saved text", exact: true }));

  await expect.element(button("Rename Principal engineer")).toHaveFocus();
  await expectNames(["Principal engineer", architect.name]);
  await expect.element(announced("The saved text is kept.")).toBeInTheDocument();
  expect(sentResumeRequests()).toHaveLength(1);
});

test("the typed name can be saved over the one of another tab, with the version that was shown", async () => {
  await typeName("Head of engineering");
  await expectBlocked(changedText, renamedTo("Principal engineer", 2));
  const mine = savedNow.getByRole("button", { name: "Save mine over it", exact: true });
  await expect.element(mine).toBeVisible();
  await applyResumesMock(renamedTo("Staff engineer", 3));

  await pressByKey(mine);

  await expect.element(savedNow.getByText("Staff engineer", { exact: true })).toBeVisible();
  await pressByKey(mine);

  await expect.element(button("Rename Head of engineering")).toHaveFocus();
  await expectNames(["Head of engineering", architect.name]);
  expect(sentBodies()).toEqual([1, 2, 3].map((version) => ({ version, name: "Head of engineering" })));
});

test("the same name saved by another tab is no conflict", async () => {
  await typeName("Head of engineering");
  await applyResumesMock(renamedTo("Head of engineering", 2));

  await pressByKey(save);

  await expect.element(button("Rename Head of engineering")).toHaveFocus();
  await expect.element(announced("Saved.")).toBeInTheDocument();
  expect(savedNow.elements()).toHaveLength(0);
});

test("when the list cannot be read after a conflict the typed name stays with the failure", async () => {
  await typeName("Head of engineering", { listResumes: "failed" });
  await applyResumesMock(renamedTo("Principal engineer", 2));

  await pressByKey(save);

  await expect.element(form.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(nameField).toHaveValue("Head of engineering");
  await expect.element(save).toHaveAttribute("aria-disabled", "false");
});

test.for([
  { name: "is not found", calls: {} },
  { name: "was changed and then deleted", calls: { renameResume: "ItemChanged" } },
] as const)("a resume that $name leaves only Cancel, which reads the list", async ({ calls }) => {
  await typeName("Head of engineering", calls);

  await expectBlocked(goneText, goneMock);
  await pressByKey(save);
  const reads = resumeReads().list;

  await pressByKey(cancel);

  await expectNames([architect.name]);
  await expect.element(pageTitle).toHaveFocus();
  expect(resumeReads().list).toBe(reads + 1);
  expect(sentResumeRequests()).toHaveLength(1);
});

test("a list that cannot be read after Cancel is a failure of the page", async () => {
  await typeName("Head of engineering");
  await expectBlocked(goneText, goneMock);
  await applyResumesMock({ calls: { listResumes: "failed" } });

  await pressByKey(cancel);

  await expect.element(button("Try again")).toBeVisible();
  expect(form.elements()).toHaveLength(0);
});

test("a resume that is not found because another account signed in says nothing", async () => {
  await typeName("Head of engineering", { renameResume: "NotFound" });
  await applyAccountMock({ session: "signed-in-as-another" });
  await applyResumesMock({ resumes: [testResume(1, { name: "Of the second account" })] });

  await pressByKey(save);

  await expectNames(["Of the second account"]);
  expect(page.getByText(goneText).elements()).toHaveLength(0);
  expect(form.elements()).toHaveLength(0);
});

test("a saved name whose list cannot be read says so, and is not sent again", async () => {
  await typeName("Head of engineering", { listResumes: "failed" });

  await pressByKey(save);

  await expect
    .element(page.getByRole("alert"))
    .toHaveTextContent("Your change is saved, but your resumes could not be loaded again. Try again.");
  expect(form.elements()).toHaveLength(0);
  await applyResumesMock({ calls: { listResumes: "ok" } });
  await pressByKey(button("Try again"));

  await expectNames(["Head of engineering", architect.name]);
  await expect.element(pageTitle).toHaveFocus();
  expect(sentResumeRequests()).toHaveLength(1);
});

test("after a failure the first name is not taken for saved", async () => {
  await typeName("Head of engineering", { renameResume: "failed" });
  await pressByKey(save);
  await expect.element(form.getByRole("alert")).toHaveTextContent(failedText);
  await applyResumesMock({ calls: { renameResume: "ok" } });
  await nameField.fill(lead.name);

  await pressByKey(save);

  await expect.element(renameLead).toHaveFocus();
  expect(sentBodies()).toEqual([
    { version: 1, name: "Head of engineering" },
    { version: 1, name: lead.name },
  ]);
});

test("a blank name is refused at the field", async () => {
  await typeName("   ");

  await pressByKey(save);

  await expect.element(form.getByText("Enter a name for the resume.", { exact: true })).toBeVisible();
  await expect.element(nameField).toHaveFocus();
  expect(sentResumeRequests()).toEqual([]);
});

const unsavedText = "The last changes to this resume may not be saved. Open it and press “Try again”.";

const droppedText =
  "Some of your last changes to this resume were not saved, because it or your library was changed in another tab " +
  "or on another device. Open it to see what is saved.";

test.for([
  { name: "may not be saved", answer: "failed", text: unsavedText },
  { name: "were refused", answer: "NotFound", text: droppedText },
] as const)("changes of a resume that $name are said at it, as an alert when they come", async ({ answer, text }) => {
  const { router, queryClient } = await renderResumes({
    resumes: mockResumes,
    calls: { showResumeItems: answer },
  });
  await expectNames(names);
  const row = page.getByRole("listitem").nth(0);

  resumeChangesOf(queryClient).press(lead.id, [
    { kind: "shown", isShown: false, itemIds: ["01980000-0000-7000-8000-000000000011"] },
  ]);

  await expect.element(row.getByRole("alert")).toHaveTextContent(text);
  expect(page.getByRole("alert").elements()).toHaveLength(1);

  await router.navigate({ to: "/account" });
  await router.navigate({ to: "/resumes" });
  await expectNames(names);

  await expect.element(row.getByText(text, { exact: true })).toBeVisible();
  expect(page.getByRole("alert").elements()).toHaveLength(0);
});

test.for(["en", "es"] as const)("a name of 200 characters fits a phone of 320 pixels in %s", async (language) => {
  await setLanguage(language);
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(320 - 2 * 24, 800);
  const isWithin = () => document.documentElement.scrollWidth <= document.documentElement.clientWidth;
  await renderResumes({ resumes: [testResume(1, { name: "W".repeat(200) })] });
  const buttons = page.getByRole("listitem").getByRole("button");
  await expect.element(buttons.nth(1)).toBeVisible();
  expect(isWithin()).toBe(true);

  await buttons.nth(1).click();

  await expect.element(page.getByRole("group")).toBeVisible();
  expect(isWithin()).toBe(true);

  await buttons.nth(0).click();

  await expect.element(page.getByRole("form")).toBeVisible();
  expect(isWithin()).toBe(true);
});
