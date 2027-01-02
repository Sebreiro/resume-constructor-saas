import { useLinkProps } from "@tanstack/react-router";
import { useTranslation } from "@/shared/i18n";
import { TextLink } from "@/shared/ui";
import { librarySections, showSection } from "./library-sections";
import type { LibrarySection } from "./library-sections";
import styles from "./section-links.module.css";

/**
 * The props of {@link SectionLink}.
 */
interface SectionLinkProps {
  /** The section. */
  readonly section: LibrarySection;
}

/**
 * The link to one section. A press that the router answers moves the view and the focus too, because a second press on
 * the same link is no new entry in the history. A press that opens another tab or window moves nothing here. The router
 * would mark every link as the open page, which says nothing, so the mark is taken away.
 */
const SectionLink = ({ section }: SectionLinkProps) => {
  const { t } = useTranslation("library");
  const { onClick, ...link } = useLinkProps({ to: "/library", hash: section.id });

  return (
    <TextLink
      {...link}
      className={styles["link"]}
      aria-current={undefined}
      onClick={(event) => {
        onClick?.(event);
        if (event.isDefaultPrevented()) {
          showSection(section);
        }
      }}
    >
      {t(section.headingKey)}
    </TextLink>
  );
};

/**
 * The links to the sections of the library page, which stand under the sentence of the page while the library is
 * there. Each link has the text of its heading and an address that can be copied. A link is no button of the page: it
 * closes, saves and asks nothing, so a user can look something up while a form is open.
 *
 * @returns The navigation with a list of the links.
 */
export const SectionLinks = () => {
  const { t } = useTranslation("library");

  return (
    <nav className={styles["links"]} aria-label={t("sections.label")}>
      <ul role="list" className={styles["list"]}>
        {librarySections.map((section) => (
          <li key={section.id} className={styles["item"]}>
            <SectionLink section={section} />
          </li>
        ))}
      </ul>
    </nav>
  );
};
