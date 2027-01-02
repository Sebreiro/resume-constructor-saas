import type { Page } from "@playwright/test";
import { libraryLimits } from "../src/features/library/library-limits.ts";
import { expectFocusOn } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { openFilledLibrary } from "./library-content.ts";
import type { LibraryContent } from "./library-content.ts";
import {
  bulletArea,
  bulletField,
  itemNamed,
  libraryTexts,
  openLibrary,
  partOf,
  saveForm,
  sectionNames,
} from "./library.ts";

/**
 * The narrow window of the design contract: 320 px wide.
 */
const narrowWindow = { width: 320, height: 640 } as const;

/**
 * Gives a text of an exact length with no place where a line may end by itself, which is the hardest text to fit.
 *
 * @param start - The first letters, so two texts differ.
 * @param length - The length.
 * @returns The text.
 */
const unbroken = (start: string, length: number): string => start.padEnd(length, "W");

const company = unbroken("Company", libraryLimits.name);

const title = unbroken("Title", libraryLimits.name);

const earlierTitle = unbroken("Earlier", libraryLimits.name);

const link = unbroken("https://example.test/", libraryLimits.link);

const label = unbroken("Label", libraryLimits.name);

const bulletStart = unbroken("Bullet", 1000);

const bulletLink = unbroken("Link", libraryLimits.bulletText - bulletStart.length);

/**
 * The longest formatted text, bold at first and a link at the end.
 */
const longestRuns = [
  { text: bulletStart, bold: true },
  { text: bulletLink, bold: false, link },
];

/**
 * The longest name of an item of each section below the work experience, by which its buttons are found.
 */
const names = {
  summary: unbroken("Summary", libraryLimits.name),
  education: unbroken("Studies", libraryLimits.name),
  skillGroup: unbroken("Group", libraryLimits.name),
  skill: unbroken("Skill", libraryLimits.name),
  language: unbroken("Language", libraryLimits.name),
  project: unbroken("Project", libraryLimits.name),
  certification: unbroken("Certificate", libraryLimits.name),
  ownSection: unbroken("Section", libraryLimits.name),
  ownItem: unbroken("Item", libraryLimits.name),
} as const;

/**
 * The longest range of dates in both languages.
 */
const longestDates = { start: "2019-09", end: "2021-09" } as const;

/**
 * A library whose every text is as long as the app lets it be. Each list whose items can be moved has a second item, so
 * an action row has all of its buttons.
 */
const longestLibrary = {
  profile: {
    fullName: unbroken("Name", libraryLimits.name),
    location: unbroken("Place", libraryLimits.name),
  },
  contacts: [
    { type: "Phone", value: "1".repeat(libraryLimits.phone) },
    { type: "Other", label, value: link },
  ],
  jobs: [
    {
      company,
      description: unbroken("About", libraryLimits.description),
      roles: [
        {
          title,
          start: "2019-09",
          end: "2021-09",
          location: unbroken("Town", libraryLimits.name),
          bullets: [longestRuns, [{ text: "Short", bold: false }]],
        },
        { title: earlierTitle, start: "2018" },
      ],
    },
  ],
  summaries: [{ label: names.summary, runs: longestRuns }, { runs: [{ text: "Short", bold: false }] }],
  education: [
    {
      qualification: names.education,
      institution: unbroken("School", libraryLimits.name),
      location: unbroken("Town", libraryLimits.name),
      ...longestDates,
      runs: longestRuns,
    },
    { qualification: "Short", institution: "Short" },
  ],
  skillGroups: [{ name: names.skillGroup, skills: [names.skill, "Drawing"] }, { name: "Databases" }],
  languages: [
    { name: names.language, level: "B2" },
    { name: "Ukrainian", level: "Native" },
  ],
  projects: [{ name: names.project, link, ...longestDates, runs: longestRuns }, { name: "Seed library" }],
  certifications: [
    {
      name: names.certification,
      issuer: unbroken("Issuer", libraryLimits.name),
      issued: longestDates.start,
      expires: longestDates.end,
      link,
    },
    { name: "First aid" },
  ],
  ownSections: [
    {
      title: names.ownSection,
      items: [
        {
          title: names.ownItem,
          subtitle: unbroken("Place", libraryLimits.name),
          ...longestDates,
          runs: longestRuns,
        },
        { title: "Festival" },
      ],
    },
    { title: "Awards" },
  ],
} satisfies LibraryContent;

