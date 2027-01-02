import type { Locator, Page } from "@playwright/test";
import { isolatedName } from "../src/shared/i18n/isolated-name.ts";
import { expectFocusOn } from "./account.ts";
import type { FocusStop } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import {
  deleteItem,
  inMain,
  itemNamed,
  libraryTexts,
  linkLastWords,
  openItem,
  openNewLibrary,
  partOf,
  pressCommand,
  saveForm,
  selectBack,
} from "./library.ts";

/**
 * A link as the page shows it: its words, its address, and what keeps the page it opens away from this one.
 */
const shownLink = (text: string, address: string) => [text, address, "_blank", "noopener noreferrer"];

/**
 * What an item of a section shows.
 */
interface ShownItem {
  /** Its name as its buttons say it. */
  readonly name: string;

  /** Its lines, from the name on. */
  readonly lines: readonly string[];

  /** Its bold words; none when absent. */
  readonly bold?: readonly string[];

  /** Its links, from {@link shownLink}; none when absent. */
  readonly links?: readonly (readonly string[])[];
}

/**
 * An item together with how it is typed into the open form. The typing ends in a field whose Enter saves the form.
 */
interface TypedItem extends ShownItem {
  readonly type: (page: Page) => Promise<void>;
}

/**
 * A section whose list stands on the page itself, with what the one journey over all of them types and reads.
 */
interface FlatSection {
  /** Its heading. */
  readonly heading: string;

  /** What it says while it is empty. */
  readonly empty: string;

  /** The text of its add button. */
  readonly add: string;

  /** The text of the red button of a delete. */
  readonly confirm: string;

  /** The field that has focus when a form opens. */
  readonly first: FocusStop;

  /** Two new items. */
  readonly added: readonly [TypedItem, TypedItem];

  /** The first item after its edit. */
  readonly edited: TypedItem;
}

const fieldOf = (page: Page, label: string): Locator => page.getByLabel(label, { exact: true });

const fill =
  (label: string, value: string) =>
  (page: Page): Promise<void> =>
    fieldOf(page, label).fill(value);

/**
 * Writes at the end of a formatted text with the keyboard.
 */
const write =
  (label: string, text: string) =>
  async (page: Page): Promise<void> => {
    await page.getByRole("textbox", { name: label, exact: true }).focus();
    await expectFocusOn(page, inMain("textbox", label));
    await page.keyboard.press("End");
    await page.keyboard.type(text);
  };

/**
 * Does several steps of typing one after the other.
 */
const inTurn =
  (...steps: readonly ((page: Page) => Promise<unknown>)[]) =>
  async (page: Page): Promise<void> => {
    for (const step of steps) {
      await step(page);
    }
  };

const choose =
  (label: string, text: string) =>
  (page: Page): Promise<unknown> =>
    fieldOf(page, label).selectOption({ label: text });

const tick =
  (label: string) =>
  (page: Page): Promise<void> =>
    page.getByRole("checkbox", { name: label, exact: true }).press("Space");

/**
 * Fills the month and the year of a date that stands under a line of its own.
 */
const fillDate =
  (line: string, month: string, year: string) =>
  async (page: Page): Promise<void> => {
    const date = page.getByRole("group", { name: line, exact: true });
    await date.getByLabel("Month", { exact: true }).selectOption({ label: month });
    await date.getByLabel("Year", { exact: true }).fill(year);
  };

const [summaryText, details, description] = [
  "Text of the summary",
  "Details, such as a grade or a thesis (optional)",
  "Description (optional)",
] as const;

const summaries: FlatSection = {
  heading: libraryTexts.summaries,
  empty: libraryTexts.noSummaries,
  add: libraryTexts.addSummary,
  confirm: "Delete the summary",
  first: inMain("textbox", summaryText),
  added: [
    {
      name: "Backend roles",
      lines: ["Backend roles", "Builds quiet systems, see the talk"],
      bold: ["quiet"],
      links: [shownLink("the talk", "https://example.test/talk")],
      type: inTurn(
        write(summaryText, "Builds quiet systems, see the talk"),
        (page) => selectBack(page, " systems, see the talk".length, "quiet".length),
        (page) => pressCommand(page, "b"),
        (page) => linkLastWords(page, "the talk", "example.test/talk"),
        fill("Label (optional)", "Backend roles"),
      ),
    },
    {
      name: "Керівниця команди",
      lines: ["Керівниця команди", "Веде невеликі команди 🚀"],
      type: inTurn(write(summaryText, "Веде невеликі команди 🚀"), fill("Label (optional)", "Керівниця команди")),
    },
  ],
  edited: {
    name: "Platform roles",
    lines: ["Platform roles", "Builds quiet systems, see the talk"],
    bold: ["quiet"],
    links: [shownLink("the talk", "https://example.test/talk")],
    type: fill("Label (optional)", "Platform roles"),
  },
};

