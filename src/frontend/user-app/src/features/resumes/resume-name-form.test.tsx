import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import {
  applyAccountMock,
  applyResumesMock,
  markSessionStale,
  mockResumes,
  releaseHeldResumeRequests,
  resumesQueryOptions,
  sentResumeRequests,
} from "@/api";
import type { ResumeCallAnswer } from "@/api";
import {
  expectRequestProblem,
  expectRunningRequest,
  mockedRequestKindCases,
  pressByKey,
  waitForArrival,
} from "@/shared/testing";
import { button, expectNames, nameField, newResume, renderResumes, testResume } from "./resumes-test-page";

const create = button("Create the resume");

const cancel = button("Cancel");

const form = page.getByRole("form", { name: "New resume", exact: true });

const hint = "Only for you, to tell your resumes apart. No resume prints it.";

const finishFirst = "This text is not saved yet. Save it or press Cancel first.";

const failedText = "The server failed to answer. Try again.";

const names = mockResumes.map(({ name }) => name);

/**
 * Opens the form for a new resume with the keyboard, on a page with two resumes.
 *
 * @param answer - What the creation answers; the one of the server when absent.
 * @returns What the page was drawn with.
 */
const openForm = async (answer: ResumeCallAnswer = "ok") => {
  const rendered = await renderResumes({ resumes: mockResumes, calls: { createResume: answer } });
  await expectNames(names);
  await pressByKey(newResume);
  await expect.element(nameField).toHaveFocus();
  return { ...rendered, pathNow: () => rendered.router.state.location.pathname };
};

const sentNames = () => sentResumeRequests().map(({ operation, body }) => [operation, body]);

test("the form takes the place of its button, and Cancel gives the button focus again", async () => {
  await openForm();

  await expect.element(form).toBeVisible();
  expect(newResume.elements()).toHaveLength(0);
  await expect.element(nameField).toHaveAccessibleDescription(hint);
  await expect.element(nameField).toHaveValue("");

  await pressByKey(cancel);

  await expect.element(newResume).toHaveFocus();
  expect(form.elements()).toHaveLength(0);
  expect(sentResumeRequests()).toEqual([]);
});

test("Enter makes the resume, and the app moves to its page with its name in the cached list", async () => {
  const { queryClient, pathNow } = await openForm();

  await nameField.fill("  Lead \u00a0 architect ");
  await userEvent.keyboard("{Enter}");

  await expect.poll(pathNow).toMatch(/^\/resumes\/.+/u);
  const list = queryClient.getQueryData(resumesQueryOptions().queryKey);
  expect(list?.resumes.map(({ name }) => name)).toEqual(["Lead architect", ...names]);
  expect(pathNow()).toBe(`/resumes/${String(list?.resumes[0]?.id)}`);
  expect(sentNames()).toEqual([["createResume", { libraryId: list?.libraryId, name: "Lead architect" }]]);
});

test("while the resume is made the form is busy, keeps the name and sends it once", async () => {
  const { pathNow } = await openForm("loading");
  await nameField.fill("Lead architect");

  await pressByKey(create);
  await expectRunningRequest({ block: form, button: create, text: "Saving…" });
  await pressByKey(create);
  await pressByKey(cancel);
  await waitForArrival();

  expect(sentResumeRequests()).toHaveLength(1);
  await expect.element(nameField).toHaveValue("Lead architect");
  await expect.element(nameField).not.toHaveAttribute("readonly");

  releaseHeldResumeRequests();
  await expect.poll(pathNow).toMatch(/^\/resumes\/.+/u);
});

test.for([
  { name: "a blank name", typed: " \u00a0 ", text: "Enter a name for the resume." },
  { name: "201 characters", typed: "a".repeat(201), text: "This can have 200 characters at most." },
  {
    name: "a control character",
    typed: "Lead\u0007",
    text: "This text holds a character that cannot be saved. Delete the text and type it again.",
  },
])("$name is refused at the field and sends nothing", async ({ typed, text }) => {
  await openForm();
  await nameField.fill(typed);

  await pressByKey(create);

  await expect.element(nameField).toHaveAccessibleDescription(`${text} ${hint}`);
  await expect.element(nameField).toHaveFocus();
  await expect.element(nameField).toHaveValue(typed);
  await waitForArrival();
  expect(sentResumeRequests()).toEqual([]);

  await nameField.fill("a".repeat(200));
  await expect.element(nameField).not.toHaveAttribute("aria-invalid", "true");
});