/**
 * Reads what does not fit the window: the width of the page when it scrolls sideways, every element that stands
 * outside the window on a side, and every button whose label takes more than one line.
 *
 * @param page - The page of the test.
 * @returns A line for each thing that does not fit.
 */
const readMisfits = (page: Page): Promise<readonly string[]> =>
  page.evaluate(() => {
    const { clientWidth, scrollWidth } = document.documentElement;
    const nameOf = (element: Element): string =>
      `${element.tagName.toLowerCase()} "${element.textContent.trim().slice(0, 30)}"`;
    const isOutside = (element: Element): boolean => {
      const { left, right, width } = element.getBoundingClientRect();
      return width > 1 && (left < -0.5 || right > clientWidth + 0.5);
    };
    const hasOneLine = (button: Element): boolean => {
      const range = document.createRange();
      range.selectNodeContents(button);
      const lines = [...range.getClientRects()].filter(({ width }) => width > 0);
      const top = Math.min(...lines.map((line) => line.top));
      const bottom = Math.max(...lines.map((line) => line.bottom));
      return lines.length > 0 && bottom - top < 1.5 * Math.min(...lines.map(({ height }) => height));
    };
    return [
      ...(scrollWidth > clientWidth ? [`the page is ${String(scrollWidth)} px wide`] : []),
      ...[...document.querySelectorAll("body *")]
        .filter(isOutside)
        .map((element) => `${nameOf(element)} is outside the window`),
      ...[...document.querySelectorAll("button")]
        .filter((button) => !hasOneLine(button))
        .map((button) => `the label of ${nameOf(button)} takes more than one line`),
    ];
  });

/**
 * Sees that one state of the page fits the narrow window in English and in Spanish. The language is chosen with the
 * select while the state is on the page, so the state also stays through the change, and it is English again at the
 * end.
 *
 * @param page - The page of the test, in English and in the state to look at.
 * @param state - The name of the state, for the message of a failure.
 * @param spanish - A text the state shows in Spanish.
 */
const expectFits = async (page: Page, state: string, spanish: string): Promise<void> => {
  const html = page.locator("html");
  const languages = page.getByRole("banner").getByRole("combobox");

  expect(await readMisfits(page), `${state}, in English`).toEqual([]);
  await languages.selectOption({ label: "Español" });
  await expect(html).toHaveAttribute("lang", "es");
  await expect(page.getByRole("main").getByText(spanish, { exact: true }).first()).toBeVisible();
  expect(await readMisfits(page), `${state}, in Spanish`).toEqual([]);
  await languages.selectOption({ label: "English" });
  await expect(html).toHaveAttribute("lang", "en");
};

/**
 * Sees that the nine links to the sections stand in several rows. That none of them stands outside the window is a part
 * of {@link expectFits}.
 */
const expectLinksWrap = async (page: Page): Promise<void> => {
  const links = page.getByRole("navigation", { name: "Sections of your library", exact: true }).getByRole("link");
  await expect(links).toHaveCount(sectionNames.length);
  const rows = await links.evaluateAll((all) => new Set(all.map((each) => each.getBoundingClientRect().top)).size);
  expect(rows, "the rows of links to the sections").toBeGreaterThan(1);
};

const pressCancel = (page: Page): Promise<void> =>
  page.getByRole("button", { name: libraryTexts.cancel, exact: true }).press("Enter");

