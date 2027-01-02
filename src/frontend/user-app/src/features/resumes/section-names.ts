import type { FixedSectionName } from "@/shared/resume";

/**
 * How a part of a resume is called.
 */
interface SectionName {
  /** The key of the text of its heading, in the texts of the library: a section has one name on both pages. */
  readonly headingKey: string;

  /**
   * Its name in the address of the page, after `#`. It is English in every language and the one of the library page,
   * and it never changes, because a user can keep the address.
   */
  readonly address: string;
}

/**
 * The name of each section that every resume has. A section the contract gets is not missing here, because then the
 * table does not compile. An own section has no entry: its heading is its title.
 */
export const sectionNames = {
  Summaries: { headingKey: "summaries.heading", address: "summaries" },
  WorkExperience: { headingKey: "work.heading", address: "experience" },
  Education: { headingKey: "education.heading", address: "education" },
  Skills: { headingKey: "skillGroups.heading", address: "skills" },
  Languages: { headingKey: "languages.heading", address: "languages" },
  Projects: { headingKey: "projects.heading", address: "projects" },
  Certifications: { headingKey: "certifications.heading", address: "certifications" },
} as const satisfies Readonly<Record<FixedSectionName, SectionName>>;

/**
 * The name of the contacts, which stand in the head of a resume, before every section.
 */
export const contactsName = { headingKey: "contacts.heading", address: "contacts" } as const satisfies SectionName;
