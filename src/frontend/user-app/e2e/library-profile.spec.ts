import type { Page } from "@playwright/test";
import { expectFocusOn, makeVerifiedAccount, signIn, signOut, tabThrough, testPassword } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { itemNamed, libraryPath, libraryTexts, openLibrary, partOf, saveForm } from "./library.ts";

const fullNameLabel = "Full name";
const locationLabel = "Location (optional)";
const addText = "Add your profile";
const firstName = "Олена Ковальчук 🚀";
const laterName = "Олена Ковальчук-Лінн 🧭";
const firstLocation = "Łódź";
const changedText =
  "This was changed in another tab or on another device after you opened it. " +
  "Your text is not saved yet. Choose which one to keep.";
const finishFirst = "This text is not saved yet. Save it or press Cancel first.";

/**
 * Makes an account of its own, signs it in and opens its library, which is empty.
 *
 * @param page - The page of the test.
 */
const openNewLibrary = async (page: Page): Promise<void> => {
  const address = await makeVerifiedAccount(page);
  await signIn(page, address, testPassword);
  await openLibrary(page);
};

test("a new user adds a profile, edits it, and reads it after a reload", async ({ page }) => {
  await openNewLibrary(page);
  const profile = partOf(page, libraryTexts.profile);

  await profile.getByRole("button", { name: addText, exact: true }).press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "textbox", name: fullNameLabel });
  await page.keyboard.insertText(firstName);
  await tabThrough(page, [{ landmark: "main", role: "textbox", name: locationLabel }]);
  await page.keyboard.insertText(firstLocation);
  await tabThrough(page, [{ landmark: "main", role: "button", name: libraryTexts.save }]);
  await saveForm(page);

  await expectFocusOn(page, { landmark: "main", role: "button", name: "Edit Profile" });
  await expect(profile.getByRole("definition")).toHaveText([firstName, firstLocation]);

  await page.keyboard.press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "textbox", name: fullNameLabel });
  await page.getByLabel(fullNameLabel, { exact: true }).fill(laterName);
  await saveForm(page);
  await expect(profile.getByRole("definition")).toHaveText([laterName, firstLocation]);
  await page.reload();

  await expect(profile.getByRole("definition")).toHaveText([laterName, firstLocation]);
  await expect(itemNamed(page, libraryTexts.profile).button(libraryTexts.edit)).toBeVisible();
});

test("a changed form holds the link to the account page and the Back of the browser", async ({ page }) => {
  await openNewLibrary(page);
  const nameField = page.getByLabel(fullNameLabel, { exact: true });
  const saveButton = { landmark: "main", role: "button", name: libraryTexts.save } as const;
  const message = page.getByRole("main").getByRole("alert");
  await page.getByRole("banner").getByRole("link", { name: "Account", exact: true }).click();
  await expect(page).toHaveURL("/account");
  await page.getByRole("banner").getByRole("link", { name: "Library", exact: true }).click();
  await page.getByRole("button", { name: addText, exact: true }).click();
  await nameField.fill(firstName);

  await page.getByRole("banner").getByRole("link", { name: "Account", exact: true }).click();
  await expect(message).toHaveText(finishFirst);
  await expectFocusOn(page, saveButton);
  await nameField.focus();
  await page.evaluate(() => {
    window.history.back();
  });

  await expectFocusOn(page, saveButton);
  await expect(page).toHaveURL(libraryPath);
  await expect(nameField).toHaveValue(firstName);

  await page.getByRole("button", { name: libraryTexts.cancel, exact: true }).click();
  await page.goBack();
  await expect(page).toHaveURL("/account");
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("Your account");
});

/**
 * Opens the form of the stored profile and types another name. Nothing is saved.
 *
 * @param page - The page of the test.
 * @param name - The name.
 */
const typeName = async (page: Page, name: string): Promise<void> => {
  await itemNamed(page, libraryTexts.profile).button(libraryTexts.edit).press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "textbox", name: fullNameLabel });
  await page.getByLabel(fullNameLabel, { exact: true }).fill(name);
};

test("two tabs that edit one profile never go over each other unseen", async ({ page, context }) => {
  await openNewLibrary(page);
  await page.getByRole("button", { name: addText, exact: true }).press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "textbox", name: fullNameLabel });
  await page.getByLabel(fullNameLabel, { exact: true }).fill(firstName);
  await saveForm(page);
  const otherPage = await context.newPage();
  await openLibrary(otherPage);
  const definitionsOf = (tab: Page) => partOf(tab, libraryTexts.profile).getByRole("definition");
  const form = page.getByRole("main").getByRole("form");
  const savedNow = form.getByRole("group", { name: libraryTexts.savedNow, exact: true });

  for (const { button, theirs, mine, kept } of [
    { button: libraryTexts.useSaved, theirs: "Марія Гук", mine: "Марія Лінн", kept: "Марія Гук" },
    { button: libraryTexts.saveMine, theirs: "Ірина Гук", mine: "Ірина Лінн", kept: "Ірина Лінн" },
  ] as const) {
    await typeName(page, mine);
    await typeName(otherPage, theirs);
    await saveForm(otherPage);
    await page.keyboard.press("Enter");

    await expect(form.getByRole("alert")).toHaveText(changedText);
    await expect(savedNow.getByRole("definition")).toHaveText([theirs]);
    await expect(page.getByLabel(fullNameLabel, { exact: true })).toHaveValue(mine);
    await savedNow.getByRole("button", { name: button, exact: true }).press("Enter");

    await expectFocusOn(page, { landmark: "main", role: "button", name: "Edit Profile" });
    await expect(definitionsOf(page)).toHaveText([kept]);
    await otherPage.reload();
    await expect(definitionsOf(otherPage)).toHaveText([kept]);
  }
});

test("a form of one account saves nothing into another one and leaves with its text", async ({ page, context }) => {
  const laterAddress = await makeVerifiedAccount(page);
  await openNewLibrary(page);
  await page.getByRole("button", { name: addText, exact: true }).press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "textbox", name: fullNameLabel });
  await page.getByLabel(fullNameLabel, { exact: true }).fill(firstName);
  const otherPage = await context.newPage();
  await openLibrary(otherPage);
  await signOut(otherPage);
  await signIn(otherPage, laterAddress, testPassword);

  await page.keyboard.press("Enter");

  await expectFocusOn(page, { landmark: "main", role: "heading", name: libraryTexts.title });
  await expect(page.getByRole("button", { name: addText, exact: true })).toBeVisible();
  await expect(page.getByRole("main").getByRole("form")).toHaveCount(0);
  await expect(page.getByRole("main").getByRole("alert")).toHaveCount(0);
  await openLibrary(otherPage);
  await expect(otherPage.getByRole("button", { name: addText, exact: true })).toBeVisible();
});