const education: FlatSection = {
  heading: libraryTexts.education,
  empty: libraryTexts.noEducation,
  add: libraryTexts.addEducation,
  confirm: "Delete the education entry",
  first: inMain("textbox", "Qualification"),
  added: [
    {
      name: "BSc in Physics",
      lines: ["BSc in Physics", "Example University", "September 2015 – June 2018", "Lisbon", "Grade 17 of 20"],
      type: inTurn(
        fill("Qualification", "BSc in Physics"),
        fill("Institution", "Example University"),
        fill("Location (optional)", "Lisbon"),
        choose("Start month", "September"),
        fill("Start year", "2015"),
        choose("End month", "June"),
        fill("End year", "2018"),
        write(details, "Grade 17 of 20"),
      ),
    },
    {
      name: "MSc in Statistics",
      lines: ["MSc in Statistics", "Sample Institute", "2019 – present"],
      type: inTurn(
        fill("Qualification", "MSc in Statistics"),
        fill("Start year", "2019"),
        tick("I study here now"),
        fill("Institution", "Sample Institute"),
      ),
    },
  ],
  edited: {
    name: "BSc in Applied Physics",
    lines: [
      "BSc in Applied Physics",
      "Example University",
      "September 2015 – June 2018",
      "Grade 17 of 20, with a thesis",
    ],
    type: inTurn(
      fill("Qualification", "BSc in Applied Physics"),
      fill("Location (optional)", ""),
      write(details, ", with a thesis"),
    ),
  },
};

const languages: FlatSection = {
  heading: libraryTexts.languages,
  empty: libraryTexts.noLanguages,
  add: libraryTexts.addLanguage,
  confirm: "Delete the language",
  first: inMain("textbox", "Name of the language"),
  added: [
    {
      name: "Portuguese",
      lines: ["Portuguese", "Intermediate (B1)"],
      type: inTurn(choose("Level", "Intermediate (B1)"), fill("Name of the language", "Portuguese")),
    },
    {
      name: "Українська",
      lines: ["Українська", "Native"],
      type: inTurn(choose("Level", "Native"), fill("Name of the language", "Українська")),
    },
  ],
  edited: {
    name: "European Portuguese",
    lines: ["European Portuguese", "Advanced (C1)"],
    type: inTurn(choose("Level", "Advanced (C1)"), fill("Name of the language", "European Portuguese")),
  },
};

const plannerLink = "https://planner.example.test/about";

const projects: FlatSection = {
  heading: libraryTexts.projects,
  empty: libraryTexts.noProjects,
  add: libraryTexts.addProject,
  confirm: "Delete the project",
  first: inMain("textbox", "Name of the project"),
  added: [
    {
      name: "Route planner",
      lines: ["Route planner", "March 2022 – 2023", plannerLink, "Plans quiet routes, see the map"],
      links: [shownLink(plannerLink, plannerLink), shownLink("the map", "https://example.test/map")],
      type: inTurn(
        fill("Name of the project", "Route planner"),
        fill("Link address (optional)", "planner.example.test/about"),
        choose("Start month", "March"),
        fill("Start year", "2022"),
        fill("End year", "2023"),
        write(description, "Plans quiet routes, see the map"),
        (page) => linkLastWords(page, "the map", "example.test/map"),
      ),
    },
    { name: "Seed library", lines: ["Seed library"], type: fill("Name of the project", "Seed library") },
  ],
  edited: {
    name: "Night route planner",
    lines: ["Night route planner", "March 2022 – present", plannerLink, "Plans quiet routes, see the map"],
    links: [shownLink(plannerLink, plannerLink), shownLink("the map", "https://example.test/map")],
    type: inTurn(tick("I still work on it"), fill("Name of the project", "Night route planner")),
  },
};

const certificateLink = "https://certificates.example.test/1234";

