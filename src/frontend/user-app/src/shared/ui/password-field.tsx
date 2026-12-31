import type { TextFieldProps } from "./text-field";

/**
 * The props of {@link PasswordField}: those of the text field without `type`, which the variant sets, plus the text
 * of its "Show password" checkbox.
 */
export type PasswordFieldProps = Omit<TextFieldProps, "type"> & {
  /** The text of the label of the checkbox that makes the password readable. */
  readonly showLabel: string;
};

/**
 * The shared password field. It renders nothing yet: the tests beside it describe what it has to do.
 *
 * @param _props - The props of the text field and the label of the checkbox.
 * @returns Nothing.
 */
export const PasswordField = (_props: PasswordFieldProps) => null;
