import { useTranslation } from "@/shared/i18n";
import { PasswordField } from "@/shared/ui";
import type { PasswordFieldProps } from "@/shared/ui";
import { passwordMinLength } from "./field-checks";

/**
 * The props of {@link NewPasswordField}: those of the shared password field without the parts the variant fixes.
 */
export type NewPasswordFieldProps = Omit<PasswordFieldProps, "showLabel" | "hint" | "autoComplete" | "required">;

/**
 * The field of every account form that takes a new password: the sign-up form, the reset form and the add-password
 * form. A variant of the shared password field with the parts of a new password fixed: the hint with the shortest
 * length, the text of "Show password", the value of `autoComplete` that makes a password manager offer a new
 * password, and required. The forms differ in the label. It holds no logic and no state of its own.
 *
 * @param props - The label, the error, the alert key and the other native input attributes.
 * @returns The password field as a field for a new password.
 */
export const NewPasswordField = (props: NewPasswordFieldProps) => {
  const { t } = useTranslation("account");

  return (
    <PasswordField
      {...props}
      showLabel={t("field.showPassword")}
      hint={t("field.passwordHint", { min: passwordMinLength })}
      autoComplete="new-password"
      required
    />
  );
};
