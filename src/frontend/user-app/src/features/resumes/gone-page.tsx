import { Link } from "@tanstack/react-router";
import { useEffect } from "react";
import { useTranslation } from "@/shared/i18n";
import { isFocusWith } from "@/shared/page-parts";
import { focusPageTitle, PageTitle, textLinkClassName } from "@/shared/ui";

/**
 * The page for an address that names no resume of the signed-in user. It says the same whether the resume was deleted,
 * belongs to another account or never was, so it tells nothing about other accounts. It takes the place of the whole
 * composer, and keyboard focus goes to its title, unless the user put it into something else, such as the header.
 *
 * @returns The section with the title, a sentence and the link to the list of the resumes.
 */
export const GonePage = () => {
  const { t } = useTranslation("resumes");

  useEffect(() => {
    if (isFocusWith()) {
      focusPageTitle();
    }
  }, []);

  return (
    <section>
      <PageTitle>{t("gone.title")}</PageTitle>
      <p>{t("gone.text")}</p>
      <p>
        <Link to="/resumes" activeOptions={{ exact: true }} className={textLinkClassName()}>
          {t("composer.toList")}
        </Link>
      </p>
    </section>
  );
};
