import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import {
  applyLibraryMock,
  libraryQueryOptions,
  mockEmptyLibrary,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
} from "@/api";
import { isolatedName } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import { changedSinceText } from "./item-form-cases";
import {
  button,
  gapBetween,
  heading,
  formCases,
  formField,
  listChangedText,
  renderLibraryScreen,
  testJob,
  testRole,
  withJobs,
} from "./library-test-page";

const emptyText = "No jobs yet. Add a job with its first role, and then the bullets that say what you did.";

const work = page.getByRole("region", { name: "Work experience", exact: true });

const workHeading = heading("Work experience");

const addButton = button("Add a job");

const form = page.getByRole("form");

const [company, title, startYear, endYear] = [
  formField("Company"),
  formField("Role title"),
  formField("Start year"),
  formField("End year"),
];

const engineer = testRole(1, "Engineer");

const works = testJob(1, "Example Works", engineer);

const labs = testJob(2, "Sample Labs", testRole(2, "Analyst"), testRole(3, "Lead analyst"));

/**
 * Opens the form of a new job and fills the first role: what a job needs beside its company.
 */
const openNewJob = async (): Promise<void> => {
  await addButton.click();
  await title.fill("Engineer");
  await startYear.fill("2021");
  await formField("I work here now").click();
};

const editTyped = page.getByRole("button", { name: /^Edit Typed Compan/u });

formCases({
  name: "an edit of a job",
  operation: "editJob",
  library: withJobs(works, labs),
  open: () => button("Edit Example Works").click(),
  field: company,
  typed: "Typed Company",
  kept: {
    operation: "editJob",
    version: 2,
    title: "Edit job",
    edit: editTyped,
    gone: { library: withJobs(labs), focus: workHeading },
  },
  changed: {
    library: withJobs({ ...works, version: 6, company: "Other Company" }, labs),
    savedText: "Other Company",
    version: 6,
    edit: page.getByRole("button", { name: /^Edit (?:Other|Typed) Company$/u }),
  },
  gone: { what: "item", library: withJobs(labs), focus: workHeading },
});

formCases({
  name: "a new job",
  operation: "addJob",
  library: withJobs(labs),
  open: openNewJob,
  field: company,
  typed: "Typed Company",
  kept: {
    operation: "editJob",
    version: 1,
    title: "Edit job",
    edit: editTyped,
    gone: { library: withJobs(labs), focus: workHeading },
  },
});

test("shows the empty text and the add button", async () => {
  const { jobsNow } = await renderLibraryScreen({});

  await expect.element(work.getByText(emptyText, { exact: true })).toBeVisible();
  await expect.element(work.getByRole("button", { name: "Add a job", exact: true })).toBeVisible();
  expect(jobsNow()).toEqual([]);
});

test("adds a job with its first role and gives focus to its name", async () => {
  const { jobsNow, rolesNow, announced } = await renderLibraryScreen({ library: withJobs(labs) });

  await addButton.click();
  await expect.element(page.getByRole("form", { name: "New job", exact: true })).toBeVisible();
  await expect.element(company).toHaveFocus();
  await company.fill(" Example   Works ");
  await formField("One-line description (optional)").fill("A maker of everything");
  await expect.element(form.getByText("First role", { exact: true })).toBeVisible();
  await title.fill("Engineer");
  await formField("Location (optional)").fill("Lisbon");
  await formField("Start month").selectOptions("March");
  await startYear.fill("2019");
  await formField("End month").selectOptions("June");
  await endYear.fill("2020");
  await userEvent.keyboard("{Enter}");

  await expect.element(heading("Example Works")).toHaveFocus();
  expect(announced()).toBe("Added.");
  expect(jobsNow()).toEqual(["Sample Labs", "Example Works"]);
  expect(rolesNow()).toEqual(["Analyst", "Lead analyst", "Engineer"]);
  await expect.element(addButton).toBeVisible();
  expect(sentLibraryRequests()).toEqual([
    {
      operation: "addJob",
      body: {
        libraryId: mockEmptyLibrary.libraryId,
        company: "Example Works",
        description: "A maker of everything",
        role: { title: "Engineer", start: "2019-03", end: "2020-06", location: "Lisbon" },
      },
    },
  ]);
});

test("Save on the empty form of a new job says what is missing in both groups and sends nothing", async () => {
  await renderLibraryScreen({});
  await addButton.click();

  await button("Save").click();

  for (const text of [
    "Enter the company.",
    "Enter the title of the role.",
    "Enter the year you started.",
    "Enter the year you finished, or tick “I work here now”.",
  ]) {
    await expect.element(form.getByText(text, { exact: true })).toBeVisible();
  }
  await expect.element(company).toHaveFocus();
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
});

