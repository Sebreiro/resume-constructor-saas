import { useTranslation } from "@/shared/i18n";
import { Button, FormMessage } from "@/shared/ui";
import { EmailField } from "./email-field";
import type { AccountPage } from "./form-texts";

/**
 * The props of {@link EmailRequestForm}.
 */
export interface EmailRequestFormProps {
  /** The page of the texts. */
  readonly page: AccountPage;

  /** The label of the submit button. */
  readonly submitLabel: string;

  /** The look of the submit button. */
  readonly buttonKind: "primary" | "tonal";

  /** Starts the call for the trimmed address. */
  readonly request: (email: string) => Promise<unknown>;

  /** The address the field holds at first. */
  readonly initialAddress?: string | undefined;

  /** The text of a call that went well. */
  readonly successText?: string | undefined;

  /** Called with the trimmed address after a call that went well. */
  readonly onSent?: ((email: string) => void) | undefined;
}

/**
 * Not written yet.
 *
 * @param props - The props of the form.
 * @returns A form that does nothing.
 */
export const EmailRequestForm = ({ submitLabel }: EmailRequestFormProps) => {
  const { t } = useTranslation("account");

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
      }}
    >
      <EmailField label={t("field.email")} autoComplete="email" />
      <Button type="submit">{submitLabel}</Button>
      <FormMessage />
    </form>
  );
};
