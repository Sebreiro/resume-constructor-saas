import { useTranslation } from "@/shared/i18n";
import { PageTitle } from "@/shared/ui";

/**
 * The e-mail verification page at `/verify-email`.
 * Its title is a text of the `account` translation files and the one `h1` of the page.
 * The page holds nothing else so far: it makes no request and does not read the fragment of the link.
 *
 * @returns The section with the title.
 */
export const VerifyEmailScreen = () => {
  const { t } = useTranslation("account");

  return (
    <section>
      <PageTitle>{t("verify.title")}</PageTitle>
    </section>
  );
};