test.for([
  { member: "role.title", code: "Invalid", label: "Role title", text: /^This text holds a character/u },
  { member: "role.location", code: "TooLong", label: "Location (optional)", text: /^This can have 200 characters/u },
  { member: "role.start", code: "Invalid", label: "Start year", text: "Enter a year from 1900 to 2100." },
  { member: "role.end", code: "Invalid", label: "End year", text: "The end is before the start. Check both dates." },
] as const)("puts a server error of the first role on its field: $member", async ({ member, code, label, text }) => {
  await renderLibraryScreen({ calls: { addJob: [{ field: member, code }] } });
  await openNewJob();
  await formField("I work here now").click();
  await endYear.fill("2022");
  await company.fill("Example Works");

  await button("Save").click();

  await expect.element(form.getByText(text)).toBeVisible();
  await expect.element(formField(label)).toHaveFocus();
  await expect.element(formField(label)).toHaveAttribute("aria-invalid", "true");
  await expect.element(company).toHaveValue("Example Works");
  await formField(label).fill(label === "End year" || label === "Start year" ? "2020" : "Porto");
  await expect.element(form.getByText(text)).not.toBeInTheDocument();
});

test("Cancel of a new job drops the text and gives focus back to the add button", async () => {
  await renderLibraryScreen({});
  await addButton.click();
  await company.fill("Example Works");

  await button("Cancel").click();

  await expect.element(addButton).toHaveFocus();
  await addButton.click();
  await expect.element(company).toHaveValue("");
});

test("moves a job with its roles", async () => {
  const { jobsNow, rolesNow, announced } = await renderLibraryScreen({
    library: withJobs(works, labs),
    calls: { orderJobs: "loading" },
  });
  const moveDown = button("Move down Example Works");

  await moveDown.click();

  await expect.poll(jobsNow).toEqual(["Sample Labs", "Example Works"]);
  expect(rolesNow()).toEqual(["Analyst", "Lead analyst", "Engineer"]);
  await expect.element(button("Move up Sample Labs")).toHaveAttribute("aria-disabled", "true");
  await expect.poll(sentLibraryRequests).toHaveLength(1);

  releaseHeldLibraryRequests();
  await expect.poll(announced).toBe(`${isolatedName("Example Works")}: now 2 of 2.`);
  await expect.element(moveDown).toHaveFocus();
  expect(sentLibraryRequests()).toEqual([{ operation: "orderJobs", body: { ids: [labs.id, works.id] } }]);
});

test("the only job has no move buttons, and can be deleted", async () => {
  await renderLibraryScreen({ library: withJobs(works) });

  await expect.element(button("Delete Example Works")).toBeVisible();

  expect(page.getByRole("button", { name: /^Move /u }).elements()).toEqual([]);
});

test("says under the heading that the list changed when the moved job is gone", async () => {
  const { jobsNow } = await renderLibraryScreen({
    library: withJobs(works, labs),
    calls: { orderJobs: { late: "OrderChanged" } },
  });
  await button("Move down Example Works").click();
  await expect.poll(sentLibraryRequests).toHaveLength(1);
  await applyLibraryMock({ library: withJobs(labs) });

  releaseHeldLibraryRequests();

  await expect.element(page.getByRole("alert")).toHaveTextContent(listChangedText);
  expect(gapBetween(workHeading, page.getByRole("alert"))).toBe(16);
  await expect.element(workHeading).toHaveFocus();
  expect(jobsNow()).toEqual(["Sample Labs"]);
});

test("deletes the last job with what it holds, and shows the empty text again", async () => {
  const { jobsNow, announced } = await renderLibraryScreen({ library: withJobs(works) });
  await button("Delete Example Works").click();

  await button("Delete the job").click();

  await expect.element(workHeading).toHaveFocus();
  await expect.poll(announced).toBe("Deleted.");
  await expect.element(work.getByText(emptyText, { exact: true })).toBeVisible();
  expect(jobsNow()).toEqual([]);
  expect(sentLibraryRequests()).toEqual([{ operation: "deleteJob", id: works.id, version: 1 }]);
});

test("closes the question of a job that another read removed, with focus on the heading Work experience", async () => {
  const { queryClient, jobsNow, announced } = await renderLibraryScreen({ library: withJobs(works, labs) });
  await button("Delete Example Works").click();
  await expect
    .element(page.getByRole("group", { name: `Delete “${isolatedName("Example Works")}”`, exact: false }))
    .toHaveFocus();
  await applyLibraryMock({ library: withJobs(labs) });

  await queryClient.refetchQueries();

  await expect.element(workHeading).toHaveFocus();
  expect(button("Delete the job").elements()).toEqual([]);
  expect(jobsNow()).toEqual(["Sample Labs"]);
  expect(announced()).toBe("");
});

test("each job is a card of its own, 16 pixels apart, with the add button under the last one", async () => {
  await renderLibraryScreen({ library: { ...mockFilledLibrary, jobs: [works, labs] } });
  const cardOf = (name: string) => page.getByRole("group", { name, exact: true });
  const column = [workHeading, cardOf("Example Works"), cardOf("Sample Labs"), addButton];

  const gaps = column.slice(1).map((part, index) => gapBetween(column[index] ?? part, part));

  expect(gaps).toEqual([16, 16, 16]);
});

/**
 * Adds a job with the title "Engineer" and changes fields while the add runs.
 *
 * @param changes - The fields that are changed meanwhile, with their new text.
 * @returns The ids the server gave the job and its role, and the reader of the calls that were sent after the add.
 */
