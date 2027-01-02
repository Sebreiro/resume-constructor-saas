import { useTranslation } from "@/shared/i18n";
import { PageTitle } from "@/shared/ui";

/**
 * The page of the resumes of a signed-in user: its title and a sentence that says what a resume is. It asks for no
 * data and holds no action.
 *
 * @returns The section with the title and the sentence.
 */
export const ResumesScreen = () => {
  const { t } = useTranslation("resumes");

  return (
    <section>
      <PageTitle>{t("list.title")}</PageTitle>
      <p>{t("list.sentence")}</p>
    </section>
  );
};
