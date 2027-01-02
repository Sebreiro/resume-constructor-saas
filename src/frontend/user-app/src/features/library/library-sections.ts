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
}

/**
 * The sections of the library page, in the order of the page. It is the one list for the links, the addresses, the
 * headings and the order, and it holds only the sections that are on the page. "Contacts" is a part of "Profile".
 */
export const librarySections = [
  { id: "profile", kind: "profile", headingKey: "profile.heading" },
  { id: "experience", kind: "job", headingKey: "work.heading" },
] as const satisfies readonly SectionEntry[];

/**
 * A section of the library page.
 */
export type LibrarySection = (typeof librarySections)[number];

/**
 * Brings a section to the top of the window, with the room above it that its style asks for, and puts keyboard focus on
 * its heading. It moves the view at once, and as far as the page can scroll. Nothing that is open on the page changes.
 *
 * @param section - The section. A section that is not on the page moves nothing.
 */
export const showSection = ({ id }: LibrarySection): void => {
  const section = document.getElementById(id);
  const heading = document.getElementById(section?.getAttribute("aria-labelledby") ?? "");

  heading?.focus({ preventScroll: true });
  section?.scrollIntoView({ block: "start", behavior: "instant" });
};
