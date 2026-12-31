import { useTranslation } from "@/shared/i18n";
import { PageTitle } from "@/shared/ui";

/**
 * The forgot-password page at `/forgot-password`.
 * Its title is a text of the `account` translation files and the one `h1` of the page.
 * The page holds nothing else so far: it makes no request and reads no session.
 *
 * @returns The section with the title.
 */
export const ForgotPasswordScreen = () => {
  const { t } = useTranslation("account");

  return (
    <section>
      <PageTitle>{t("forgot.title")}</PageTitle>
    </section>
  );
};
