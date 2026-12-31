import { TextField } from "@/shared/ui";
import type { TextFieldProps } from "@/shared/ui";

/**
 * The props of {@link EmailField}. Not written yet.
 */
export type EmailFieldProps = Omit<
  TextFieldProps,
  "type" | "inputMode" | "autoCapitalize" | "spellCheck" | "required" | "autoComplete"
> & {
  /** What the browser may fill in. */
  readonly autoComplete: "username" | "email";
};

/**
 * Not written yet.
 *
 * @param props - The props of the text field.
 * @returns A plain text field.
 */
export const EmailField = ({ label, error }: EmailFieldProps) => <TextField label={label} error={error} />;
