import { useRef, useState } from "react";
import type { ChangeEvent } from "react";
import { useTranslation } from "@/shared/i18n";
import { Button, FormMessage } from "@/shared/ui";
import type { ButtonVariant } from "@/shared/ui";
import styles from "./account-pages.module.css";
import { EmailField } from "./email-field";
import { checkEmail } from "./field-checks";
import type { AccountPage } from "./form-texts";
import { useErrorLines } from "./use-error-lines";
import { useFormRequest } from "./use-form-request";
import type { SuccessKey } from "./use-form-request";

/**
 * The props of {@link EmailRequestForm}.
 */
export interface EmailRequestFormProps {
  /**
   * The page of the texts, which picks the text of a problem code. It is a page whose one field is the address, so
   * every field error of the server belongs to the field of this form.
   */
  readonly page: Extract<AccountPage, "forgot" | "verify">;

  /** The label of the submit button, in the active language. */
  readonly submitLabel: string;

  /** The look of the submit button: the primary button of a page, or the tonal button of a secondary action. */
  readonly buttonKind: "primary" | "tonal";

  /** Starts the call for the address, which has no blanks around it. The form shows how the call runs and ends. */
  readonly request: (email: string) => Promise<unknown>;

  /** The address the field holds at first; the field is empty when absent. */
  readonly initialAddress?: string | undefined;

  /** The key of the text of a call that went well; the status element stays empty when absent. */
  readonly successKey?: SuccessKey | undefined;

  /** Called after a call that went well, with the address that was sent. */
  readonly onSent?: ((email: string) => void) | undefined;
}

/**
 * The one field of the form, by the name of its member in the request body.
 */
const formFields = ["email"] as const;

const buttonVariants: Readonly<Record<EmailRequestFormProps["buttonKind"], ButtonVariant>> = {
  primary: "filled",
  tonal: "tonal",
};

/**
 * The one-field form with an e-mail address: the field, the submit button and the form message. The forgot-password
 * page and the small form of the verification page use it, each with its own call.
 *
 * A submit, by Enter in the field or by the button, checks the address in the browser. A failed check sends
 * nothing, removes the old message and shows the error line of the field, by the shared rule of the error lines of
 * the account forms. A passed check starts the call with the
 * address without the blanks around it; the field keeps what was typed. While the call runs the form is marked with
 * `aria-busy` and the button with `aria-disabled`, so focus stays on it, and a second submit starts nothing. After
 * it, the form message holds the success text or the problem, a field error of the server shows on the field with
 * the text of the browser's check, and `onSent` is called when the call went well. A change of the field removes its
 * error line.
 *
 * @param props - The page of the texts, the button, the call, and the address, success key and callback when
 * the page has them.
 * @returns The form.
 */
export const EmailRequestForm = ({
  page,
  submitLabel,
  buttonKind,
  request,
  initialAddress = "",
  successKey,
  onSent,
}: EmailRequestFormProps) => {
  const { t } = useTranslation("account");
  const { send, isSending, message, submit } = useFormRequest(page);
  const [address, setAddress] = useState(initialAddress);
  const fieldRef = useRef<HTMLInputElement>(null);
  const { show, showRefused, hide, lineOf } = useErrorLines(formFields, { email: fieldRef });

  const sendAddress = async (email: string): Promise<void> => {
    const outcome = await send(() => request(email), successKey);
    showRefused(outcome);
    if (outcome?.kind === "ok") {
      onSent?.(email);
    }
  };

  const submitForm = (event: { readonly preventDefault: () => void }): void => {
    event.preventDefault();
    submit(
      () => show({ email: checkEmail(address) }),
      () => {
        void sendAddress(address.trim());
      },
    );
  };

  const change = (event: ChangeEvent<HTMLInputElement>): void => {
    setAddress(event.target.value);
    hide("email");
  };

  return (
    <form className={styles["form"]} noValidate aria-busy={isSending} onSubmit={submitForm}>
      <EmailField
        ref={fieldRef}
        label={t("field.email")}
        autoComplete="email"
        value={address}
        {...lineOf("email")}
        onChange={change}
      />
      <Button type="submit" variant={buttonVariants[buttonKind]} className={styles["submit"]} aria-disabled={isSending}>
        {submitLabel}
      </Button>
      <FormMessage {...message} />
    </form>
  );
};
