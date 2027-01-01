import type { ComponentProps } from "react";
import { FieldFrame } from "./field-frame";
import type { FieldTexts } from "./field-frame";
import styles from "./text-field.module.css";

/**
 * The props of {@link TextField}: its own `label`, `error`, `hint` and `errorAlertKey`, plus every native `<input>`
 * attribute and the `ref`, passed through to the input.
 */
export type TextFieldProps = ComponentProps<"input"> & FieldTexts;

/**
 * The shared text field: a label above a native `<input>`, then the error line, then the hint line. The label is
 * bound to the input by its id, which is the passed `id` or a generated one. With an error the input is marked
 * invalid and has a red border, and the input is described by the error line first and by the hint line second.
 * The hint line stays while an error is shown. The field shows no placeholder text of its own, and it adds a passed
 * `className` to the input after its own.
 *
 * @param props - The label, the error, the hint, the alert key and the native input attributes.
 * @returns The field: the label, the input and the lines under it.
 */
export const TextField = (props: TextFieldProps) => (
  <FieldFrame
    field={props}
    controlClassName={styles["input"]}
    renderControl={(attributes) => <input {...attributes} />}
  />
);
