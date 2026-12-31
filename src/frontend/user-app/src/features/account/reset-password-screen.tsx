import { useTranslation } from "@/shared/i18n";
import { PageTitle } from "@/shared/ui";

/**
 * The reset-password page at `/reset-password`.
 * Its title is a text of the `account` translation files and the one `h1` of the page.
 * The page holds nothing else so far: it makes no request and does not read the fragment of the link.
 *
 * @returns The section with the title.
 */
export const ResetPasswordScreen = () => {
  const { t } = useTranslation("account");

  return (
    <section>
      <PageTitle>{t("reset.title")}</PageTitle>
    </section>
  );
};
