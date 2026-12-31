import { useRef, useState } from "react";
import type { ChangeEvent, RefObject } from "react";
import { useTranslation } from "@/shared/i18n";
import { Button, FormMessage } from "@/shared/ui";
import type { ButtonVariant } from "@/shared/ui";
import styles from "./account-pages.module.css";
import { EmailField } from "./email-field";
import { checkEmail } from "./field-checks";
import { fieldErrorText } from "./form-texts";
import type { AccountPage } from "./form-texts";
import { useFormRequest } from "./use-form-request";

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

  /** The text of a call that went well, in the active language; the status element stays empty when absent. */
  readonly successText?: string | undefined;

  /** Called after a call that went well, with the address that was sent. */
  readonly onSent?: ((email: string) => void) | undefined;
}

/**
 * Which error the line under the field shows, and how: the error of the browser's check, the field error of the
 * server, or none.
 */
interface FieldLine {
  /** Where the shown error comes from. */
  readonly shown: "none" | "check" | "server";

  /** How many times the line was shown: the alert key of the line. */
  readonly count: number;

  /** Whether the line is an alert, which it is when focus was already in the field. */
  readonly isAlert: boolean;
}

const noLine: FieldLine = { shown: "none", count: 0, isAlert: false };

const buttonVariants: Readonly<Record<EmailRequestFormProps["buttonKind"], ButtonVariant>> = {
  primary: "filled",
  tonal: "tonal",
};

/**
 * Keeps which error the line under the field shows. Showing an error moves focus to the field, so a screen reader
 * reads the line as the field's description. When focus is already in the field no focus move would read the line,
 * so the line is then an alert that is a new element each time.
 *
 * @param fieldRef - The input of the field.
 * @returns The line, `show` for an error of the given source, and `hide`.
 */
const useFieldLine = (fieldRef: RefObject<HTMLInputElement | null>) => {
  const [line, setLine] = useState(noLine);

  const show = (shown: "check" | "server"): void => {
    const isAlert = document.activeElement === fieldRef.current;
    setLine(({ count }) => ({ shown, count: count + 1, isAlert }));
    fieldRef.current?.focus();
  };

  const hide = (): void => {
    setLine(({ count }) => ({ ...noLine, count }));
  };

  return { line, show, hide };
};

/**
 * The one-field form with an e-mail address: the field, the submit button and the form message. The forgot-password
 * page and the small form of the verification page use it, each with its own call.
 *
 * A submit, by Enter in the field or by the button, checks the address in the browser. A failed check sends
 * nothing, removes the old message and shows the error line of the field. A passed check starts the call with the
 * address without the blanks around it; the field keeps what was typed. While the call runs the form is marked with
 * `aria-busy` and the button with `aria-disabled`, so focus stays on it, and a second submit starts nothing. After
 * it, the form message holds the success text or the problem, a field error of the server shows on the field with
 * the text of the browser's check, and `onSent` is called when the call went well. A change of the field removes its
 * error line.
 *
 * @param props - The page of the texts, the button, the call, and the address, success text and callback when
 * the page has them.
 * @returns The form.
 */
export const EmailRequestForm = ({
  page,
  submitLabel,
  buttonKind,
  request,
  initialAddress = "",
  successText,
  onSent,
}: EmailRequestFormProps) => {
  const { t } = useTranslation("account");
  const { send, isSending, message, fieldErrors, clear } = useFormRequest(page);
  const [address, setAddress] = useState(initialAddress);
  const fieldRef = useRef<HTMLInputElement>(null);
  const { line, show, hide } = useFieldLine(fieldRef);
  const error = { none: undefined, check: checkEmail(address), server: fieldErrors.email }[line.shown];
  const errorText = error === undefined ? undefined : fieldErrorText("email", error);

  const sendAddress = async (email: string): Promise<void> => {
    const outcome = await send(() => request(email), successText);
    if (outcome?.kind === "ok") {
      onSent?.(email);
    }
    if (outcome?.kind === "fieldErrors") {
      show("server");
    }
  };

  const submit = (event: { readonly preventDefault: () => void }): void => {
    event.preventDefault();
    if (isSending) {
      return;
    }
    if (checkEmail(address) === undefined) {
      hide();
      void sendAddress(address.trim());
      return;
    }
    clear();
    show("check");
  };

  const change = (event: ChangeEvent<HTMLInputElement>): void => {
    setAddress(event.target.value);
    hide();
  };

  return (
    <form className={styles["form"]} noValidate aria-busy={isSending} onSubmit={submit}>
      <EmailField
        ref={fieldRef}
        label={t("field.email")}
        autoComplete="email"
        value={address}
        error={errorText === undefined ? undefined : t(errorText.key, errorText.values)}
        errorAlertKey={line.isAlert ? line.count : undefined}
        onChange={change}
      />
      <Button type="submit" variant={buttonVariants[buttonKind]} className={styles["submit"]} aria-disabled={isSending}>
        {submitLabel}
      </Button>
      <FormMessage {...message} />
    </form>
  );
};
