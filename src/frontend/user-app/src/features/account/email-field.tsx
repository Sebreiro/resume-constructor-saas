import { TextField } from "@/shared/ui";
import type { TextFieldProps } from "@/shared/ui";

/**
 * The props of {@link EmailField}: those of the shared text field without the attributes the variant fixes, and with
 * `autoComplete` required, because the forms differ in it.
 */
export type EmailFieldProps = Omit<
  TextFieldProps,
  "type" | "inputMode" | "autoCapitalize" | "spellCheck" | "required" | "autoComplete"
> & {
  /**
   * What the browser may fill in: `username` on the sign-up and sign-in forms, where a password manager pairs the
   * address with the password, and `email` on the two forms with the address alone.
   */
  readonly autoComplete: "username" | "email";
};

/**
 * The e-mail field of every account form. A variant of the shared text field with the attributes of an e-mail input
 * fixed: the type and the keyboard of an e-mail address, no automatic capital letter, no spell check, and required.
 * It holds no logic and no state of its own.
 *
 * @param props - The label, the error, the hint, the alert key, `autoComplete` and the other native input attributes.
 * @returns The text field as an e-mail field.
 */
export const EmailField = (props: EmailFieldProps) => (
  <TextField {...props} type="email" inputMode="email" autoCapitalize="none" spellCheck={false} required />
);
