import type { ComponentProps } from "react";
import type { TextFieldProps } from "./text-field";

/**
 * The props of {@link SelectField}.
 */
export type SelectFieldProps = ComponentProps<"select"> &
  Pick<TextFieldProps, "label" | "error" | "hint" | "errorAlertKey">;

/**
 * The shared select field, not built yet: a native `<select>` with its name and nothing else.
 *
 * @param props - The props of the field.
 * @returns The select.
 */
export const SelectField = ({ label, children }: SelectFieldProps) => <select aria-label={label}>{children}</select>;
