import type { LibraryResponseDto } from "@/api";
import type { LibraryItemKind } from "./use-library-focus";

/**
 * What the page holds of a section of the library.
 */
interface SectionEntry {
  /**
   * The name of the section in the address, after `#`, and the id of its element. It is English in every language and
   * never changes, because a user can keep the address.
   */
  readonly id: string;

  /** The kind whose place the heading of the section is. */
  readonly kind: LibraryItemKind;

  /** The key of the text of the heading, which its link shows too. */
  readonly headingKey: string;

  /** The key of the one sentence that says what belongs there, which the section shows while it has nothing else. */
  readonly emptyKey: string;

  /** Tells whether the section has something to show, so that sentence leaves. */
  readonly hasItems: (library: LibraryResponseDto) => boolean;
}

/**
 * The sections of the library page, in the order of the page, which is the same for every library. It is the one list
 * for the links, the addresses, the headings, the texts of the empty sections and the order. "Contacts" is a part of
 * "Profile".
 */
export const librarySections = [
  {
    id: "profile",
    kind: "profile",
    headingKey: "profile.heading",
    emptyKey: "profile.empty",
    hasItems: ({ profile }) => profile !== undefined && profile !== null,
  },
  {
    id: "summaries",
    kind: "summary",
    headingKey: "summaries.heading",
    emptyKey: "summaries.empty",
    hasItems: ({ summaries }) => summaries.length > 0,
  },
  {
    id: "experience",
    kind: "job",
    headingKey: "work.heading",
    emptyKey: "work.empty",
    hasItems: ({ jobs }) => jobs.length > 0,
  },
  {
    id: "education",
    kind: "education",
    headingKey: "education.heading",
    emptyKey: "education.empty",
    hasItems: ({ education }) => education.length > 0,
  },
  {
    id: "skills",
    kind: "skillGroup",
    headingKey: "skillGroups.heading",
    emptyKey: "skillGroups.empty",
    hasItems: ({ skillGroups }) => skillGroups.length > 0,
  },
  {
    id: "languages",
    kind: "language",
    headingKey: "languages.heading",
    emptyKey: "languages.empty",
    hasItems: ({ spokenLanguages }) => spokenLanguages.length > 0,
  },
  {
    id: "projects",
    kind: "project",
    headingKey: "projects.heading",
    emptyKey: "projects.empty",
    hasItems: ({ projects }) => projects.length > 0,
  },
  {
    id: "certifications",
    kind: "certification",
    headingKey: "certifications.heading",
    emptyKey: "certifications.empty",
    hasItems: ({ certifications }) => certifications.length > 0,
  },
  {
    id: "own-sections",
    kind: "ownSection",
    headingKey: "ownSections.heading",
    emptyKey: "ownSections.empty",
    hasItems: ({ customSections }) => customSections.length > 0,
  },
] as const satisfies readonly SectionEntry[];

/**
 * A section of the library page.
 */
export type LibrarySection = (typeof librarySections)[number];
