import { useResendVerification } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { EmailRequestForm } from "./email-request-form";

/**
 * The small form of the verification page, under the text of a link that does not work: it asks for a new
 * verification e-mail for the address typed there. A variant of the shared one-field form with fixed props: the
 * texts of the page `verify`, the tonal button "Send the e-mail again", the result text of a new verification
 * e-mail, and a request that starts the resend call. The field, the check on submit, the running request and the
 * form message are those of the shared form. The result reads the same for every address, so the page does not say
 * whether an address has an account.
 *
 * @returns The form.
 */
export const VerifyEmailResend = () => {
  const { t } = useTranslation("account");
  const { mutateAsync } = useResendVerification();

  return (
    <EmailRequestForm
      page="verify"
      request={(address) => mutateAsync({ data: { email: address } })}
      submitLabel={t("inbox.sendAgain")}
      buttonKind="tonal"
      successText={t("inbox.verifySent")}
    />
  );
};
