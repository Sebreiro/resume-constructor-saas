import { Link } from "@tanstack/react-router";
import { useTranslation } from "@/shared/i18n";
import { PageTitle, textLinkClassName } from "@/shared/ui";

/**
 * The props of {@link ComposerScreen}.
 */
export interface ComposerScreenProps {
  /** The id of the resume, as the address of the page holds it. It does not prove that there is such a resume. */
  readonly resumeId: string;
}

/**
 * The page of one resume: its title, a link to the list of the resumes and a link to the library. It asks for no
 * data, so it says nothing about the resume, and as there is nothing to tick or to move here, it has no sentence about
 * that. The section names the resume of the address in `data-resume-id`.
 *
 * The address of the list is the beginning of the address of a resume, so the link to the list compares the whole
 * path: it is never marked as the current page here.
 *
 * @param props - The id of the resume.
 * @returns The section with the title and the two links.
 */
export const ComposerScreen = ({ resumeId }: ComposerScreenProps) => {
  const { t } = useTranslation("resumes");

  return (
    <section data-resume-id={resumeId}>
      <PageTitle>{t("composer.title")}</PageTitle>
      <p>
        <Link to="/resumes" activeOptions={{ exact: true }} className={textLinkClassName()}>
          {t("composer.toList")}
        </Link>
      </p>
      <p>
        <Link to="/library" className={textLinkClassName()}>
          {t("composer.toLibrary")}
        </Link>
      </p>
    </section>
  );
};
