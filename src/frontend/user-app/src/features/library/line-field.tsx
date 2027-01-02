import type { RefObject } from "react";
import type { ErrorLines } from "@/shared/forms";
import { TextField } from "@/shared/ui";

/**
 * The props of {@link LineField}. All but the texts are those of the group of fields it stands in, so a group hands on
 * its own.
 *
 * @typeParam Field - The name of the field.
 */
export interface LineFieldProps<Field extends string> {
  /** The name of the field in the values of the group. */
  readonly name: Field;

  /** The text of the label. */
  readonly label: string;

  /** The text of the hint; no hint when absent. */
  readonly hint?: string | undefined;

  /** Whether the field has to be filled. */
  readonly isRequired: boolean;

  /** What the fields of the group hold. */
  readonly values: Readonly<Record<NoInfer<Field>, string>>;

  /** The elements of the fields of the group. */
  readonly inputs: Readonly<Record<NoInfer<Field>, RefObject<HTMLInputElement | null>>>;

  /** Gives the error line of a field. */
  readonly lineOf: ErrorLines<NoInfer<Field>>["lineOf"];

  /** Called with what the field holds after a change, under its name, and with its name. */
  readonly onChange: (change: Record<NoInfer<Field>, string>, changedFields: readonly NoInfer<Field>[]) => void;
}

/**
 * A field for a name, a title or another text on one line. It does not limit what can be typed or pasted: the check
 * says when a text is too long.
 *
 * @typeParam Field - The name of the field.
 * @param props - The name and the texts of the field, and the group it stands in.
 * @returns The field.
 */
export const LineField = <Field extends string>({
  name,
  label,
  hint,
  isRequired,
  values: { [name]: text },
  inputs: { [name]: inputRef },
  lineOf,
  onChange,
}: LineFieldProps<Field>) => (
  <TextField
    ref={inputRef}
    label={label}
    hint={hint}
    required={isRequired}
    autoComplete="off"
    value={text}
    {...lineOf(name)}
    onChange={({ target }) => {
      onChange({ [name]: target.value } as Record<Field, string>, [name]);
    }}
  />
);
