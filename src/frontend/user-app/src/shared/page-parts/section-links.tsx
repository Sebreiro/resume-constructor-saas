import { useLinkProps } from "@tanstack/react-router";
import type { LinkProps } from "@tanstack/react-router";
import { TextLink } from "@/shared/ui";
import styles from "./section-links.module.css";
import { showSection } from "./use-section-address";

/**
 * A section of a page that can be reached by a link and by an address.
 */
export interface PageSection {
  /** The name of the section in the address, after `#`, and the id of its element. */
  readonly id: string;

  /** The text of its heading in the active language, or a title of the user, which its link shows too. */
  readonly heading: string;
}

/**
 * The page a link leads to: its route, with the values of the route when it has any.
 */
export type PageRoute = Pick<LinkProps, "to" | "params">;

/**
 * The props of {@link SectionLink}.
 */
interface SectionLinkProps {
  /** The section. */
  readonly section: PageSection;

  /** The page the section is on. */
  readonly route: PageRoute;
}

/**
 * The link to one section. A press that the router answers moves the view and the focus too, because a second press on
 * the same link is no new entry in the history. A press that opens another tab or window moves nothing here. The router
 * would mark every link as the open page, which says nothing, so the mark is taken away.
 */
const SectionLink = ({ section: { id, heading }, route }: SectionLinkProps) => {
  const { onClick, ...link } = useLinkProps({ ...route, hash: id });

  return (
    <TextLink
      {...link}
      className={styles["link"]}
      aria-current={undefined}
      onClick={(event) => {
        onClick?.(event);
        if (event.isDefaultPrevented()) {
          showSection(id);
        }
      }}
    >
      {heading}
    </TextLink>
  );
};

/**
 * The props of {@link SectionLinks}.
 */
export interface SectionLinksProps {
  /** The sections in the order of the page. The list may change while the page is open. */
  readonly sections: readonly PageSection[];

  /** The name of the navigation, in the active language. */
  readonly label: string;

  /** The page the sections are on. */
  readonly route: PageRoute;
}

/**
 * The links to the sections of a page. Each link has the text of its heading and an address that can be copied. A link
 * is no button of the page: it closes, saves and asks nothing, so a user can look something up while a form is open.
 *
 * @param props - The sections, the name of the navigation and the page.
 * @returns The navigation with a list of the links.
 */
export const SectionLinks = ({ sections, label, route }: SectionLinksProps) => (
  <nav className={styles["links"]} aria-label={label}>
    <ul role="list" className={styles["list"]}>
      {sections.map((section) => (
        <li key={section.id} className={styles["item"]}>
          <SectionLink section={section} route={route} />
        </li>
      ))}
    </ul>
  </nav>
);
