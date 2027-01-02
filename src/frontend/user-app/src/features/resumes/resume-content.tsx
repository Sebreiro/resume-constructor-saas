import { useTranslation } from "@/shared/i18n";
import { contactLookOf, StoredLink, useContactName } from "@/shared/library-view";
import type { ResolvedContact, ResolvedHead, ResolvedResume, ResolvedSection } from "@/shared/resume";
import { ContentItem } from "./content-item";
import { headPlace, placeOfSection } from "./first-difference";
import styles from "./resume-content.module.css";
import { contactsName, sectionNames } from "./section-names";

/**
 * The props of {@link ResumeContent}.
 */
export interface ResumeContentProps {
  /** What the resume shows. */
  readonly resume: ResolvedResume;
}

const ContactLine = ({ contact }: { readonly contact: ResolvedContact }) => {
  const nameOf = useContactName();
  const { href } = contactLookOf(contact);

  return (
    <li className={styles["contact"]} data-place={contact.id}>
      <span className={styles["kind"]} dir="auto">
        {nameOf(contact)}
      </span>{" "}
      <span dir="auto">{href === undefined ? contact.value : <StoredLink address={href} />}</span>
    </li>
  );
};

const ContentHead = ({ head: { name, location, contacts } }: { readonly head: ResolvedHead }) => {
  const { t } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");

  return (
    <div data-place={headPlace}>
      {name === undefined ? (
        <p className={styles["line"]}>{t("head.noName")}</p>
      ) : (
        <h3 className={styles["heading"]} dir="auto">
          {name}
        </h3>
      )}
      {location === undefined ? null : (
        <p className={styles["line"]} dir="auto">
          {location}
        </p>
      )}
      {contacts.length === 0 ? null : (
        <ul className={styles["contacts"]} role="list" aria-label={libraryText(contactsName.headingKey)}>
          {contacts.map((contact) => (
            <ContactLine key={contact.id} contact={contact} />
          ))}
        </ul>
      )}
    </div>
  );
};

const ContentSection = ({ section }: { readonly section: ResolvedSection }) => {
  const { t } = useTranslation("library");
  const title = section.kind === "Own" ? section.title : t(sectionNames[section.kind].headingKey);

  return (
    <div className={styles["section"]} data-place={placeOfSection(section)}>
      <h4 className={styles["sectionHeading"]} dir="auto">
        {title}
      </h4>
      {section.items.map((item) => (
        <ContentItem key={item.id} kind={section.kind} item={item} />
      ))}
    </div>
  );
};

/**
 * What a resume shows, as headings, lists and texts of the page: the head, and under it the sections in the order of
 * the value. It is a text view and no picture of the file. What is not in the value leaves no heading and no gap. When
 * no contact and no section is shown, one sentence under the head says so.
 *
 * The head, each section and each item carry the name {@link firstDifference} has for them in `data-place`.
 *
 * @param props - What the resume shows.
 * @returns The head and the sections.
 */
export const ResumeContent = ({ resume: { head, sections } }: ResumeContentProps) => {
  const { t } = useTranslation("resumes");

  return (
    <>
      <ContentHead head={head} />
      {head.contacts.length === 0 && sections.length === 0 ? (
        <p className={styles["nothing"]}>{t("content.nothing")}</p>
      ) : null}
      {sections.map((section) => (
        <ContentSection key={placeOfSection(section)} section={section} />
      ))}
    </>
  );
};
