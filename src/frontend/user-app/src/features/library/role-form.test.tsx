import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { applyLibraryMock, sentLibraryRequests } from "@/api";
import { waitForArrival } from "@/shared/testing";
import {
  button,
  heading,
  juniorRole,
  formCases,
  renderLibraryScreen,
  seniorRole,
  testJob,
  testRole,
  withJobs,
} from "./library-test-page";

const works = testJob(1, "Example Works", seniorRole, juniorRole);

const labs = testJob(2, "Sample Labs", testRole(3, "Analyst"));

const goneText =
  "The job or the role this belongs to is no longer in your library, so your text cannot be saved. " +
  "Copy what you still need, then press Cancel.";

const addButton = button("Add a role Example Works");

const form = page.getByRole("form");

const field = (label: string) => form.getByLabelText(label, { exact: true });

const [title, startMonth, startYear, worksHere, endMonth, endYear] = [
  field("Role title"),
  field("Start month"),
  field("Start year"),
  field("I work here now"),
  field("End month"),
  field("End year"),
];

const openNewRole = async (): Promise<void> => {
  await addButton.click();
  await startYear.fill("2022");
  await worksHere.click();
};

const editTyped = page.getByRole("button", { name: /^Edit Typed titl/u });

formCases({
  name: "an edit of a role",
  operation: "editRole",
  library: withJobs(works),
  open: () => button("Edit Senior engineer").click(),
  field: title,
  typed: "Typed title",
  kept: {
    operation: "editRole",
    version: 2,
    title: "Edit role",
    edit: editTyped,
    gone: { library: withJobs({ ...works, roles: [juniorRole] }), focus: heading("Example Works") },
  },
  changed: {
    library: withJobs({ ...works, roles: [{ ...seniorRole, version: 4, title: "Other title" }, juniorRole] }),
    savedText: "Other title",
    version: 4,
    edit: page.getByRole("button", { name: /^Edit (?:Other|Typed) title$/u }),
  },
  gone: {
    what: "item",
    library: withJobs({ ...works, roles: [juniorRole] }),
    focus: heading("Example Works"),
  },
});

formCases({
  name: "a new role",
  operation: "addRole",
  library: withJobs(works, labs),
  open: openNewRole,
  field: title,
  typed: "Typed title",
  kept: {
    operation: "editRole",
    version: 1,
    title: "Edit role",
    edit: editTyped,
    gone: { library: withJobs(works, labs), focus: heading("Example Works") },
  },
  gone: { what: "parent", library: withJobs(labs), focus: heading("Work experience") },
});

test("adds a role at the end and gives focus to its title", async () => {
  const { rolesNow, announced } = await renderLibraryScreen({ library: withJobs(works, labs) });

  await addButton.click();
  await expect.element(page.getByRole("form", { name: "New role", exact: true })).toBeVisible();
  await expect.element(title).toHaveFocus();
  await title.fill("Team  lead ");
  await startMonth.selectOptions("May");
  await startYear.fill("2022");
  await worksHere.click();
  await button("Save").click();

  await expect.element(heading("Team lead")).toHaveFocus();
  expect(announced()).toBe("Added.");
  expect(rolesNow()).toEqual(["Senior engineer", "Engineer", "Team lead", "Analyst"]);
  await expect.element(addButton).toBeVisible();
  expect(sentLibraryRequests()).toEqual([
    { operation: "addRole", id: works.id, body: { title: "Team lead", start: "2022-05" } },
  ]);
});

test("ends a job and makes it current again, and sends no end then", async () => {
  await renderLibraryScreen({ library: withJobs(works) });
  const role = page.getByRole("group", { name: "Senior engineer", exact: true });
  await button("Edit Senior engineer").click();
  await expect.element(title).toHaveFocus();
  await expect.element(worksHere).toBeChecked();

  await worksHere.click();
  await endMonth.selectOptions("June");
  await endYear.fill("2023");
  await button("Save").click();
  await expect.element(role.getByText("March 2021 – June 2023", { exact: true })).toBeVisible();
  await expect.element(button("Edit Senior engineer")).toHaveFocus();
  await button("Edit Senior engineer").click();
  await worksHere.click();
  await button("Save").click();

  await expect.element(role.getByText("March 2021 – present", { exact: true })).toBeVisible();
  const values = { title: "Senior engineer", start: "2021-03", location: "Lisbon" };
  expect(sentLibraryRequests()).toEqual([
    { operation: "editRole", id: seniorRole.id, body: { version: 1, ...values, end: "2023-06" } },
    { operation: "editRole", id: seniorRole.id, body: { version: 2, ...values } },
  ]);
});

test("keeps what was typed in the end fields while the box is ticked", async () => {
  await renderLibraryScreen({ library: withJobs(works) });
  await addButton.click();
  await endMonth.selectOptions("June");
  await endYear.fill("2023");

  await worksHere.click();
  await expect.element(endYear).not.toBeInTheDocument();
  await worksHere.click();

  await expect.element(endYear).toHaveValue("2023");
  await expect.element(endMonth).toHaveValue("06");
});

test.for([
  {
    fault: "an end before the start",
    typed: { start: "2020", end: "2019" },
    at: "End year",
    text: "The end is before the start. Check both dates.",
  },
  {
    fault: "a year that is none",
    typed: { start: "20x0", end: "2021" },
    at: "Start year",
    text: "Enter a year from 1900 to 2100.",
  },
  {
    fault: "a month without a year",
    typed: { start: "", end: "2021" },
    at: "Start year",
    text: "Enter the year you started.",
  },
] as const)(
  "refuses an end before the start, a year that is none and a month without a year: $fault",
  async ({ typed, at, text }) => {
    await renderLibraryScreen({ library: withJobs(works) });
    await addButton.click();
    await title.fill("Team lead");
    await startMonth.selectOptions("May");
    await startYear.fill(typed.start);
    await endYear.fill(typed.end);

    await button("Save").click();

    await expect.element(form.getByText(text, { exact: true })).toBeVisible();
    await expect.element(field(at)).toHaveFocus();
    await waitForArrival();
    expect(sentLibraryRequests()).toEqual([]);
  },
);

test("sends nothing when the end that is not shown is the only change", async () => {
  await renderLibraryScreen({ library: withJobs(works) });
  await button("Edit Senior engineer").click();
  await worksHere.click();
  await endYear.fill("2023");
  await worksHere.click();

  await button("Save").click();

  await expect.element(button("Edit Senior engineer")).toHaveFocus();
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
});

test("keeps the text when the job is gone, and Cancel gives focus to the nearest thing that is there", async () => {
  const { queryClient, jobsNow } = await renderLibraryScreen({ library: withJobs(works, labs) });
  await openNewRole();
  await title.fill("Team lead");
  await applyLibraryMock({ library: withJobs(labs) });
  await queryClient.refetchQueries();

  await expect.element(form.getByRole("alert")).toHaveTextContent(goneText);
  await expect.element(title).toHaveValue("Team lead");
  await expect.element(button("Save")).toHaveAttribute("aria-disabled", "true");
  expect(jobsNow()).toEqual(["Example Works", "Sample Labs"]);

  await button("Cancel").click();

  await expect.element(heading("Work experience")).toHaveFocus();
  expect(jobsNow()).toEqual(["Sample Labs"]);
  expect(sentLibraryRequests()).toEqual([]);
});

test("Cancel of a new role gives focus back to the add button of its job", async () => {
  await renderLibraryScreen({ library: withJobs(labs, works) });
  await addButton.click();
  await title.fill("Team lead");

  await button("Cancel").click();

  await expect.element(addButton).toHaveFocus();
});
