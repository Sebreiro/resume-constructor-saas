import type { Locator, Page } from "@playwright/test";
import { expectFocusOn, makeVerifiedAccount, signIn, tabThrough, testPassword } from "./account.ts";
import type { FocusStop } from "./account.ts";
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
  contacts: "Contacts",
  work: "Work experience",
  addContact: "Add a contact",
  addJob: "Add a job",
  addRole: "Add a role",
  addBullet: "Add a bullet",
  noName: "No name yet. Your name and your location stand at the top of every resume.",
  noContacts: "No contacts yet. Add an e-mail address, a phone number or a link.",
  noJobs: "No jobs yet. Add a job with its first role, and then the bullets that say what you did.",
  save: "Save",
  cancel: "Cancel",
  edit: "Edit",
  moveUp: "Move up",
  moveDown: "Move down",
  delete: "Delete",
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
 * Makes an account of its own, signs it in and opens its library, which is empty.
 *
 * @param page - The page of the test.
 * @returns The address of the account.
 */
export const openNewLibrary = async (page: Page): Promise<string> => {
  const address = await makeVerifiedAccount(page);
  await signIn(page, address, testPassword);
  await openLibrary(page);

  return address;
};

/**
 * What a test types into the form of a contact.
 */
export interface TypedContact {
  /** The kind, by its text in the select. */
  readonly kind: string;

  /** The label of the field of the value, which follows the kind. */
  readonly field: string;

  /** The value. */
  readonly value: string;

  /** The label, for the kind "Other" only. */
  readonly label?: string;
}

/**
 * Adds a contact with the keyboard, from the button to Enter in the last field. It ends when the contact is saved and
 * the button has focus again.
 *
 * @param page - The page of the test.
 * @param contact - What is typed.
 */
export const addContact = async (page: Page, { kind, field, value, label }: TypedContact): Promise<void> => {
  const addButton = page.getByRole("button", { name: libraryTexts.addContact, exact: true });
  await addButton.press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "combobox", name: "Kind" });
  await page.getByLabel("Kind", { exact: true }).selectOption(kind);
  if (label !== undefined) {
    await page.getByLabel("Label", { exact: true }).fill(label);
  }
  await page.getByLabel(field, { exact: true }).fill(value);
  await saveForm(page);

  await expectFocusOn(page, { landmark: "main", role: "button", name: libraryTexts.addContact });
};

/**
 * What a test types into the form of a new job.
 */
export interface TypedJob {
  /** The company. */
  readonly company: string;

  /** The title of its first role. */
  readonly title: string;

  /** The year the role started. */
  readonly startYear: string;

  /** The year the role ended; the person still works there when absent. */
  readonly endYear?: string;
}

/**
 * Adds a job with its first role with the keyboard alone, from the button to Enter on "Save". It ends when the job is
 * saved and its company has focus.
 *
 * @param page - The page of the test.
 * @param job - What is typed.
 */
export const addJob = async (page: Page, { company, title, startYear, endYear }: TypedJob): Promise<void> => {
  const { keyboard } = page;
  const field = (role: FocusStop["role"], name: string): FocusStop => ({ landmark: "main", role, name });
  await page.getByRole("button", { name: libraryTexts.addJob, exact: true }).press("Enter");
  await expectFocusOn(page, field("textbox", "Company"));
  await keyboard.type(company);
  await tabThrough(page, [field("textbox", "One-line description (optional)"), field("textbox", "Role title")]);
  await keyboard.type(title);
  await tabThrough(page, [
    field("textbox", "Location (optional)"),
    field("combobox", "Start month"),
    field("textbox", "Start year"),
  ]);
  await keyboard.type(startYear);
  await tabThrough(page, [field("checkbox", "I work here now")]);
  if (endYear === undefined) {
    await keyboard.press("Space");
  } else {
    await tabThrough(page, [field("combobox", "End month"), field("textbox", "End year")]);
    await keyboard.type(endYear);
  }
  await tabThrough(page, [field("button", libraryTexts.save)]);
  await saveForm(page);

  await expectFocusOn(page, field("heading", company));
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
