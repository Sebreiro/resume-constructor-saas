import { Link } from "@tanstack/react-router";
import { useForgotPassword } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { PageTitle, textLinkClassName } from "@/shared/ui";
import styles from "./account-pages.module.css";
import { EmailRequestForm } from "./email-request-form";
import { InboxView, useInboxSwitch } from "./inbox-view";

/**
 * The forgot-password page at `/forgot-password`. Under its title, which is the one `h1` of the page, it shows a
 * sentence, the one-field form with the e-mail address, and the link back to the sign-in page. After a request that
 * went well the inbox view takes their place, with the address that was sent: the result is the same for every
 * address, so the page never tells whether an address has an account. "Send the e-mail again" of the inbox view
 * sends the same request again; "Use another address" brings the form back with the address kept. After each change
 * of view keyboard focus is on the title now shown; on the first load the page moves no focus. The inbox view is
 * lost when the page is loaded again.
 *
 * @returns The section with the sentence, the form and the link, or the inbox view.
 */
export const ForgotPasswordScreen = () => {
  const { t } = useTranslation("account");
  const forgotPassword = useForgotPassword();
  const { inboxAddress, lastAddress, showInbox, showForm } = useInboxSwitch();
  const askForLink = (email: string) => forgotPassword.mutateAsync({ data: { email } });

  return inboxAddress === undefined ? (
    <section>
      <PageTitle>{t("forgot.title")}</PageTitle>
      <p className={styles["text"]}>{t("forgot.sentence")}</p>
      <EmailRequestForm
        page="forgot"
        submitLabel={t("forgot.submit")}
        buttonKind="primary"
        request={askForLink}
        initialAddress={lastAddress}
        onSent={showInbox}
      />
      <div className={styles["links"]}>
        <Link to="/sign-in" className={textLinkClassName()}>
          {t("forgot.back")}
        </Link>
      </div>
    </section>
  ) : (
    <InboxView
      address={inboxAddress}
      kind="reset"
      sendAgain={() => askForLink(inboxAddress)}
      onOtherAddress={showForm}
    />
  );
};
