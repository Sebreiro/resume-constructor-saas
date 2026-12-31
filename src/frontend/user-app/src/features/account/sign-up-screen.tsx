import { useResendVerification } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { PageTitle } from "@/shared/ui";
import { InboxView, useInboxSwitch } from "./inbox-view";
import { SignUpForm } from "./sign-up-form";

/**
 * The sign-up page at `/sign-up`. It shows the form under its title, which is the one `h1` of the page. After a
 * sign-up request that went well the inbox view takes the form's place, with the address that was sent: the result
 * is the same for every address, so the page never tells whether an address has an account. "Send the e-mail again"
 * of the inbox view asks for the verification e-mail for that address; "Use another address" brings the form back
 * with the address kept, the consent still ticked, because the documents were accepted and not an address, and the
 * password empty: the page keeps no password. After each change of view keyboard focus is on the title now shown;
 * on the first load the page moves no focus. The inbox view is lost when the page is loaded again.
 *
 * @returns The section with the form, or the inbox view.
 */
export const SignUpScreen = () => {
  const { t } = useTranslation("account");
  const resend = useResendVerification();
  const { inboxAddress, lastAddress, showInbox, showForm } = useInboxSwitch();

  if (inboxAddress !== undefined) {
    return (
      <InboxView
        address={inboxAddress}
        kind="verify"
        sendAgain={() => resend.mutateAsync({ data: { email: inboxAddress } })}
        onOtherAddress={showForm}
      />
    );
  }

  return (
    <section>
      <PageTitle>{t("signUp.title")}</PageTitle>
      <SignUpForm initialAddress={lastAddress ?? ""} initialConsent={lastAddress !== undefined} onSent={showInbox} />
    </section>
  );
};