test("an error of the server stands at the field", async () => {
  await openForm([{ field: "name", code: "TooLong", limit: 1200 }]);
  await nameField.fill("Lead architect");

  await pressByKey(create);

  await expect.element(nameField).toHaveAccessibleDescription(`This can have 1,200 characters at most. ${hint}`);
  await expect.element(nameField).toHaveValue("Lead architect");
});

test.for([
  {
    answer: "ListFull",
    text: "There is no room for another resume. An account can hold 200. Delete one you no longer need first.",
  },
  { answer: "RateLimited", text: "Too many attempts. Wait a few minutes and try again." },
] as const)("a creation the server refuses with $answer says so and keeps the name", async ({ answer, text }) => {
  const { pathNow } = await openForm(answer);
  await nameField.fill("Lead architect");

  await pressByKey(create);

  await expect.element(form.getByRole("alert")).toHaveTextContent(text);
  await expect.element(nameField).toHaveValue("Lead architect");
  expect(pathNow()).toBe("/resumes");
});

test.for(mockedRequestKindCases)("a creation that fails keeps the name: $kind", async (row) => {
  await openForm(row.answer);
  await nameField.fill("Lead architect");

  await pressByKey(create);

  await expectRequestProblem(form, row);
  await expect.element(nameField).toHaveValue("Lead architect");
  await expect.element(create).toHaveAttribute("aria-disabled", "false");
});

test("a typed name holds the move to another page, and an unchanged form does not", async () => {
  const { router, pathNow } = await openForm();
  await nameField.fill("Lead architect");

  void router.navigate({ to: "/account" });

  await expect.element(form.getByRole("alert")).toHaveTextContent(finishFirst);
  await expect.element(create).toHaveFocus();
  expect(pathNow()).toBe("/resumes");

  await nameField.fill("");
  await router.navigate({ to: "/account" });

  expect(pathNow()).toBe("/account");
});

test("a library that is not found in the same account is a failure, and the name stays", async () => {
  const { pathNow } = await openForm("NotFound");
  await nameField.fill("Lead architect");

  await pressByKey(create);

  await expect.element(form.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(nameField).toHaveValue("Lead architect");
  expect(page.getByText(/no longer exists/u).elements()).toHaveLength(0);
  expect(pathNow()).toBe("/resumes");
});

test("a library that is not found because another account signed in takes the page of the first one away", async () => {
  const { pathNow } = await openForm("NotFound");
  await nameField.fill("Lead architect");
  await applyAccountMock({ session: "signed-in-as-another" });
  await applyResumesMock({
    resumes: [testResume(1, { name: "Of the second account" })],
    calls: { listResumes: "loading" },
  });

  await pressByKey(create);

  await expect.element(page.getByRole("status").filter({ hasText: "Loading your resumes…" })).toBeVisible();
  expect(form.elements()).toHaveLength(0);
  expect(page.getByRole("listitem").elements()).toHaveLength(0);
  expect(page.getByRole("alert").elements()).toHaveLength(0);

  releaseHeldResumeRequests();
  await expectNames(["Of the second account"]);
  expect(pathNow()).toBe("/resumes");
});

test("an answer after a sign-out moves nothing and says nothing", async () => {
  const { queryClient, pathNow } = await openForm("loading");
  await nameField.fill("Lead architect");
  await pressByKey(create);
  await expect.poll(() => sentResumeRequests().length).toBe(1);
  await applyAccountMock({ session: "signed-out" });
  await markSessionStale(queryClient);
  await expect.poll(pathNow).toBe("/sign-in");

  releaseHeldResumeRequests();
  await waitForArrival();

  expect(pathNow()).toBe("/sign-in");
  expect(document.body.textContent).not.toContain("Lead architect");
  expect(page.getByRole("alert").elements()).toHaveLength(0);
});
