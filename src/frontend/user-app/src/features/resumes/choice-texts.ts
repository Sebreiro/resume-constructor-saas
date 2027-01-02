import { useTranslation } from "@/shared/i18n";
import { levelOf, useContactName, useDateTexts, useLevelText } from "@/shared/library-view";
import type {
  ItemChoice,
  ItemKind,
  KindedItem,
  LibraryItems,
  LibraryRun,
  NotShownReason,
  SectionChoice,
} from "@/shared/resume";
import { sectionNames } from "./section-names";

/**
 * The most signs of a text that stand in its beginning.
 */
const longestBeginning = 60;

/**
 * What a choice shows beside its box, and what it is called elsewhere. A line without a value is undefined.
 */
export interface ChoiceLines {
  /** The small line over the name: the kind of a contact, the private label of a summary. */
  readonly above: string | undefined;

  /** The text that makes the item, whole. */
  readonly name: string;

  /** The small line under the name: what tells two items of one name apart. */
  readonly details: string | undefined;

  /** The beginning of the longer text of the item, under everything else. */
  readonly beginning: string | undefined;

  /** What its buttons, the list under it and the announcements call the item. */
  readonly shortName: string;
}

/**
 * What a kind has to say: its name, and the lines and the short name that are not the usual ones.
 */
type LinesOfKind = Pick<ChoiceLines, "name"> & Partial<ChoiceLines>;

/**
 * The functions of the library page that put a stored value into words.
 */
interface ValueWords {
  readonly contactName: ReturnType<typeof useContactName>;
  readonly levelText: ReturnType<typeof useLevelText>;
  readonly dates: ReturnType<typeof useDateTexts>;
}

/**
 * Gives the signs of a text as far as its beginning needs them, so a long text is not taken apart to its end. A sign
 * outside the first plane of Unicode has two units and is never cut in two.
 */
const firstSigns = (text: string): readonly string[] => Array.from(text.slice(0, 2 * (longestBeginning + 1)));

/**
 * Shortens a text to its beginning: its first 60 signs, cut at the last space before their end.
 *
 * @param text - The text.
 * @returns The beginning with "…" after it, or the whole text when it has no more signs than that.
 */
const beginningOf = (text: string): string => {
  const signs = firstSigns(text);
  if (signs.length <= longestBeginning) {
    return text;
  }
  const lastSpace = signs.lastIndexOf(" ", longestBeginning);
  const end = lastSpace > 0 ? lastSpace : longestBeginning;
  return `${signs.slice(0, end).join("").trimEnd()}…`;
};

const plainText = (runs: readonly LibraryRun[] | null | undefined): string =>
  (runs ?? []).map(({ text }) => text).join("");

const beginningOfRuns = (runs: readonly LibraryRun[] | null | undefined): string | undefined => {
  const text = plainText(runs);
  return text === "" ? undefined : beginningOf(text);
};

/**
 * Joins the parts of a line that are there.
 */
const joined = (...parts: readonly (string | null | undefined)[]): string | undefined => {
  const given = parts.filter((part) => typeof part === "string" && part !== "");
  return given.length === 0 ? undefined : given.join(", ");
};

/**
 * What each kind of item says. A kind without an entry does not compile.
 */
const linesOfKind: { readonly [Kind in ItemKind]: (item: LibraryItems[Kind], words: ValueWords) => LinesOfKind } = {
  contact: (contact, { contactName }) => {
    const kind = contactName(contact);
    return { above: kind, name: contact.value, shortName: `${kind} ${contact.value}` };
  },
  summary: ({ label, runs }) => {
    const text = plainText(runs);
    return { above: joined(label), name: text, shortName: joined(label) ?? beginningOf(text) };
  },
  job: ({ company, description, roles: [first] }, { dates }) => ({
    name: company,
    details: joined(description) ?? (first && joined(first.title, dates.rangeText(first.start, first.end))),
  }),
  role: ({ title, start, end, location }, { dates }) => ({
    name: title,
    details: joined(dates.rangeText(start, end), location),
  }),
  bullet: ({ runs }) => {
    const text = plainText(runs);
    return { name: text, shortName: beginningOf(text) };
  },
  education: ({ qualification, institution, start, end, location, runs }, { dates }) => ({
    name: qualification,
    details: joined(institution, dates.rangeText(start, end), location),
    beginning: beginningOfRuns(runs),
  }),
  skillGroup: ({ name }) => ({ name }),
  skill: ({ name }) => ({ name }),
  language: ({ name, level }, { levelText }) => {
    const known = levelOf(level);
    return { name, details: known && levelText(known) };
  },
  project: ({ name, start, end, link, runs }, { dates }) => ({
    name,
    details: joined(dates.rangeText(start, end), link),
    beginning: beginningOfRuns(runs),
  }),
  certification: ({ name, issuer, issued, expires, link }, { dates }) => ({
    name,
    details: joined(issuer, issued && dates.issuedText(issued), expires && dates.validUntilText(expires), link),
  }),
  ownSection: ({ title }) => ({ name: title }),
  ownItem: ({ title, subtitle, start, end, runs }, { dates }) => ({
    name: title,
    details: joined(subtitle, dates.rangeText(start, end)),
    beginning: beginningOfRuns(runs),
  }),
};

const linesOfItem = <Kind extends ItemKind>({ kind, item }: KindedItem<Kind>, words: ValueWords): ChoiceLines => {
  const lines = linesOfKind[kind](item, words);
  return { above: undefined, details: undefined, beginning: undefined, shortName: lines.name, ...lines };
};

/**
 * What {@link useChoiceTexts} gives.
 */
export interface ChoiceTexts {
  /** Gives what a choice shows and what it is called. */
  readonly linesOf: (choice: ItemChoice) => ChoiceLines;

  /** Gives the heading of a section: the one of the library page, or the title of an own section. */
  readonly headingOf: (section: SectionChoice) => string;
}

/**
 * Gives the texts of the choices in the active language. They are plain: a bold word and a link of a formatted text
 * are not marked, because a link in the label of a box would be two controls in one.
 *
 * @returns The functions that turn a choice and a section into their texts.
 */
export const useChoiceTexts = (): ChoiceTexts => {
  const { t } = useTranslation("library");
  const contactName = useContactName();
  const levelText = useLevelText();
  const dates = useDateTexts();
  const linesOf = (choice: ItemChoice): ChoiceLines => linesOfItem(choice, { contactName, levelText, dates });

  return {
    linesOf,
    headingOf: (section) =>
      section.kind === "Own" ? linesOf(section.own).name : t(sectionNames[section.kind].headingKey),
  };
};

/**
 * The sentence for each reason that keeps a ticked item out, by its key in the texts of the resumes. A reason without
 * an entry does not compile.
 */
export const notShownKeys = {
  job: "notShown.job",
  role: "notShown.role",
  group: "notShown.group",
  section: "notShown.section",
  needsRole: "notShown.needsRole",
  needsSkill: "notShown.needsSkill",
  needsItem: "notShown.needsItem",
  empty: "notShown.empty",
} as const satisfies Readonly<Record<NotShownReason, string>>;

/**
 * Gives the id of the checkbox of an item, so a part of the page can put keyboard focus on it.
 *
 * @param itemId - The id of the item in the library.
 * @returns The id of the element.
 */
export const boxIdOf = (itemId: string): string => `choice-${itemId}`;
