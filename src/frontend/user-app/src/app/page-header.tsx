import { LanguageSwitcher, useTranslation } from "@/shared/i18n";
import styles from "./page-header.module.css";

/**
 * The page header: the page's `banner` landmark, with the product name at the left and the language select at the
 * right. The root layout renders it above `main`, so every route has it. The inner row takes the page's box, the
 * 24 px gutter and the 1120 px cap, so the product name starts at the left edge of a screen's title. In a narrow
 * window the row wraps and the select drops under the product name, which never wraps inside itself. The product
 * name is a text of the shared translation files and is the same in every language. The header is not sticky, makes
 * no request, and holds no heading and no link.
 *
 * @returns The `header` element.
 */
export const PageHeader = () => {
  const { t } = useTranslation();

  return (
    <header className={styles["header"]}>
      <div className={styles["row"]}>
        <span className={styles["name"]}>{t("productName")}</span>
        <LanguageSwitcher />
      </div>
    </header>
  );
};
