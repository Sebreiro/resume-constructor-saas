import type { FocusStop } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import type { LibraryContent } from "./library-content.ts";
import { actionsOfOnly, buttonStop, expectSeenFocusOn, startJourney, stopsOfSections } from "./library-journey.ts";
import { inMain, libraryTexts, saveForm } from "./library.ts";

const field = (label: string): FocusStop => inMain("textbox", label);

/**
 * The stops of a formatted text with this label: its two buttons stand before it.
 */
const formatted = (label: string): readonly FocusStop[] => [
  inMain("button", "Bold"),
  inMain("button", "Link"),
  field(label),
];

/**
 * The stops of a start and an end with their check box between them.
 */
const dates = (box: string): readonly FocusStop[] => [
  inMain("combobox", "Start month"),
  field("Start year"),
  inMain("checkbox", box),
  inMain("combobox", "End month"),
  field("End year"),
];

const oneDate: readonly FocusStop[] = [inMain("combobox", "Month"), field("Year")];

const save = inMain("button", libraryTexts.save);

const cancel = inMain("button", libraryTexts.cancel);

/**
 * What the one journey over the forms needs to know of a kind.
 */
interface FormJourney {
  /** The kind, for the name of the test. */
  readonly kind: string;

  /** A library with one item of the kind and what it stands in. */
  readonly content: LibraryContent;

  /** The stops of the page with that library. */
  readonly stops: readonly FocusStop[];

  /** The name of the stored item as its buttons say it. */
  readonly stored: string;

  /** Its name after " II" was typed at the end of its first field. A summary with a label is named by the label. */
  readonly changed: string;

  /** The button that opens the form of a new item. */
  readonly add: FocusStop;

  /** The stops of the form without "Save" and "Cancel", the one with focus first. */
  readonly fields: readonly [first: FocusStop, ...rest: FocusStop[]];

  /** What is typed into the fields the form asks for, by their labels. A select takes its first choice. */
  readonly typed: Readonly<Record<string, string>>;

  /** Where focus goes after the new item is saved: its heading for an item that holds others, else the add button. */
  readonly afterAdd: FocusStop;
}

const group = "Design tools";

const section = "Volunteering";

const addSkill = buttonStop(libraryTexts.addSkill, group);

const addOwnItem = buttonStop(libraryTexts.addOwnItem, section);

