import { useTranslation } from "@/shared/i18n";
import { PageTitle } from "@/shared/ui";

/**
 * The sign-up page at `/sign-up`.
 * Its title is a text of the `account` translation files and the one `h1` of the page.
 * The page holds nothing else so far: it makes no request and reads no session.
 *
 * @returns The section with the title.
 */
export const SignUpScreen = () => {
  const { t } = useTranslation("account");

  return (
    <section>
      <PageTitle>{t("signUp.title")}</PageTitle>
    </section>
  );
};
