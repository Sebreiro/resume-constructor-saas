import type { ErrorComponentProps } from "@tanstack/react-router";
import { useTranslation } from "@/shared/i18n";
import { PageTitle, PrimaryButton } from "@/shared/ui";
import styles from "./fallback-screens.module.css";

/**
 * The screen of an address that has no route: a title and one sentence, both from the shared translation files. The
 * router renders it inside the root layout, so the page header and the language select stay. It makes no request.
 *
 * @returns The section with the title and the sentence.
 */
export const NotFoundScreen = () => {
  const { t } = useTranslation();

  return (
    <section>
      <PageTitle>{t("notFound.title")}</PageTitle>
      <p className={styles["sentence"]}>{t("notFound.text")}</p>
    </section>
  );
};

/**
 * The screen the router shows in place of a screen that failed to render: a title, one sentence in an `alert`, and
 * "Try again", which renders the failed screen again. Every text comes from the shared translation files; the error
 * itself, its message and its stack never reach the page.
 *
 * @param props - The router's error props; only `reset`, which renders the failed screen again, is used.
 * @returns The section with the title, the sentence and the button.
 */
export const ErrorScreen = ({ reset }: ErrorComponentProps) => {
  const { t } = useTranslation();

  return (
    <section>
      <PageTitle>{t("pageError.title")}</PageTitle>
      <p className={styles["sentence"]} role="alert">
        {t("pageError.text")}
      </p>
      <PrimaryButton className={styles["retry"]} onClick={reset}>
        {t("request.tryAgain")}
      </PrimaryButton>
    </section>
  );
};
