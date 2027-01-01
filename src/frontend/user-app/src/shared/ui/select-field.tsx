import type { ComponentProps } from "react";
import { FieldFrame } from "./field-frame";
import type { FieldTexts } from "./field-frame";
import styles from "./select-field.module.css";

/**
 * The props of {@link SelectField}: its own `label`, `error`, `hint` and `errorAlertKey`, plus every native
 * `<select>` attribute, the `<option>` children and the `ref`, passed through to the select.
 */
export type SelectFieldProps = ComponentProps<"select"> & FieldTexts;

/**
 * The shared select field: the text field with a native `<select>` in place of the `<input>`. The label, the error
 * line, the hint line and their binding are those of the text field, and so is the look of the control. The select
 * is as wide as its column. The part adds a passed `className` to the select after its own.
 *
 * @param props - The label, the error, the hint, the alert key, the options and the native select attributes.
 * @returns The field: the label, the select and the lines under it.
 */
export const SelectField = (props: SelectFieldProps) => (
  <FieldFrame
    field={props}
    controlClassName={styles["select"]}
    renderControl={(attributes) => <select {...attributes} />}
  />
);
