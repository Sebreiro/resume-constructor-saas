import type { Page } from "@playwright/test";
import { expectFocusOn, makeVerifiedAccount, signIn, tabThrough, testPassword } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { itemNamed, libraryTexts, openLibrary, partOf, saveForm } from "./library.ts";

const fullNameLabel = "Full name";
const locationLabel = "Location (optional)";
const addText = "Add your profile";
const firstName = "Олена Ковальчук 🚀";
const laterName = "Олена Ковальчук-Лінн 🧭";
const firstLocation = "Łódź";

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
