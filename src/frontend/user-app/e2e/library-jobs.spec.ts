import type { Page } from "@playwright/test";
import { expectFocusOn, tabThrough } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { addJob, itemNamed, libraryTexts, openNewLibrary, partOf, saveForm } from "./library.ts";

const first = { company: "Olena & Sons Café", title: "Інженерка", startYear: "2015", endYear: "2019" };

const second = { company: "Example Works", title: "Senior engineer", startYear: "2020" };

/**
 * Sees that the work experience holds these jobs and no other one, in this order, each with its roles.
 *
 * @param page - The page of the test.
 * @param jobs - The company and the titles of the roles of each job.
 */
const expectJobs = async (page: Page, jobs: readonly (readonly [string, ...string[]])[]): Promise<void> => {
  const work = partOf(page, libraryTexts.work);

  await expect(work.getByRole("heading", { level: 3 })).toHaveText(jobs.map(([company]) => company));
  for (const [company, ...titles] of jobs) {
    const card = work.getByRole("group", { name: company, exact: true });
    await expect(card.getByRole("heading", { level: 4 })).toHaveText(titles);
  }
};

test("a user adds two jobs with the keyboard, moves one, and reads them after a reload", async ({ page }) => {
  await openNewLibrary(page);
  await expect(partOf(page, libraryTexts.work).getByText(libraryTexts.noJobs, { exact: true })).toBeVisible();

  await addJob(page, first);
  await expectJobs(page, [[first.company, first.title]]);
  await addJob(page, second);
  await expectJobs(page, [
    [first.company, first.title],
    [second.company, second.title],
  ]);
  const work = partOf(page, libraryTexts.work);
  await expect(work.getByText("2015 – 2019", { exact: true })).toBeVisible();
  await expect(work.getByText("2020 – present", { exact: true })).toBeVisible();

  const moveUp = itemNamed(page, second.company).button(libraryTexts.moveUp);
  await moveUp.press("Enter");
  await expect(page.getByRole("status").filter({ hasText: `${second.company}: now 1 of 2.` })).toHaveCount(1);
  await expectFocusOn(page, { landmark: "main", role: "button", name: `${libraryTexts.moveUp} ${second.company}` });

  const moved = [
    [second.company, second.title],
    [first.company, first.title],
  ] as const;
  await expectJobs(page, moved);
  await page.reload();
  await expectJobs(page, moved);
});

test("a user deletes a job with its role with the keyboard, and it stays away after a reload", async ({ page }) => {
  await openNewLibrary(page);
  await addJob(page, first);
  await addJob(page, second);

  await itemNamed(page, first.company).button(libraryTexts.delete).press("Enter");
  await expectFocusOn(page, {
    landmark: "main",
    role: "group",
    name: `Delete “${first.company}” with 1 role? You cannot undo this.`,
  });
  await tabThrough(page, [{ landmark: "main", role: "button", name: "Delete the job" }]);
  await page.keyboard.press("Enter");

  await expectFocusOn(page, { landmark: "main", role: "heading", name: libraryTexts.work });
  await expectJobs(page, [[second.company, second.title]]);
  await page.reload();
  await expectJobs(page, [[second.company, second.title]]);
});

test("a user keeps the roles of a job with the keyboard, and reads them after a reload", async ({ page }) => {
  const work = partOf(page, libraryTexts.work);
  const roles = work.getByRole("heading", { level: 4 });
  await openNewLibrary(page);
  await addJob(page, second);
  await expect(itemNamed(page, second.title).button(libraryTexts.delete)).toHaveCount(0);

  await itemNamed(page, second.company).button(libraryTexts.addRole).press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "textbox", name: "Role title" });
  await page.keyboard.type(first.title);
  await page.getByLabel("Start year", { exact: true }).fill(first.startYear);
  await page.getByLabel("End year", { exact: true }).fill(first.endYear);
  await saveForm(page);
  await expectFocusOn(page, { landmark: "main", role: "heading", name: first.title });
  await expect(roles).toHaveText([second.title, first.title]);

  await itemNamed(page, first.title).button(libraryTexts.edit).press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "textbox", name: "Role title" });
  await page.getByLabel("Start month", { exact: true }).selectOption("March");
  await page.getByLabel("I work here now", { exact: true }).press("Space");
  await expect(page.getByLabel("End year", { exact: true })).toHaveCount(0);
  await page.getByRole("button", { name: libraryTexts.save, exact: true }).focus();
  await saveForm(page);
  await expectFocusOn(page, { landmark: "main", role: "button", name: `${libraryTexts.edit} ${first.title}` });
  await expect(work.getByText("March 2015 – present", { exact: true })).toBeVisible();

  await itemNamed(page, first.title).button(libraryTexts.moveUp).press("Enter");
  await expect(page.getByRole("status").filter({ hasText: `${first.title}: now 1 of 2.` })).toHaveCount(1);
  await expectFocusOn(page, { landmark: "main", role: "button", name: `${libraryTexts.moveUp} ${first.title}` });
  await page.reload();
  await expect(roles).toHaveText([first.title, second.title]);
  await expect(work.getByText("March 2015 – present", { exact: true })).toBeVisible();

  await itemNamed(page, second.title).button(libraryTexts.delete).press("Enter");
  await expectFocusOn(page, {
    landmark: "main",
    role: "group",
    name: `Delete “${second.title}”? You cannot undo this.`,
  });
  await tabThrough(page, [{ landmark: "main", role: "button", name: "Delete the role" }]);
  await page.keyboard.press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "heading", name: second.company });
  await page.reload();
  await expect(roles).toHaveText([first.title]);
  await expect(itemNamed(page, first.title).button(libraryTexts.delete)).toHaveCount(0);
});
