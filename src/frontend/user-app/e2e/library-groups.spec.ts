import type { Locator, Page } from "@playwright/test";
import { expectFocusOn, tabThrough } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { deleteItem, inMain, itemNamed, libraryTexts, openItem, openNewLibrary, partOf, saveForm } from "./library.ts";

const noSkillsInGroup = "No skills in this group yet. Add them one at a time.";

const nothingInSection = "Nothing in this section yet. Add its first item.";

const groupName = inMain("textbox", "Name of the group");

const itemTitle = inMain("textbox", "Title");

const cardOf = (page: Page, name: string): Locator => page.getByRole("main").getByRole("group", { name, exact: true });

/**
 * Sees something on the page, loads the page anew, and sees it again.
 *
 * @param page - The page of the test.
 * @param expectShown - What to see. It waits by itself.
 */
const expectAlsoAfterReload = async (page: Page, expectShown: () => Promise<void>): Promise<void> => {
  await expectShown();
  await page.reload();
  await expectShown();
};

test("a group takes one skill after another, one is moved and one deleted, and the group goes with the rest", async ({
  page,
}) => {
  const { keyboard } = page;
  const part = partOf(page, libraryTexts.skills);
  const [name, newName] = ["Programming languages", "Languages for programs"];
  const addSkill = inMain("button", `${libraryTexts.addSkill} ${name}`);
  const expectGroup = (group: string, skills: readonly string[]): Promise<void> =>
    expectAlsoAfterReload(page, async () => {
      await expect(part.getByRole("heading", { level: 3 })).toHaveText([group]);
      await expect(cardOf(page, group).getByRole("listitem").getByRole("paragraph")).toHaveText([...skills]);
    });
  await openNewLibrary(page);
  await expect(part.getByText(libraryTexts.noSkills, { exact: true })).toBeVisible();

  await page.getByRole("button", { name: libraryTexts.addSkillGroup, exact: true }).press("Enter");
  await expectFocusOn(page, groupName);
  await keyboard.type(name);
  await saveForm(page);
  await expectFocusOn(page, inMain("heading", name));
  await expect(cardOf(page, name).getByText(noSkillsInGroup, { exact: true })).toBeVisible();
  await tabThrough(page, [
    inMain("button", `${libraryTexts.edit} ${name}`),
    inMain("button", `${libraryTexts.delete} ${name}`),
    addSkill,
  ]);
  for (const skill of ["C#", "SQL", "Мова 🚀"]) {
    await keyboard.press("Enter");
    await expectFocusOn(page, inMain("textbox", "Skill"));
    await keyboard.type(skill);
    await saveForm(page);
    await expectFocusOn(page, addSkill);
  }
  await expectGroup(name, ["C#", "SQL", "Мова 🚀"]);

  await itemNamed(page, "SQL").button(libraryTexts.moveUp).press("Enter");
  await expect(page.getByRole("status").filter({ hasText: "SQL: now 1 of 3." })).toHaveCount(1);
  await expectGroup(name, ["SQL", "C#", "Мова 🚀"]);
  await deleteItem(page, "C#", "Delete the skill");
  await expectFocusOn(page, inMain("heading", name));
  await expectGroup(name, ["SQL", "Мова 🚀"]);

  await openItem(page, name, groupName);
  await page.getByLabel(groupName.name, { exact: true }).fill(newName);
  await saveForm(page);
  await expectFocusOn(page, inMain("button", `${libraryTexts.edit} ${newName}`));
  await expectGroup(newName, ["SQL", "Мова 🚀"]);
  await itemNamed(page, newName).button(libraryTexts.delete).press("Enter");
  await expectFocusOn(page, inMain("group", `Delete “${newName}” with 2 skills? You cannot undo this.`));
  await page.getByRole("button", { name: "Delete the group", exact: true }).press("Enter");
  await expectFocusOn(page, inMain("heading", libraryTexts.skills));
  await expectAlsoAfterReload(page, async () => {
    await expect(part.getByText(libraryTexts.noSkills, { exact: true })).toBeVisible();
    await expect(part.getByRole("group")).toHaveCount(0);
  });
});

test("an own section keeps two items with one title apart, and stays when its last item is deleted", async ({
  page,
}) => {
  const [section, title] = ["Volunteering", "Example festival"];
  const part = partOf(page, libraryTexts.ownSections);
  const addItem = `${libraryTexts.addOwnItem} ${section}`;
  const items = cardOf(page, section).getByRole("group", { name: title, exact: true });
  const buttonOf = (place: number, text: string): Locator =>
    items.nth(place).getByRole("button", { name: `${text} ${title}`, exact: true });
  const expectItems = (lines: readonly (readonly string[])[]): Promise<void> =>
    expectAlsoAfterReload(page, async () => {
      await expect(part.getByRole("heading", { level: 3 })).toHaveText([section]);
      await expect
        .poll(() =>
          items.evaluateAll((elements) =>
            elements.map((element) => [...element.querySelectorAll("h4, p")].map(({ textContent }) => textContent)),
          ),
        )
        .toEqual(lines);
    });
  const addItemAt = async (place: string): Promise<void> => {
    await page.getByRole("button", { name: addItem, exact: true }).press("Enter");
    await expectFocusOn(page, itemTitle);
    await page.keyboard.type(title);
    await page.getByLabel("Organization or place (optional)", { exact: true }).fill(place);
    await saveForm(page);
    await expectFocusOn(page, inMain("button", addItem));
  };
  await openNewLibrary(page);

  await page.getByRole("button", { name: libraryTexts.addOwnSection, exact: true }).press("Enter");
  await expectFocusOn(page, inMain("textbox", "Title of the section"));
  await page.keyboard.type(section);
  await saveForm(page);
  await expectFocusOn(page, inMain("heading", section));
  await addItemAt("Lisbon");
  await addItemAt("");
  await expectItems([[title, "Lisbon"], [title]]);

  await buttonOf(1, libraryTexts.edit).press("Enter");
  await expectFocusOn(page, itemTitle);
  await page.getByLabel("End year", { exact: true }).fill("2024");
  await page.getByRole("textbox", { name: "Description (optional)", exact: true }).focus();
  await expectFocusOn(page, inMain("textbox", "Description (optional)"));
  await page.keyboard.type("Held the door");
  await saveForm(page);
  await expect(buttonOf(1, libraryTexts.edit)).toBeFocused();
  await buttonOf(1, libraryTexts.moveUp).press("Enter");
  await expect(page.getByRole("status").filter({ hasText: `${title}: now 1 of 2.` })).toHaveCount(1);
  await expect(buttonOf(0, libraryTexts.moveUp)).toBeFocused();
  await expectItems([
    [title, "2024", "Held the door"],
    [title, "Lisbon"],
  ]);

  for (const left of [[[title, "Lisbon"]], []]) {
    await buttonOf(0, libraryTexts.delete).press("Enter");
    await page.getByRole("button", { name: "Delete the item", exact: true }).press("Enter");
    await expectFocusOn(page, inMain("heading", section));
    await expectItems(left);
  }
  await expect(cardOf(page, section).getByText(nothingInSection, { exact: true })).toBeVisible();
});