const renderKeptJob = async (changes: readonly (readonly [Locator, string])[]) => {
  const { queryClient } = await renderLibraryScreen({ library: withJobs(labs), calls: { addJob: "loading" } });
  await openNewJob();
  await company.fill("Example Works");
  await button("Save").click();
  await expect.poll(sentLibraryRequests).toHaveLength(1);
  for (const [changed, text] of changes) {
    await changed.fill(text);
  }
  releaseHeldLibraryRequests();
  await expect.element(form.getByRole("status")).toHaveTextContent(changedSinceText);
  const jobNow = () => queryClient.getQueryData(libraryQueryOptions().queryKey)?.jobs[1];

  return { jobNow, job: jobNow(), role: jobNow()?.roles[0], sentAfter: () => sentLibraryRequests().slice(1) };
};

const typedRole = { title: "Lead", start: "2021" };

test("a new job whose first role is typed on edits that role, and not the job", async () => {
  const { jobNow, role, sentAfter } = await renderKeptJob([[title, "Lead"]]);

  await button("Save").click();

  await expect.element(button("Edit Example Works")).toHaveFocus();
  expect(sentAfter()).toEqual([{ operation: "editRole", id: role?.id, body: { version: 1, ...typedRole } }]);
  expect(jobNow()).toMatchObject({ company: "Example Works", roles: [{ id: role?.id, title: "Lead" }] });
});

test("a new job that is typed on in both parts edits the job and then its role", async () => {
  const { jobNow, job, role, sentAfter } = await renderKeptJob([
    [title, "Lead"],
    [company, "Typed Company"],
  ]);

  await button("Save").click();

  await expect.element(editTyped).toHaveFocus();
  expect(sentAfter()).toEqual([
    { operation: "editJob", id: job?.id, body: { version: 1, company: "Typed Company" } },
    { operation: "editRole", id: role?.id, body: { version: 1, ...typedRole } },
  ]);
  expect(jobNow()).toMatchObject({ company: "Typed Company", roles: [{ id: role?.id, title: "Lead" }] });
});

test("the next try sends only the role when the job was stored and its role was not", async () => {
  const { sentAfter } = await renderKeptJob([
    [title, "Lead"],
    [company, "Typed Company"],
  ]);
  await applyLibraryMock({ calls: { editRole: "failed" } });
  await button("Save").click();
  await expect.element(form.getByRole("alert")).toHaveTextContent("The server failed to answer. Try again.");
  await applyLibraryMock({ calls: { editRole: "ok" } });

  await button("Save").click();

  await expect.element(editTyped).toHaveFocus();
  expect(sentAfter().map(({ operation }) => operation)).toEqual(["editJob", "editRole", "editRole"]);
});

test("a server error of the role that is edited in the form of its new job stands on its field", async () => {
  await renderKeptJob([[title, "Lead"]]);
  await applyLibraryMock({ calls: { editRole: [{ field: "title", code: "Invalid" }] } });

  await button("Save").click();

  await expect.element(form.getByText(/^This text holds a character/u)).toBeVisible();
  await expect.element(title).toHaveFocus();
  await expect.element(title).toHaveAttribute("aria-invalid", "true");
});

test("a change elsewhere of a new job that is typed on shows both, and can be saved over", async () => {
  const { job, role, sentAfter } = await renderKeptJob([[title, "Lead"]]);
  const changed = { ...testJob(1, "Other Company"), id: job?.id ?? "", version: 4 };
  const roles = [testRole(8, "Another"), { ...testRole(9, "Other title"), id: role?.id ?? "", version: 3 }];
  await applyLibraryMock({
    library: withJobs(labs, { ...changed, roles }),
    calls: { editRole: "ItemChanged" },
  });
  await button("Save").click();
  const saved = form.getByRole("group", { name: "Saved now", exact: true });
  await expect.element(saved.getByText("Other Company", { exact: true })).toBeVisible();
  await expect.element(saved.getByText("Other title", { exact: true })).toBeVisible();
  await applyLibraryMock({ calls: { editRole: "ok" } });

  await button("Save mine over it").click();

  await expect.element(button("Edit Example Works")).toHaveFocus();
  expect(sentAfter().slice(1)).toEqual([
    { operation: "editJob", id: job?.id, body: { version: 4, company: "Example Works" } },
    { operation: "editRole", id: role?.id, body: { version: 3, ...typedRole } },
  ]);
});

test("the form of a new job says that it is gone when its first role was deleted elsewhere", async () => {
  const { job } = await renderKeptJob([[title, "Lead"]]);
  const roles = [testRole(8, "Another")];
  await applyLibraryMock({
    library: withJobs(labs, { ...testJob(1, "Example Works"), id: job?.id ?? "", roles }),
    calls: { editRole: "ItemChanged" },
  });

  await button("Save").click();

  await expect
    .element(form.getByRole("alert"))
    .toHaveTextContent(
      "This is no longer in your library, so your text cannot be saved. Copy what you still need, then press Cancel.",
    );
  await expect.element(title).toHaveValue("Lead");
  await button("Cancel").click();
  await expect.element(workHeading).toHaveFocus();
});
