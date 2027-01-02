import type { Locator, Page } from "@playwright/test";
import { expect, test } from "./fixtures.ts";
import { libraryTexts, openNewLibrary } from "./library.ts";
import { isWholeInWindow, placeOf, waitForTwoDrawings } from "./window.ts";

/**
 * A window lower than each form, so a wrong field and the button that finds it do not fit together.
 */
const lowWindow = { width: 800, height: 220 } as const;

/**
 * Scrolls the page as far as an element can come to one edge of the window.
 */
const scrollTo = (element: Locator, block: "start" | "end"): Promise<void> =>
  element.evaluate((target, edge) => {
    target.scrollIntoView({ block: edge, behavior: "instant" });
  }, block);

/**
 * Sends a form with Enter while its wrong field is cut or outside the window, and sees that the field has focus after
 * it and stands in the window with its label, also once the browser has drawn the page again.
 *
 * @param page - The page of the test.
 * @param from - The element with focus at the press: the button of the form, or another field.
 * @param edge - The edge of the window that element stands at.
 * @param wrong - The first wrong field.
 */
const expectShown = async (page: Page, from: Locator, edge: "start" | "end", wrong: Locator): Promise<void> => {
  await from.focus();
  await scrollTo(from, edge);
  await waitForTwoDrawings(page);
  expect(await isWholeInWindow(wrong), "the wrong field is in the window before the press").toBe(false);

  await page.keyboard.press("Enter");

  await expect(wrong).toBeFocused();
  await waitForTwoDrawings(page);
  expect(await isWholeInWindow(wrong), "the wrong field and its label are in the window").toBe(true);
};

const addForm = async (page: Page, add: string) => {
  await page.getByRole("button", { name: add, exact: true }).press("Enter");
  const form = page.getByRole("main").getByRole("form");
  await expect(form).toBeVisible();
  const save = form.getByRole("button", { name: libraryTexts.save, exact: true });
  return { form, save };
};

/**
 * A form for each kind of field that can be wrong: the button that opens the form, what is filled so the field is the
 * first wrong one, and the field.
 */
const forms = [
  { kind: "a line", add: libraryTexts.addProject, filled: [], role: "textbox", name: "Name of the project" },
  {
    kind: "a select",
    add: libraryTexts.addLanguage,
    filled: ["Name of the language"],
    role: "combobox",
    name: "Level",
  },
  { kind: "a formatted text", add: libraryTexts.addSummary, filled: [], role: "textbox", name: "Text of the summary" },
] as const;

for (const { kind, add, filled, role, name } of forms) {
  test(`the first wrong field comes into the window with its label: ${kind}`, async ({ page }) => {
    await openNewLibrary(page);
    await page.setViewportSize(lowWindow);
    const { form, save } = await addForm(page, add);
    for (const label of filled) {
      await form.getByLabel(label, { exact: true }).fill("Ukrainian");
    }

    await expectShown(page, save, "start", form.getByRole(role, { name, exact: true }));
  });
}

test("a wrong field below the window comes into it with its label", async ({ page }) => {
  await openNewLibrary(page);
  await page.setViewportSize(lowWindow);
  const { form } = await addForm(page, libraryTexts.addEducation);
  const fields = form.getByRole("textbox");
  await fields.first().fill("BSc in Physics");

  await expectShown(page, fields.first(), "end", fields.nth(1));
});

test("the page does not move when the wrong field stands in the window already", async ({ page }) => {
  await openNewLibrary(page);
  const { form, save } = await addForm(page, libraryTexts.addProject);
  const name = form.getByLabel("Name of the project", { exact: true });
  await save.focus();
  await scrollTo(form.getByText("Name of the project", { exact: true }), "start");
  await waitForTwoDrawings(page);
  const before = await placeOf(name);
  expect(Math.abs(before.top), "the label stands at the upper edge of the window").toBeLessThan(1);
  expect(before.scrolled).toBeGreaterThan(0);

  await page.keyboard.press("Enter");

  await expect(name).toBeFocused();
  await expect(name).toHaveAccessibleDescription(/\S/u);
  await waitForTwoDrawings(page);
  expect((await placeOf(name)).scrolled).toBe(before.scrolled);
});

test("the sign-up form shows its first wrong field with its label too", async ({ page }) => {
  await page.goto("/sign-up");
  await page.setViewportSize(lowWindow);
  const create = page.getByRole("button", { name: "Create account", exact: true });
  const email = page.getByLabel("E-mail address", { exact: true });

  await expectShown(page, create, "start", email);

  await email.fill("visitor@example.test");
  await expectShown(page, create, "start", page.getByLabel("Password", { exact: true }));
});