const certifications: FlatSection = {
  heading: libraryTexts.certifications,
  empty: libraryTexts.noCertifications,
  add: libraryTexts.addCertification,
  confirm: "Delete the certification",
  first: inMain("textbox", "Name of the certification"),
  added: [
    {
      name: "First aid",
      lines: ["First aid", "Example Institute", "Issued March 2024", "Valid until 2027", certificateLink],
      links: [shownLink(certificateLink, certificateLink)],
      type: inTurn(
        fill("Name of the certification", "First aid"),
        fill("Issued by (optional)", "Example Institute"),
        fillDate("Issue date (optional)", "March", "2024"),
        fillDate("Expiry date (optional)", "No month", "2027"),
        fill("Link address (optional)", "certificates.example.test/1234"),
      ),
    },
    {
      name: "Forklift license",
      lines: ["Forklift license"],
      type: fill("Name of the certification", "Forklift license"),
    },
  ],
  edited: {
    name: "First aid at work",
    lines: ["First aid at work", "Issued March 2024", "Valid until April 2028", certificateLink],
    links: [shownLink(certificateLink, certificateLink)],
    type: inTurn(
      fillDate("Expiry date (optional)", "April", "2028"),
      fill("Issued by (optional)", ""),
      fill("Name of the certification", "First aid at work"),
    ),
  },
};

/**
 * Sees that a section shows these items and no other one, in this order, also after the page was loaded anew.
 *
 * @param page - The page of the test.
 * @param section - The section.
 * @param items - The items.
 */
const expectStored = async (page: Page, section: FlatSection, items: readonly ShownItem[]): Promise<void> => {
  const part = partOf(page, section.heading);
  const readItems = () =>
    part.getByRole("listitem").evaluateAll((elements) =>
      elements.map((element) => ({
        lines: [...element.querySelectorAll("h3, p")].map(({ textContent }) => textContent),
        bold: [...element.querySelectorAll("strong")].map(({ textContent }) => textContent),
        links: [...element.querySelectorAll("a")].map((link) => [
          link.textContent,
          link.getAttribute("href"),
          link.target,
          link.rel,
        ]),
      })),
    );
  const expected = items.map(({ lines, bold = [], links = [] }) => ({ lines, bold, links }));
  const expectShown = async (): Promise<void> => {
    await expect.poll(readItems, `the items of "${section.heading}"`).toEqual(expected);
    await expect(part.getByText(section.empty, { exact: true })).toHaveCount(items.length === 0 ? 1 : 0);
  };

  await expectShown();
  await page.reload();
  await expect(part).toBeVisible();
  await expectShown();
};

/**
 * Adds an item with its form, from the add button to Enter. It ends when the add button has focus again.
 *
 * @param page - The page of the test.
 * @param section - The section.
 * @param item - The item.
 */
const addItem = async (page: Page, { add, first }: FlatSection, item: TypedItem): Promise<void> => {
  await page.getByRole("button", { name: add, exact: true }).press("Enter");
  await expectFocusOn(page, first);
  await item.type(page);
  await saveForm(page);

  await expectFocusOn(page, inMain("button", add));
};

for (const section of [summaries, education, languages, projects, certifications]) {
  test(`${section.heading}: two are added, one is edited, moved and deleted, each read after a reload`, async ({
    page,
  }) => {
    const {
      added: [one, other],
      edited,
      first,
      heading,
      confirm,
    } = section;
    await openNewLibrary(page);
    await expect(partOf(page, heading).getByText(section.empty, { exact: true })).toBeVisible();

    await addItem(page, section, one);
    await addItem(page, section, other);
    await expectStored(page, section, [one, other]);

    await openItem(page, one.name, first);
    await edited.type(page);
    await saveForm(page);
    await expectFocusOn(page, inMain("button", `${libraryTexts.edit} ${edited.name}`));
    await itemNamed(page, edited.name).button(libraryTexts.moveDown).press("Enter");
    await expect(page.getByRole("status").filter({ hasText: `${isolatedName(edited.name)}: now 2 of 2.` })).toHaveCount(
      1,
    );
    await expectFocusOn(page, inMain("button", `${libraryTexts.moveDown} ${edited.name}`));
    await expectStored(page, section, [other, edited]);

    await deleteItem(page, other.name, confirm);
    await expectFocusOn(page, inMain("heading", heading));
    await expectStored(page, section, [edited]);
    await deleteItem(page, edited.name, confirm);
    await expectStored(page, section, []);
  });
}
