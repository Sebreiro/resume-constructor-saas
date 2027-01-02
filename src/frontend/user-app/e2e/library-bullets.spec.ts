import type { Page } from "@playwright/test";
import { expectFocusOn, tabThrough } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { openFilledLibrary } from "./library-content.ts";
import {
  addBullet,
  bulletArea,
  bulletField,
  bulletsOf,
  expectText,
  itemNamed,
  libraryTexts,
  openNewBullet,
  pressCommand,
  saveForm,
  selectBack,
} from "./library.ts";
import type { ReadText } from "./library.ts";

const title = "Senior engineer";

const jobWithRole = { jobs: [{ company: "Example Works", roles: [{ title, start: "2020" }] }] } as const;

/**
 * Makes a library of its own with one job, whose role has no bullet yet, and opens the form of a new one.
 *
 * @param page - The page of the test.
 */
const openFirstBullet = async (page: Page): Promise<void> => {
  await openFilledLibrary(page, jobWithRole);
  await openNewBullet(page, title);
};

/**
 * Sees that the role has one bullet with one text, in the list and in the area of its form, and then the same after a
 * reload of the page. The form is closed again.
 *
 * @param page - The page of the test.
 * @param expected - The text.
 */
const expectStoredBullet = async (page: Page, expected: ReadText): Promise<void> => {
  const bullets = bulletsOf(page);
  const expectBullet = async (): Promise<void> => {
    await expect(bullets).toHaveCount(1);
    await expectText(bullets.getByRole("paragraph"), expected);
    await itemNamed(page, "Bullet 1").button(libraryTexts.edit).press("Enter");
    await expectFocusOn(page, bulletField.area);
    await expectText(bulletArea(page), expected);
    await page.getByRole("button", { name: libraryTexts.cancel, exact: true }).press("Enter");
    await expect(bulletArea(page)).toHaveCount(0);
  };

  await expectBullet();
  await page.reload();
  await expectBullet();
};

/**
 * Pastes into the area with a paste event that carries its data, so the clipboard of the machine is neither read nor
 * written. The data is set on the event itself, because not every browser takes it from the one who makes the event.
 *
 * @param page - The page of the test, with the form of a bullet open.
 * @param html - The pasted HTML, as another page gives it.
 */
const pasteHtml = (page: Page, html: string): Promise<void> =>
  bulletArea(page).evaluate((area, pasted) => {
    const clipboardData = new DataTransfer();
    clipboardData.setData("text/html", pasted);
    const event = new ClipboardEvent("paste", { bubbles: true, cancelable: true });
    Object.defineProperty(event, "clipboardData", { value: clipboardData });
    area.dispatchEvent(event);
  }, html);

test("a bullet with bold words and a link is written, undone, saved with Enter, and read after a reload", async ({
  page,
}) => {
  const text = "Cut the build time by half in a year, see the report";
  const area = bulletArea(page);
  const boldButton = page.getByRole("button", { name: bulletField.bold.name, exact: true });
  await openFirstBullet(page);
  await page.keyboard.type(text);

  await selectBack(page, " in a year, see the report".length, "half".length);
  await expect(boldButton).toHaveAttribute("aria-pressed", "false");
  await boldButton.click();
  await expectFocusOn(page, bulletField.area);
  await expect(boldButton).toHaveAttribute("aria-pressed", "true");
  await expectText(area, { text, bold: ["half"], links: [] });

  await selectBack(page, ", see the report".length, "a year".length);
  await pressCommand(page, "b");
  await expectText(area, { text, bold: ["half", "a year"], links: [] });
  await pressCommand(page, "z");
  await expectText(area, { text, bold: ["half"], links: [] });
  await pressCommand(page, "Shift+z");
  await expectText(area, { text, bold: ["half", "a year"], links: [] });

  await selectBack(page, 0, "the report".length);
  await page.getByRole("button", { name: bulletField.link.name, exact: true }).click();
  await expectFocusOn(page, { landmark: "main", role: "textbox", name: "Link address" });
  await page.keyboard.type("example.test/report");
  await page.getByRole("button", { name: "Set the link", exact: true }).click();
  await expectFocusOn(page, bulletField.area);
  const written = { text, bold: ["half", "a year"], links: [["the report", "https://example.test/report"]] } as const;
  await expectText(area, written);

  await pressCommand(page, "a");
  await page.keyboard.press("Delete");
  await expectText(area, { text: "", bold: [], links: [] });
  await pressCommand(page, "z");
  await expectText(area, written);
  await saveForm(page);

  await expectStoredBullet(page, written);
});

