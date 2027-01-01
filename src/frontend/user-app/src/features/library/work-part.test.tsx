import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import {
  applyLibraryMock,
  mockEmptyLibrary,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
} from "@/api";
import { waitForArrival } from "@/shared/testing";
import { itemFormCases } from "./item-form-cases";
import { LibraryScreen } from "./library-screen";
import {
  button,
  heading,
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

const field = (label: string) => form.getByLabelText(label, { exact: true });

const [company, title, startYear, endYear] = [
  field("Company"),
  field("Role title"),
  field("Start year"),
  field("End year"),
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
  await field("I work here now").click();
};

itemFormCases({
  name: "an edit of a job",
  page: <LibraryScreen />,
  operation: "editJob",
  library: withJobs(works, labs),
  open: () => button("Edit Example Works").click(),
  field: company,
  typed: "Typed Company",
  changed: {
    library: withJobs({ ...works, version: 6, company: "Other Company" }, labs),
    savedText: "Other Company",
    version: 6,
    edit: page.getByRole("button", { name: /^Edit (?:Other|Typed) Company$/u }),
  },
  gone: { what: "item", library: withJobs(labs), focus: workHeading },
});

itemFormCases({
  name: "a new job",
  page: <LibraryScreen />,
  operation: "addJob",
  library: withJobs(labs),
  open: openNewJob,
  field: company,
  typed: "Typed Company",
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
  await field("One-line description (optional)").fill("A maker of everything");
  await expect.element(form.getByText("First role", { exact: true })).toBeVisible();
  await title.fill("Engineer");
  await field("Location (optional)").fill("Lisbon");
  await field("Start month").selectOptions("March");
  await startYear.fill("2019");
  await field("End month").selectOptions("June");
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
  await field("I work here now").click();
  await endYear.fill("2022");
  await company.fill("Example Works");

  await button("Save").click();

  await expect.element(form.getByText(text)).toBeVisible();
  await expect.element(field(label)).toHaveFocus();
  await expect.element(field(label)).toHaveAttribute("aria-invalid", "true");
  await expect.element(company).toHaveValue("Example Works");
  await field(label).fill(label === "End year" || label === "Start year" ? "2020" : "Porto");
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
  await expect.poll(announced).toBe("Example Works: now 2 of 2.");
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
  const gap = page.getByRole("alert").element().getBoundingClientRect().top;
  expect(Math.round(gap - workHeading.element().getBoundingClientRect().bottom)).toBe(16);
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
  await expect.element(page.getByRole("group", { name: /^Delete “Example Works”/u })).toHaveFocus();
  await applyLibraryMock({ library: withJobs(labs) });

  await queryClient.refetchQueries();

  await expect.element(workHeading).toHaveFocus();
  expect(button("Delete the job").elements()).toEqual([]);
  expect(jobsNow()).toEqual(["Sample Labs"]);
  expect(announced()).toBe("");
});

test("each job is a card of its own, 16 pixels apart, with the add button under the last one", async () => {
  await renderLibraryScreen({ library: { ...mockFilledLibrary, jobs: [works, labs] } });
  const boxOf = (name: string): DOMRect =>
    page.getByRole("group", { name, exact: true }).element().getBoundingClientRect();
  const [first, second] = [boxOf("Example Works"), boxOf("Sample Labs")];

  const gaps = [
    first.top - workHeading.element().getBoundingClientRect().bottom,
    second.top - first.bottom,
    addButton.element().getBoundingClientRect().top - second.bottom,
  ];

  expect(gaps.map(Math.round)).toEqual([16, 16, 16]);
});
