import type { Page } from "@playwright/test";
import { tabReachesLinks } from "./account.ts";
import { expect, test } from "./fixtures.ts";

const english = {
  code: "en",
  selectName: "Language",
  title: "One library, many resumes",
  ready: "The service is ready.",
} as const;

const spanish = {
  code: "es",
  selectName: "Idioma",
  title: "Una biblioteca, muchos currículums",
  ready: "El servicio está listo.",
} as const;

const savedLanguageKey = "resume-constructor.language";

/**
 * Sees that the open page shows one language: the screen title, the ready text of the status line, the label of the
 * language select with its chosen value, and the `lang` attribute of the page.
 *
 * @param page - The open page.
 * @param language - The texts and the code of the expected language.
 */
const expectLanguage = async (page: Page, language: typeof english | typeof spanish): Promise<void> => {
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(language.title);
  await expect(page.getByRole("status")).toHaveText(language.ready);
  await expect(page.getByRole("combobox", { name: language.selectName, exact: true })).toHaveValue(language.code);
  await expect(page.locator("html")).toHaveAttribute("lang", language.code);
};

const savedLanguage = (page: Page): Promise<string | null> =>
  page.evaluate((key) => window.localStorage.getItem(key), savedLanguageKey);

test("choosing Español changes the texts at once, a reload keeps Spanish and English comes back", async ({ page }) => {
  await page.goto("/");
  await expectLanguage(page, english);
  const address = page.url();
  const pageLoad = await page.evaluate(() => performance.timeOrigin);

  await page.getByRole("combobox", { name: english.selectName, exact: true }).selectOption({ label: "Español" });

  await expectLanguage(page, spanish);
  expect(page.url()).toBe(address);
  expect(await page.evaluate(() => performance.timeOrigin)).toBe(pageLoad);

  await page.reload();

  await expectLanguage(page, spanish);
  expect(page.url()).toBe(address);
  expect(await page.evaluate(() => performance.timeOrigin)).not.toBe(pageLoad);

  await page.getByRole("combobox", { name: spanish.selectName, exact: true }).selectOption({ label: "English" });

  await expectLanguage(page, english);
  expect(page.url()).toBe(address);
});

test("the keyboard reaches the language select after the header's links and an arrow key changes the language", async ({
  page,
}) => {
  const reachesLinks = await tabReachesLinks(page);
  await page.goto("/");
  await expectLanguage(page, english);
  const header = page.getByRole("banner");
  const headerLinks = ["Resume Constructor", "Sign in", "Sign up"].map((name) =>
    header.getByRole("link", { name, exact: true }),
  );
  await expect(header.getByRole("navigation").getByRole("link")).toHaveCount(2);
  const pageLoad = await page.evaluate(() => performance.timeOrigin);

  for (const link of reachesLinks ? headerLinks : []) {
    await page.keyboard.press("Tab");

    await expect(link).toBeFocused();
  }
  await page.keyboard.press("Tab");

  await expect(page.getByRole("combobox", { name: english.selectName, exact: true })).toBeFocused();

  await page.keyboard.press("ArrowDown");

  await expectLanguage(page, spanish);
  await expect(page.getByRole("combobox", { name: spanish.selectName, exact: true })).toBeFocused();
  expect(await savedLanguage(page)).toBe(spanish.code);

  await page.keyboard.press("ArrowUp");

  await expectLanguage(page, english);
  expect(await savedLanguage(page)).toBe(english.code);
  expect(await page.evaluate(() => performance.timeOrigin)).toBe(pageLoad);
});

test.describe("a browser whose language list starts with Spanish", () => {
  test.use({ locale: "es-MX" });

  test("a first visit with no saved choice shows the screen in Spanish", async ({ page }) => {
    await page.goto("/");

    await expectLanguage(page, spanish);
    expect(await savedLanguage(page)).toBeNull();
  });
});
