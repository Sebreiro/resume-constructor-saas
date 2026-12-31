import { useTranslation } from "@/shared/i18n";
import { documentVersions } from "@/shared/legal";
import { PageTitle } from "@/shared/ui";
import styles from "./document-screen.module.css";

/**
 * The name of a document: `terms` or `privacy`. The keys of a document's texts in the `legal` namespace start with
 * it, and the app's version names are held by it.
 */
export type DocumentName = keyof typeof documentVersions;

/**
 * One section of a document: its heading and the paragraph under it.
 */
export interface DocumentSection {
  /** The heading of the section; no two sections of a document have the same heading. */
  readonly heading: string;

  /** The paragraph of the section. */
  readonly text: string;
}

/**
 * The props of {@link DocumentScreen}.
 */
export interface DocumentScreenProps {
  /** The title of the document. */
  readonly title: string;

  /** The note that says the text is a draft. */
  readonly draftNote: string;

  /** The version name of the document. */
  readonly version: string;

  /** The sections of the document, in reading order. */
  readonly sections: readonly DocumentSection[];
}

/**
 * The numbers of the sections of a document, as its keys hold them: `s1Heading` and `s1Text` to `s5Heading` and
 * `s5Text`.
 */
const sectionNumbers = ["1", "2", "3", "4", "5"] as const;

/**
 * Reads what the page of a document shows: its title, the draft note and its five sections from the `legal`
 * namespace in the active language, and its version name from the app's constant, the name the sign-up request
 * carries for that document.
 *
 * @param name - The name of the document.
 * @returns The props of {@link DocumentScreen} for that document.
 */
export const useDocumentProps = (name: DocumentName): DocumentScreenProps => {
  const { t } = useTranslation("legal");

  return {
    title: t(`${name}.title`),
    draftNote: t("draftNote"),
    version: documentVersions[name],
    sections: sectionNumbers.map((number) => ({
      heading: t(`${name}.s${number}Heading`),
      text: t(`${name}.s${number}Text`),
    })),
  };
};

/**
 * The base of the document pages: the page title, the draft note as a `note`, the version line, and the sections,
 * each a heading of level 2 with its paragraph. The column is at most 560 px wide and every text wraps inside it, a
 * word with no place to break included, so nothing is cut and the page scrolls. The version line is the text
 * `legal:version` with the version name; every other text is a prop. The page makes no request.
 *
 * @param props - The title, the draft note, the version name and the sections.
 * @returns The section of the page.
 */
export const DocumentScreen = ({ title, draftNote, version, sections }: DocumentScreenProps) => {
  const { t } = useTranslation("legal");

  return (
    <section className={styles["document"]}>
      <PageTitle>{title}</PageTitle>
      <p className={styles["note"]} role="note">
        {draftNote}
      </p>
      <p className={styles["version"]}>{t("version", { version })}</p>
      {sections.map((section) => (
        <div key={section.heading} className={styles["section"]}>
          <h2 className={styles["heading"]}>{section.heading}</h2>
          <p className={styles["text"]}>{section.text}</p>
        </div>
      ))}
    </section>
  );
};
