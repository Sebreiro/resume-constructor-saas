import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { sessionQueryOptions } from "@/api";
import { useTranslation } from "@/shared/i18n";
import styles from "./account-nav.module.css";

/**
 * The account items of the page header, inside one `nav` element. They follow the app's one session query, the same
 * answer the guards read, so the header asks nothing of its own.
 *
 * - While the session is not known, with no answer and no error yet, nothing is rendered: no `nav` and no
 *   placeholder.
 * - For a visitor, and when the session request failed before any answer, the `nav` holds the links "Sign in" to
 *   `/sign-in` and "Sign up" to `/sign-up`.
 * - For a signed-in user it holds the link "Account" to `/account` and the button "Sign out".
 *
 * The last answer stays while the session is asked again, so the items never go blank and never change before the
 * new answer is there. Every item is a fixed text of the shared translation files: the header shows no address of
 * the account. The links are router links, so the router marks the link of the open page with `aria-current="page"`,
 * and that attribute gives it its underline.
 *
 * @returns The `nav` element, or nothing while the session is not known.
 */
export const AccountNav = () => {
  const { t } = useTranslation();
  const { data: session, isError } = useQuery(sessionQueryOptions());

  if (session === undefined && !isError) {
    return null;
  }

  return (
    <nav className={styles["nav"]}>
      {session?.state === "SignedIn" ? (
        <>
          <Link to="/account" className={styles["item"]}>
            {t("header.account")}
          </Link>
          <button type="button" className={styles["item"]}>
            {t("header.signOut")}
          </button>
        </>
      ) : (
        <>
          <Link to="/sign-in" className={styles["item"]}>
            {t("header.signIn")}
          </Link>
          <Link to="/sign-up" className={styles["item"]}>
            {t("header.signUp")}
          </Link>
        </>
      )}
    </nav>
  );
};