test("every state of a library with the longest texts fits a window of 320 px in both languages", async ({
  page,
  context,
}) => {
  await openFilledLibrary(page, longestLibrary);
  await page.setViewportSize(narrowWindow);
  await expectFits(page, "the library at rest", "Experiencia laboral");
  await expectLinksWrap(page);

  for (const { item, spanish } of [
    { item: "Profile", spanish: "Nombre completo" },
    { item: `${label} ${link}`, spanish: "Dirección del enlace" },
    { item: company, spanish: "Descripción en una línea (opcional)" },
    { item: title, spanish: "Trabajo aquí actualmente" },
  ]) {
    await itemNamed(page, item).button(libraryTexts.edit).press("Enter");
    await expect(page.getByRole("main").getByRole("form")).toBeVisible();
    await expectFits(page, `the form of ${item.slice(0, 20)}`, spanish);
    await pressCancel(page);
  }

  await page.getByRole("button", { name: libraryTexts.addJob, exact: true }).press("Enter");
  await page.getByRole("button", { name: libraryTexts.save, exact: true }).press("Enter");
  await expect(page.getByText("Enter the company.", { exact: true })).toBeVisible();
  await expectFits(page, "the form of a new job with an error at every field", "Escribe la empresa.");
  await pressCancel(page);

  await itemNamed(page, "Bullet 1").button(libraryTexts.edit).press("Enter");
  await expectFocusOn(page, bulletField.area);
  await expect(bulletArea(page)).toHaveText(`${bulletStart}${bulletLink}`);
  await expectFits(page, "the form of a bullet", "Negrita");
  await bulletArea(page).press("End");
  await page.getByRole("button", { name: bulletField.link.name, exact: true }).press("Enter");
  await expect(page.getByLabel("Link address", { exact: true })).toHaveValue(link);
  await expectFits(page, "the link part of a bullet", "Quitar el enlace");
  await pressCancel(page);

  for (const { item, confirm, spanish } of [
    { item: company, confirm: "Delete the job", spanish: "Eliminar el empleo" },
    { item: title, confirm: "Delete the role", spanish: "Eliminar el puesto" },
    { item: `${label} ${link}`, confirm: "Delete the contact", spanish: "Eliminar el contacto" },
    { item: "Bullet 1", confirm: "Delete the bullet", spanish: "Eliminar la viñeta" },
  ]) {
    await itemNamed(page, item).button(libraryTexts.delete).press("Enter");
    await expect(page.getByRole("button", { name: confirm, exact: true })).toBeVisible();
    await expectFits(page, `the question "${confirm}"`, spanish);
    await page.getByRole("button", { name: "Keep it", exact: true }).press("Enter");
  }

  await itemNamed(page, "Bullet 1").button(libraryTexts.edit).press("Enter");
  await expectFocusOn(page, bulletField.area);
  await page.keyboard.press("Backspace");
  const otherPage = await context.newPage();
  await openLibrary(otherPage);
  await itemNamed(otherPage, "Bullet 1").button(libraryTexts.edit).press("Enter");
  await expectFocusOn(otherPage, bulletField.area);
  await otherPage.keyboard.press("Backspace");
  await otherPage.keyboard.press("Backspace");
  await saveForm(otherPage);
  await page.keyboard.press("Enter");
  await expect(page.getByRole("button", { name: libraryTexts.saveMine, exact: true })).toBeVisible();
  await expect(partOf(page, libraryTexts.work).getByRole("form").getByRole("alert")).toBeVisible();
  await expectFits(page, "a bullet that was changed in another tab", "Guardar lo mío");
});

/**
 * The states of an item of each section below the work experience: a text of its form in Spanish, the button that adds
 * one with the last message of its empty form in both languages, and the red button of its delete in both languages.
 */
const newKinds = [
  {
    item: names.summary,
    field: "Texto del resumen",
    add: libraryTexts.addSummary,
    error: ["Enter the text of the summary.", "Escribe el texto del resumen."],
    confirm: ["Delete the summary", "Eliminar el resumen"],
  },
  {
    item: names.education,
    field: "Detalles, como una nota o una tesis (opcional)",
    add: libraryTexts.addEducation,
    error: ["Enter the institution.", "Escribe la institución."],
    confirm: ["Delete the education entry", "Eliminar la formación"],
  },
  {
    item: names.skillGroup,
    field: "Nombre del grupo",
    add: libraryTexts.addSkillGroup,
    error: ["Enter the name of the group.", "Escribe el nombre del grupo."],
    confirm: ["Delete the group", "Eliminar el grupo"],
  },
  {
    item: names.skill,
    field: "Habilidad",
    add: `${libraryTexts.addSkill} ${names.skillGroup}`,
    error: ["Enter the skill.", "Escribe la habilidad."],
    confirm: ["Delete the skill", "Eliminar la habilidad"],
  },
  {
    item: names.language,
    field: "Nombre del idioma",
    add: libraryTexts.addLanguage,
    error: ["Choose a level.", "Elige un nivel."],
    confirm: ["Delete the language", "Eliminar el idioma"],
  },
  {
    item: names.project,
    field: "Sigo trabajando en él",
    add: libraryTexts.addProject,
    error: ["Enter the name of the project.", "Escribe el nombre del proyecto."],
    confirm: ["Delete the project", "Eliminar el proyecto"],
  },
  {
    item: names.certification,
    field: "Fecha de caducidad (opcional)",
    add: libraryTexts.addCertification,
    error: ["Enter the name of the certification.", "Escribe el nombre de la certificación."],
    confirm: ["Delete the certification", "Eliminar la certificación"],
  },
  {
    item: names.ownSection,
    field: "Título de la sección",
    add: libraryTexts.addOwnSection,
    error: ["Enter the title of the section.", "Escribe el título de la sección."],
    confirm: ["Delete the section", "Eliminar la sección"],
  },
  {
    item: names.ownItem,
    field: "Organización o lugar (opcional)",
    add: `${libraryTexts.addOwnItem} ${names.ownSection}`,
    error: ["Enter the title.", "Escribe el título."],
    confirm: ["Delete the item", "Eliminar el elemento"],
  },
] as const;

