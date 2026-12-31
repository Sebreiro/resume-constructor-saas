import { useResendVerification } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { Button } from "@/shared/ui";
import type { FormRequest } from "./use-form-request";

/**
 * The props of {@link SignInResend}.
 */
export interface SignInResendProps {
  /**
   * The address of the submit the server answered "address not verified" for, without blanks around it; `undefined`
   * while the page remembers none.
   */
  readonly address: string | undefined;

  /** The `send` of the page's form request, so the request of the button is shown in the page's form message. */
  readonly send: FormRequest["send"];

  /** Whether a request of the page runs: the sign-in or the request of the button. */
  readonly isSending: boolean;
}

/**
 * The send-again part of the sign-in page: the tonal button "Send the e-mail again", shown while the page remembers
 * an address the server answered "address not verified" for. Without such an address it renders nothing.
 *
 * A press asks for the verification e-mail again for the remembered address, which is not what the e-mail field
 * holds now but what the answered submit sent. The request runs through the page's `send`, so the form message shows
 * the sending text, then the result or the problem, in the element that showed the answer of the sign-in. While a
 * request of the page runs the button is marked with `aria-disabled` and not disabled, so keyboard focus stays on
 * it, and a press starts nothing. The result reads the same for every address.
 *
 * @param props - The remembered address, the page's `send`, and whether a request of the page runs.
 * @returns The button, or nothing.
 */
export const SignInResend = ({ address, send, isSending }: SignInResendProps) => {
  const { t } = useTranslation("account");
  const resend = useResendVerification();

  if (address === undefined) {
    return null;
  }

  const sendAgain = (): void => {
    void send(() => resend.mutateAsync({ data: { email: address } }), t("inbox.verifySent"));
  };

  return (
    <Button variant="tonal" aria-disabled={isSending} onClick={sendAgain}>
      {t("inbox.sendAgain")}
    </Button>
  );
};
