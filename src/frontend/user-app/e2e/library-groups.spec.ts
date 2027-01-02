import type { Locator, Page } from "@playwright/test";
import { isolatedName } from "../src/shared/i18n/isolated-name.ts";
import { expectFocusOn, tabThrough } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { openFilledLibrary } from "./library-content.ts";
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
  await expect(page.getByRole("status").filter({ hasText: `${isolatedName("SQL")}: now 1 of 3.` })).toHaveCount(1);
  await expectGroup(name, ["SQL", "C#", "Мова 🚀"]);
  await deleteItem(page, "C#", "Delete the skill");
  await expectFocusOn(page, inMain("heading", name));
  await expectGroup(name, ["SQL", "Мова 🚀"]);

  await openItem(page, name, groupName);
  await page.getByLabel(groupName.name, { exact: true }).fill(newName);
  await saveForm(page);
  await expectFocusOn(page, inMain("button", `${libraryTexts.edit} ${newName}`));
  await expectGroup(newName, ["SQL", "Мова 🚀"]);
  const deleteText = `Delete “${isolatedName(newName)}” with 2 skills? You cannot undo this.`;
  await itemNamed(page, newName).button(libraryTexts.delete).press("Enter");
  await expectFocusOn(page, inMain("group", `${deleteText} It also disappears from every resume that shows it.`));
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
  await expect(page.getByRole("status").filter({ hasText: `${isolatedName(title)}: now 1 of 2.` })).toHaveCount(1);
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

/**
 * Sees the cards of a section in their order, each with its name and with what stands under it, before and after a
 * reload.
 *
 * @param page - The page of the test.
 * @param section - The heading of the section.
 * @param under - Finds the texts of what stands in a card.
 * @param cards - The name of each card with those texts.
 */
const expectCards = (
  page: Page,
  section: string,
  under: (card: Locator) => Locator,
  cards: readonly (readonly [name: string, parts: readonly string[]])[],
): Promise<void> =>
  expectAlsoAfterReload(page, async () => {
    await expect(partOf(page, section).getByRole("heading", { level: 3 })).toHaveText(cards.map(([name]) => name));
    for (const [name, parts] of cards) {
      await expect(under(cardOf(page, name))).toHaveText([...parts]);
    }
  });

/**
 * Moves a card with one of its buttons, and sees that the move is announced and focus stays on the button.
 */
const moveCard = async (page: Page, name: string, button: string, place: string): Promise<void> => {
  await itemNamed(page, name).button(button).press("Enter");
  await expect(page.getByRole("status").filter({ hasText: `${isolatedName(name)}: ${place}` })).toHaveCount(1);
  await expectFocusOn(page, inMain("button", `${button} ${name}`));
};

test("a group of skills is moved up and down with its skills", async ({ page }) => {
  const [tools, languages] = [
    ["Design tools", ["Drawing", "Sketching"]],
    ["Programming languages", ["C#", "SQL"]],
  ] as const;
  const skillsIn = (card: Locator): Locator => card.getByRole("listitem").getByRole("paragraph");
  await openFilledLibrary(page, { skillGroups: [tools, languages].map(([name, skills]) => ({ name, skills })) });
  await expectCards(page, libraryTexts.skills, skillsIn, [tools, languages]);

  await moveCard(page, languages[0], libraryTexts.moveUp, "now 1 of 2.");
  await expectCards(page, libraryTexts.skills, skillsIn, [languages, tools]);

  await moveCard(page, languages[0], libraryTexts.moveDown, "now 2 of 2.");
  await expectCards(page, libraryTexts.skills, skillsIn, [tools, languages]);
});

test("an own section is moved and gets another title, and its items stay in it", async ({ page }) => {
  const [volunteering, awards] = [
    ["Volunteering", ["Example festival", "Example shelter"]],
    ["Awards", ["Example prize"]],
  ] as const;
  const newTitle = "Unpaid work";
  const titlesIn = (card: Locator): Locator => card.getByRole("heading", { level: 4 });
  await openFilledLibrary(page, {
    ownSections: [volunteering, awards].map(([title, items]) => ({
      title,
      items: items.map((item) => ({ title: item })),
    })),
  });
  await expectCards(page, libraryTexts.ownSections, titlesIn, [volunteering, awards]);

  await moveCard(page, volunteering[0], libraryTexts.moveDown, "now 2 of 2.");
  await expectCards(page, libraryTexts.ownSections, titlesIn, [awards, volunteering]);

  await openItem(page, volunteering[0], inMain("textbox", "Title of the section"));
  await page.getByLabel("Title of the section", { exact: true }).fill(newTitle);
  await saveForm(page);
  await expectFocusOn(page, inMain("button", `${libraryTexts.edit} ${newTitle}`));
  await expectCards(page, libraryTexts.ownSections, titlesIn, [awards, [newTitle, volunteering[1]]]);

  await moveCard(page, newTitle, libraryTexts.moveUp, "now 1 of 2.");
  await expectCards(page, libraryTexts.ownSections, titlesIn, [[newTitle, volunteering[1]], awards]);
});
