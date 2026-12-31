import { Link } from "@tanstack/react-router";
import { useTranslation } from "@/shared/i18n";
import { textLinkClassName } from "@/shared/ui";
import styles from "./page-footer.module.css";

/**
 * The page footer: the page's `contentinfo` landmark, with two links, to the terms page and then to the privacy
 * policy page. The root layout renders it under `main`, so every route has it and both documents are reached from
 * every page. Each link is a router link, so it opens in the same tab, and its text is the title of the page it
 * opens, from the `legal` texts. The router marks the link of the open page with `aria-current="page"`; its look
 * does not change. The inner row takes the page's box, the 24 px gutter and the 1120 px cap, so the first link starts
 * at the left edge of a screen's title. Each link stays on one line, and in a narrow window the second link drops
 * under the first. The footer has no background of its own and is not pinned: it follows the content. It makes no
 * request, reads no session, so it is the same for a visitor and for a signed-in user, and it holds no heading, no
 * other text and no `nav` element.
 *
 * @returns The `footer` element.
 */
export const PageFooter = () => {
  const { t } = useTranslation("legal");

  return (
    <footer className={styles["footer"]}>
      <div className={styles["row"]}>
        <Link to="/terms" className={textLinkClassName("small")}>
          {t("terms.title")}
        </Link>
        <Link to="/privacy" className={textLinkClassName("small")}>
          {t("privacy.title")}
        </Link>
      </div>
    </footer>
  );
};