test("a paste of another page becomes one paragraph with its bold words and the allowed link only", async ({
  page,
}) => {
  await openFirstBullet(page);
  await page.keyboard.type("Before. ");

  await pasteHtml(
    page,
    `<html><body><!--StartFragment-->
      <h2 style="color: rgb(200, 0, 0)">A heading</h2>
      <p>Led <b>four</b> people<img src="https://image.example.test/one.png" onerror="window.pasteRan = true"></p>
      <p style="background: yellow">See <a href="https://example.test/talk" onclick="pasteRan = true">the talk</a>
        and <a href="javascript:window.pasteRan=true">the trap</a><script>window.pasteRan = true</script></p>
    <!--EndFragment--></body></html>`,
  );

  const expected = {
    text: "Before. A heading Led four people See the talk and the trap",
    bold: ["four"],
    links: [["the talk", "https://example.test/talk"]],
  } as const;
  await expectText(bulletArea(page), expected);
  await expect(bulletArea(page).locator("img, script, h2, [style], [onclick]")).toHaveCount(0);
  await expect(bulletArea(page).locator("p")).toHaveCount(1);
  await saveForm(page);
  await expectText(bulletsOf(page).getByRole("paragraph"), expected);
  expect(await page.evaluate(() => "pasteRan" in window)).toBe(false);

  await expectStoredBullet(page, expected);
});

test("texts that look like code come back as they were typed", async ({ page }) => {
  const typed = [
    "<b>Not bold</b> <script>alert(1)</script> &amp;",
    "**Not bold** [no link](https://example.test) # no heading",
    "{{name}} $t(page.title) {{- count }}",
    "“Quoted” \"text\" 'too' \\n",
    "🚀 👩‍💻 went from ½ to 2×",
    "הובלתי צוות של ארבעה — قدت فريقًا",
  ];
  const texts = bulletsOf(page).getByRole("paragraph");
  await openFilledLibrary(page, jobWithRole);

  for (const text of typed) {
    await addBullet(page, title, text);
  }

  const expectTyped = async (): Promise<void> => {
    await expect.poll(() => texts.allTextContents()).toEqual(typed);
    await expect(bulletsOf(page).locator("strong, a")).toHaveCount(0);
  };
  await expectTyped();
  await page.reload();
  await expectTyped();
  for (const index of typed.keys()) {
    await itemNamed(page, `Bullet ${String(index + 1)}`)
      .button(libraryTexts.edit)
      .press("Enter");
    await expectFocusOn(page, bulletField.area);
    await expectText(bulletArea(page), { text: typed[index] ?? "", bold: [], links: [] });
  }
});

test("Tab leaves the text, and the open editor writes no style into the page", async ({ page }) => {
  await openFirstBullet(page);
  await page.keyboard.type("Led a team");

  await tabThrough(page, [{ landmark: "main", role: "button", name: libraryTexts.save }]);
  await page.keyboard.press("Shift+Tab");

  await expectFocusOn(page, bulletField.area);
  await expectText(bulletArea(page), { text: "Led a team", bold: [], links: [] });
  await expect(page.locator("style[data-tiptap-style]")).toHaveCount(0);
  await expect(page.locator("style")).toHaveCount(0);
  await expect(bulletArea(page).locator("xpath=descendant-or-self::*[@style]")).toHaveCount(0);
});

/**
 * Holds the answers of the server to every change of a bullet. The change itself goes to the server at once.
 *
 * @param page - The page of the test.
 * @returns The function that lets the held answers through, and every later one.
 */
const holdBulletAnswers = async (page: Page): Promise<() => void> => {
  let letThrough = (): void => undefined;
  const held = new Promise<void>((resolve) => {
    letThrough = resolve;
  });
  await page.route(/\/api\/library\/.*bullets/, async (route) => {
    const response = await route.fetch();
    await held;
    await route.fulfill({ response });
  });

  return () => {
    letThrough();
  };
};

/**
 * Presses Enter in the open form, types on while the server answers, and lets the answer through.
 *
 * @param page - The page of the test, with focus in the area.
 * @param later - What is typed after Enter.
 */
const typeDuringSave = async (page: Page, later: string): Promise<void> => {
  const message = page.getByRole("main").getByRole("form").getByRole("status");
  const letThrough = await holdBulletAnswers(page);
  await page.keyboard.press("Enter");
  await expect(message).toHaveText(libraryTexts.saving);
  await page.keyboard.type(later);

  letThrough();

  await expect(message).toHaveText(libraryTexts.changedSince);
};

test("words typed while a new bullet is saved stay, and the next save keeps them in the same bullet", async ({
  page,
}) => {
  await openFirstBullet(page);
  await page.keyboard.type("Led a team");

  await typeDuringSave(page, " of four");
  await expectFocusOn(page, bulletField.area);
  await page.keyboard.type(" people");
  await expect(bulletArea(page)).toHaveText("Led a team of four people");
  await saveForm(page);

  await expectStoredBullet(page, { text: "Led a team of four people", bold: [], links: [] });
});

test('"Cancel" after words typed during a save drops only those words', async ({ page }) => {
  await openFirstBullet(page);
  await page.keyboard.type("Led a team");
  await saveForm(page);
  await itemNamed(page, "Bullet 1").button(libraryTexts.edit).press("Enter");
  await expectFocusOn(page, bulletField.area);
  await page.keyboard.type(" of four");

  await typeDuringSave(page, " and more");
  await page.getByRole("button", { name: libraryTexts.cancel, exact: true }).press("Enter");

  await expectStoredBullet(page, { text: "Led a team of four", bold: [], links: [] });
});
