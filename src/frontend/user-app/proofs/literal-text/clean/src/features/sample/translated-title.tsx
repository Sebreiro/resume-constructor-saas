import { useTranslation } from "@/shared/i18n";

/**
 * A title whose text and `aria-label` come from the translation files: the component reads both by their keys
 * through the translation hook of the shared i18n module.
 *
 * @returns The heading.
 */
export const TranslatedTitle = () => {
  const { t } = useTranslation();

  return <h1 aria-label={t("titleLabel")}>{t("title")}</h1>;
};
