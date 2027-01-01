import type { Locator, Page } from "@playwright/test";
import { expect } from "./fixtures.ts";

/**
 * The path of the library page.
 */
export const libraryPath = "/library";

/**
 * The English texts of the library page that every spec of the library needs.
 */
export const libraryTexts = {
  title: "Your library",
  profile: "Profile",
  save: "Save",
  cancel: "Cancel",
  edit: "Edit",
  savedNow: "Saved now",
  useSaved: "Use the saved text",
  saveMine: "Save mine over it",
} as const;

/**
 * The buttons of one item of the library.
 */
export interface LibraryItem {
  /** Finds a button of the item by its text, such as "Edit". The name of a button is its text and then its item. */
  readonly button: (text: string) => Locator;
}

/**
 * Finds a part of the library page by its heading.
 *
 * @param page - The page of the test.
 * @param heading - The heading of the part, such as "Profile".
 * @returns The part.
 */
export const partOf = (page: Page, heading: string): Locator =>
  page.getByRole("main").getByRole("region", { name: heading, exact: true });

/**
 * Finds an item of the library by its name.
 *
 * @param page - The page of the test.
 * @param name - The name of the item as its buttons say it: "Profile", a company, a role title.
 * @returns The item.
 */
export const itemNamed = (page: Page, name: string): LibraryItem => ({
  button: (text) => page.getByRole("main").getByRole("button", { name: `${text} ${name}`, exact: true }),
});

/**
 * Opens the library page of a signed-in user by its address. It ends when the library is on the page.
 *
 * @param page - The page of the test.
 */
export const openLibrary = async (page: Page): Promise<void> => {
  await page.goto(libraryPath);

  await expect(page.getByRole("heading", { level: 1 })).toHaveText(libraryTexts.title);
  await expect(partOf(page, libraryTexts.profile)).toBeVisible();
};

/**
 * Presses Enter where keyboard focus is, on "Save" or in a field of the open form, which saves the form. It ends when
 * the form has closed, so the server stored the change and the page shows the library that was read after it.
 *
 * @param page - The page of the test.
 */
export const saveForm = async (page: Page): Promise<void> => {
  await page.keyboard.press("Enter");

  await expect(page.getByRole("main").getByRole("form")).toHaveCount(0);
};
