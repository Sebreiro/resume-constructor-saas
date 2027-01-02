import type { ComponentProps } from "react";
import { FieldFrame } from "./field-frame";
import styles from "./text-field.module.css";

/**
 * The props of {@link NarrowTextField}: its own `label` and `errorId`, plus every native `<input>` attribute and the
 * `ref`, passed through to the input.
 */
export type NarrowTextFieldProps = ComponentProps<"input"> & {
  /** The text of the label above the input. */
  readonly label: string;

  /** The id of the error line the screen renders for this field; `undefined` while the field has no error. */
  readonly errorId: string | undefined;
};

/**
 * The text field for an input that is too narrow for a sentence under it, as a year. It has the label and the look of
 * the text field and no lines of its own: the screen renders the error line with `FieldErrorLine` at a wider place.
 * With an `errorId` the input is marked invalid, has a red border and is described by that line.
 *
 * @param props - The label, the id of the error line and the native input attributes.
 * @returns The field: the label and the input.
 */
export const NarrowTextField = ({ errorId, ...field }: NarrowTextFieldProps) => (
  <FieldFrame
    field={field}
    controlClassName={styles["input"]}
    renderControl={(attributes) => (
      <input {...attributes} aria-invalid={errorId === undefined ? undefined : true} aria-describedby={errorId} />
    )}
  />
);