const openNewKinds = async (page: Page): Promise<void> => {
  await openFilledLibrary(page, longestLibrary);
  await page.setViewportSize(narrowWindow);
};

test("the form of each new kind fits 320 px with the longest texts and with an error", async ({ page }) => {
  const form = page.getByRole("main").getByRole("form");
  await openNewKinds(page);

  for (const { item, field, add, error } of newKinds) {
    await itemNamed(page, item).button(libraryTexts.edit).press("Enter");
    await expect(form).toBeVisible();
    await expectFits(page, `the form of ${item.slice(0, 12)}`, field);
    await pressCancel(page);

    await page.getByRole("button", { name: add, exact: true }).press("Enter");
    await form.getByRole("button", { name: libraryTexts.save, exact: true }).press("Enter");
    await expect(form.getByText(error[0], { exact: true })).toBeVisible();
    await expectFits(page, `the empty form behind "${add.slice(0, 30)}"`, error[1]);
    await pressCancel(page);
  }
});

test("the question before each new kind is deleted fits 320 px with the longest name", async ({ page }) => {
  await openNewKinds(page);

  for (const { item, confirm } of newKinds) {
    await itemNamed(page, item).button(libraryTexts.delete).press("Enter");
    await expect(page.getByRole("button", { name: confirm[0], exact: true })).toBeVisible();
    await expectFits(page, `the question "${confirm[0]}"`, confirm[1]);
    await page.getByRole("button", { name: "Keep it", exact: true }).press("Enter");
  }
});

/**
 * The window of a phone, in which one long bullet is higher than the window.
 */
const phoneWindow = { width: 375, height: 667 } as const;

const longText = "Built and tested a list of things with many people. "
  .repeat(40)
  .slice(0, libraryLimits.bulletText - 1);

/**
 * Tells whether the whole height of the text cursor is in the window.
 *
 * @param page - The page of the test, with keyboard focus in the text of a bullet.
 * @returns Whether a person sees the cursor.
 */
const isCursorInWindow = (page: Page): Promise<boolean> =>
  page.evaluate(() => {
    const cursor = document.getSelection()?.getRangeAt(0).getClientRects()[0];
    return cursor !== undefined && cursor.top >= 0 && cursor.bottom <= window.innerHeight;
  });

test("a phone shows the cursor of a long bullet, the message of a far press, and the heading after a delete", async ({
  page,
}) => {
  const bullets = Array.from({ length: 4 }, () => [{ text: `${longText}.`, bold: false }]);
  await openFilledLibrary(page, {
    jobs: [{ company: "Example Works", roles: [{ title: "Engineer", start: "2020", bullets }] }],
  });
  await page.setViewportSize(phoneWindow);
  const main = page.getByRole("main");

  await itemNamed(page, "Bullet 2").button(libraryTexts.edit).press("Enter");
  await expectFocusOn(page, bulletField.area);
  await expect.poll(() => isCursorInWindow(page), "the cursor is in the window").toBe(true);
  await page.keyboard.type("!");
  await expect(bulletArea(page)).toHaveText(`${longText}.!`);
  await pressCancel(page);

  await page.getByRole("button", { name: libraryTexts.addContact, exact: true }).press("Enter");
  await page.getByLabel("E-mail address", { exact: true }).fill("ana@example.test");
  await page.getByRole("button", { name: libraryTexts.addJob, exact: true }).click();
  await expect(main.getByRole("alert")).toHaveText(libraryTexts.finishFirst);
  await expectFocusOn(page, { landmark: "main", role: "button", name: libraryTexts.save });
  await expect(main.getByRole("alert")).toBeInViewport({ ratio: 1 });
  await expect(page.getByRole("button", { name: libraryTexts.save, exact: true })).toBeInViewport({ ratio: 1 });
  await pressCancel(page);

  await itemNamed(page, "Bullet 4").button(libraryTexts.delete).press("Enter");
  await page.getByRole("button", { name: "Delete the bullet", exact: true }).press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "heading", name: "Engineer" });
  await expect(main.getByRole("heading", { name: "Engineer", exact: true })).toBeInViewport({ ratio: 1 });
});