const journeys: readonly FormJourney[] = [
  {
    kind: "a summary",
    content: { summaries: [{ label: "Backend roles", runs: [{ text: "Builds quiet systems", bold: false }] }] },
    stops: stopsOfSections({ summaries: actionsOfOnly("Backend roles") }),
    stored: "Backend roles",
    changed: "Backend roles",
    add: inMain("button", libraryTexts.addSummary),
    fields: [field("Text of the summary"), field("Label (optional)")],
    typed: { "Text of the summary": "Leads small teams" },
    afterAdd: inMain("button", libraryTexts.addSummary),
  },
  {
    kind: "an education entry",
    content: { education: [{ qualification: "BSc in Physics", institution: "Example University" }] },
    stops: stopsOfSections({ education: actionsOfOnly("BSc in Physics") }),
    stored: "BSc in Physics",
    changed: "BSc in Physics II",
    add: inMain("button", libraryTexts.addEducation),
    fields: [
      field("Qualification"),
      field("Institution"),
      field("Location (optional)"),
      ...dates("I study here now"),
      ...formatted("Details, such as a grade or a thesis (optional)"),
    ],
    typed: { Qualification: "MSc in Statistics", Institution: "Sample Institute" },
    afterAdd: inMain("button", libraryTexts.addEducation),
  },
  {
    kind: "a group of skills",
    content: { skillGroups: [{ name: group }] },
    stops: stopsOfSections({ skills: [...actionsOfOnly(group), addSkill] }),
    stored: group,
    changed: `${group} II`,
    add: inMain("button", libraryTexts.addSkillGroup),
    fields: [field("Name of the group")],
    typed: { "Name of the group": "Databases" },
    afterAdd: inMain("heading", "Databases"),
  },
  {
    kind: "a skill",
    content: { skillGroups: [{ name: group, skills: ["Drawing"] }] },
    stops: stopsOfSections({ skills: [...actionsOfOnly(group), ...actionsOfOnly("Drawing"), addSkill] }),
    stored: "Drawing",
    changed: "Drawing II",
    add: addSkill,
    fields: [field("Skill")],
    typed: { Skill: "Sketching" },
    afterAdd: addSkill,
  },
  {
    kind: "a language",
    content: { languages: [{ name: "Ukrainian", level: "Native" }] },
    stops: stopsOfSections({ languages: actionsOfOnly("Ukrainian") }),
    stored: "Ukrainian",
    changed: "Ukrainian II",
    add: inMain("button", libraryTexts.addLanguage),
    fields: [field("Name of the language"), inMain("combobox", "Level")],
    typed: { "Name of the language": "Portuguese" },
    afterAdd: inMain("button", libraryTexts.addLanguage),
  },
  {
    kind: "a project",
    content: { projects: [{ name: "Route planner" }] },
    stops: stopsOfSections({ projects: actionsOfOnly("Route planner") }),
    stored: "Route planner",
    changed: "Route planner II",
    add: inMain("button", libraryTexts.addProject),
    fields: [
      field("Name of the project"),
      field("Link address (optional)"),
      ...dates("I still work on it"),
      ...formatted("Description (optional)"),
    ],
    typed: { "Name of the project": "Seed library" },
    afterAdd: inMain("button", libraryTexts.addProject),
  },
  {
    kind: "a certification",
    content: { certifications: [{ name: "First aid" }] },
    stops: stopsOfSections({ certifications: actionsOfOnly("First aid") }),
    stored: "First aid",
    changed: "First aid II",
    add: inMain("button", libraryTexts.addCertification),
    fields: [
      field("Name of the certification"),
      field("Issued by (optional)"),
      ...oneDate,
      ...oneDate,
      field("Link address (optional)"),
    ],
    typed: { "Name of the certification": "Forklift license" },
    afterAdd: inMain("button", libraryTexts.addCertification),
  },
  {
    kind: "a section of the user's own",
    content: { ownSections: [{ title: section }] },
    stops: stopsOfSections({ ownSections: [...actionsOfOnly(section), addOwnItem] }),
    stored: section,
    changed: `${section} II`,
    add: inMain("button", libraryTexts.addOwnSection),
    fields: [field("Title of the section")],
    typed: { "Title of the section": "Awards" },
    afterAdd: inMain("heading", "Awards"),
  },
  {
    kind: "an item of an own section",
    content: { ownSections: [{ title: section, items: [{ title: "Festival" }] }] },
    stops: stopsOfSections({ ownSections: [...actionsOfOnly(section), ...actionsOfOnly("Festival"), addOwnItem] }),
    stored: "Festival",
    changed: "Festival II",
    add: addOwnItem,
    fields: [
      field("Title"),
      field("Organization or place (optional)"),
      ...dates("It is still going on"),
      ...formatted("Description (optional)"),
    ],
    typed: { Title: "Food bank" },
    afterAdd: addOwnItem,
  },
];

for (const { kind, content, stops, stored, changed, add, fields, typed, afterAdd } of journeys) {
  test(`the keyboard opens, walks, saves and closes both forms of ${kind}`, async ({ page }) => {
    const { keyboard } = page;
    const { walkTo, walkOn, walkBack, expectNoPointer } = await startJourney(page, content, stops);
    const [first, ...rest] = fields;
    const edit = buttonStop(libraryTexts.edit, stored);
    const openWith = async (opener: FocusStop): Promise<void> => {
      await expectSeenFocusOn(page, opener);
      await keyboard.press("Enter");
      await expectSeenFocusOn(page, first);
    };

    for (const [opener, before] of [[edit], [add, edit]] as const) {
      await walkTo(opener, before);
      await openWith(opener);
      await walkOn([...rest, save, cancel]);
      await walkBack([save, ...fields.toReversed()]);
      await walkOn([...rest, save, cancel]);
      await keyboard.press("Enter");
      await expectSeenFocusOn(page, opener);
    }

    await openWith(add);
    await keyboard.type(typed[first.name] ?? "");
    for (const stop of rest) {
      await walkOn([stop]);
      if (stop.name === "Level") {
        await keyboard.press("ArrowDown");
      }
      await keyboard.type(typed[stop.name] ?? "");
    }
    await walkOn([save]);
    await saveForm(page);
    await expectSeenFocusOn(page, afterAdd);
    await expect(page.getByRole("main")).toContainText(typed[first.name] ?? "no text was typed");
    await expectNoPointer();
  });

  test(`Enter in the first field saves ${kind}, and focus goes back to its Edit button`, async ({ page }) => {
    const { walkTo, expectNoPointer } = await startJourney(page, content, stops);
    const { keyboard } = page;

    await walkTo(buttonStop(libraryTexts.edit, stored));
    await keyboard.press("Enter");
    await expectSeenFocusOn(page, fields[0]);
    await keyboard.press("End");
    await keyboard.type(" II");
    await saveForm(page);

    await expectSeenFocusOn(page, buttonStop(libraryTexts.edit, changed));
    await expect(page.getByRole("main")).toContainText(" II");
    await expectNoPointer();
  });
}
