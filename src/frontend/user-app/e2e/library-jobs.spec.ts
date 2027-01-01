import type { Page } from "@playwright/test";
import { expectFocusOn, tabThrough } from "./account.ts";
import type { FocusStop } from "./account.ts";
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

/**
 * Selects characters with the keyboard, from the end of the text to its start.
 *
 * @param page - The page of the test. Keyboard focus is in the text of a bullet.
 * @param after - How many characters stand after the selection.
 * @param length - How many characters are selected.
 */
const selectBack = async ({ keyboard }: Page, after: number, length: number): Promise<void> => {
  await keyboard.press("End");
  for (let left = after; left > 0; left -= 1) {
    await keyboard.press("ArrowLeft");
  }
  for (let left = length; left > 0; left -= 1) {
    await keyboard.press("Shift+ArrowLeft");
  }
};

const bulletArea: FocusStop = { landmark: "main", role: "textbox", name: "Text of the bullet" };

const boldButton: FocusStop = { landmark: "main", role: "button", name: "Bold" };

const linkButton: FocusStop = { landmark: "main", role: "button", name: "Link" };

test("a user writes a bullet with a bold word and a link with the keyboard, and reads it after a reload", async ({
  page,
}) => {
  const { keyboard } = page;
  const addButton = itemNamed(page, second.title).button(libraryTexts.addBullet);
  const items = partOf(page, libraryTexts.work).getByRole("listitem");
  await openNewLibrary(page);
  await addJob(page, second);

  await addButton.press("Enter");
  await expectFocusOn(page, bulletArea);
  await keyboard.type("Cut the time by half, see the work");
  await selectBack(page, 0, "the work".length);
  await keyboard.press("Shift+Tab");
  await expectFocusOn(page, linkButton);
  await keyboard.press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "textbox", name: "Link address" });
  await keyboard.type("example.test/work");
  await keyboard.press("Enter");
  await expectFocusOn(page, bulletArea);
  await selectBack(page, ", see the work".length, "half".length);
  await keyboard.press("Shift+Tab");
  await keyboard.press("Shift+Tab");
  await expectFocusOn(page, boldButton);
  await keyboard.press("Enter");
  await expectFocusOn(page, bulletArea);
  await saveForm(page);
  await expectFocusOn(page, {
    landmark: "main",
    role: "button",
    name: `${libraryTexts.addBullet} ${second.title}`,
  });

  const expectBullet = async (): Promise<void> => {
    await expect(items).toHaveCount(1);
    await expect(items.getByRole("paragraph")).toHaveText("Cut the time by half, see the work");
    await expect(items.getByRole("strong")).toHaveText("half");
    await expect(items.getByRole("link")).toHaveText("the work");
    await expect(items.getByRole("link")).toHaveAttribute("href", "https://example.test/work");
  };
  await expectBullet();
  await page.reload();
  await expectBullet();
});

test("a user moves a bullet twice with the keyboard and deletes one, and reads the rest after a reload", async ({
  page,
}) => {
  const addButton = itemNamed(page, second.title).button(libraryTexts.addBullet);
  const texts = partOf(page, libraryTexts.work).getByRole("listitem").getByRole("paragraph");
  await openNewLibrary(page);
  await addJob(page, second);
  for (const text of ["First", "Second", "Third"]) {
    await addButton.press("Enter");
    await expectFocusOn(page, bulletArea);
    await page.keyboard.type(text);
    await saveForm(page);
  }
  await expect(texts).toHaveText(["First", "Second", "Third"]);

  await itemNamed(page, "Bullet 3").button(libraryTexts.moveUp).press("Enter");
  await expect(page.getByRole("status").filter({ hasText: "Bullet: now 2 of 3." })).toHaveCount(1);
  await expectFocusOn(page, { landmark: "main", role: "button", name: `${libraryTexts.moveUp} Bullet 2` });
  await page.keyboard.press("Enter");
  await expect(page.getByRole("status").filter({ hasText: "Bullet: now 1 of 3." })).toHaveCount(1);
  await expectFocusOn(page, { landmark: "main", role: "button", name: `${libraryTexts.moveUp} Bullet 1` });
  await expect(texts).toHaveText(["Third", "First", "Second"]);

  await itemNamed(page, "Bullet 2").button(libraryTexts.delete).press("Enter");
  await expectFocusOn(page, {
    landmark: "main",
    role: "group",
    name: "Delete this bullet? You cannot undo this.",
  });
  await tabThrough(page, [{ landmark: "main", role: "button", name: "Delete the bullet" }]);
  await page.keyboard.press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "heading", name: second.title });
  await page.reload();
  await expect(texts).toHaveText(["Third", "Second"]);
});
