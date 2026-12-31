import { Link } from "@tanstack/react-router";
import { useState } from "react";
import { LanguageSwitcher, useTranslation } from "@/shared/i18n";
import { useAccountLanguage } from "./account-language";
import { AccountNav } from "./account-nav";
import styles from "./page-header.module.css";

/**
 * The page header: the page's `banner` landmark, with the product name at the left and a right group that holds the
 * account items and, after them, the language select. The root layout renders it above `main`, so every route has
 * it. The inner row takes the page's box, the 24 px gutter and the 1120 px cap, so the product name starts at the
 * left edge of a screen's title.
 *
 * The product name is a router link to the start page, `/`, on every page, with the look of a name and not of a
 * link: it is underlined only under the pointer. It is a text of the shared translation files and is the same in
 * every language, and it never wraps inside itself. The account items are `AccountNav`, a `nav` element; the
 * language select comes after the `nav` and outside it, as the last control of the header. So the tab order is the
 * reading order: the product name, the account items, the language select.
 *
 * The header joins the interface language to the account through `useAccountLanguage`: the app takes the language
 * of the account when this browser has no saved choice, and a choice a signed-in user makes in the select is also
 * saved to the account.
 *
 * In a narrow window the row wraps: the right group drops under the product name, and inside the group the select
 * may drop under the account items. Under the row the header box has a place for the sign-out failure line, which
 * `AccountNav` fills when a sign-out fails; the place is empty and takes no room otherwise. The header is not sticky
 * and holds no heading. It reads the app's one session query and asks nothing else by itself; the two requests it
 * can send are started by the user, the sign-out and the save of a chosen language.
 *
 * @returns The `header` element.
 */
export const PageHeader = () => {
  const { t } = useTranslation();
  const [failurePlace, setFailurePlace] = useState<HTMLElement | null>(null);
  const saveChosenLanguage = useAccountLanguage();

  return (
    <header className={styles["header"]}>
      <div className={styles["row"]}>
        <Link to="/" activeOptions={{ exact: true }} className={styles["name"]}>
          {t("productName")}
        </Link>
        <div className={styles["group"]}>
          <AccountNav failurePlace={failurePlace} />
          <LanguageSwitcher onChoose={saveChosenLanguage} />
        </div>
      </div>
      <div ref={setFailurePlace} />
    </header>
  );
};
