import type { PageSection } from "@/shared/page-parts";
import type { ResumeChoices, SectionChoice } from "@/shared/resume";
import { contactsName, sectionNames } from "./section-names";

/**
 * How the sections of the composer are called in the active language.
 */
export interface SectionHeadings {
  /** The heading of the head, which holds the name and the contacts. */
  readonly head: string;

  /** Gives the heading of a section, which is the title of an own one. */
  readonly headingOf: (section: SectionChoice) => string;
}

const addressOf = (section: SectionChoice): string =>
  section.kind === "Own" ? `section-${section.own.id}` : sectionNames[section.kind].address;

/**
 * Lists the sections that stand in the choices: the head first, then every other one in the order of the resume, also
 * one that shows nothing. Each has the address of its element.
 *
 * @param choices - The choices of the resume.
 * @param headings - What the sections are called.
 * @returns The sections, for the links to them and for an address that names one.
 */
export const composerSections = (
  { sections }: Pick<ResumeChoices, "sections">,
  { head, headingOf }: SectionHeadings,
): readonly PageSection[] => [
  { id: contactsName.address, heading: head },
  ...sections.map((section) => ({ id: addressOf(section), heading: headingOf(section) })),
];
