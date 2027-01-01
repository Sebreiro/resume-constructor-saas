import type { Page } from "@playwright/test";
import { expectFocusOn, makeVerifiedAccount, signIn, tabThrough, testPassword } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { itemNamed, libraryPath, libraryTexts, openLibrary, partOf, saveForm } from "./library.ts";

const fullNameLabel = "Full name";
const locationLabel = "Location (optional)";
const addText = "Add your profile";
const firstName = "Олена Ковальчук 🚀";
const laterName = "Олена Ковальчук-Лінн 🧭";
const firstLocation = "Łódź";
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
