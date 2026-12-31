import styles from "./field-error-line.module.css";

/**
 * The props of {@link FieldErrorLine}.
 */
export interface FieldErrorLineProps {
  /** The id the field names the line by in `aria-describedby`; `undefined` for a field with no error. */
  readonly id: string | undefined;

  /** The text of the line; the field has no error line when `undefined`. */
  readonly text: string | undefined;

  /**
   * A number the screen raises on each failed submit. When set, the line is an `alert` that is a new element for
   * each number, so it is announced every time; when `undefined`, the line is no live region.
   */
  readonly alertKey: number | undefined;
}

/**
 * The error line of a shared form field, under the control: label size, red, one sentence. The text field and the
 * checkbox field both render it, so the alert rule is written once. The line is described to the field by its id.
 * It is a live region only with an alert key, which a screen sets when keyboard focus is already on the field,
 * where no focus move would read the line; then it is an `alert` that is a new element for each key.
 *
 * @param props - The id, the text and the alert key of the line.
 * @returns The line, or nothing for a field with no error.
 */
export const FieldErrorLine = ({ id, text, alertKey }: FieldErrorLineProps) =>
  text === undefined ? null : (
    <p key={alertKey} id={id} className={styles["line"]} role={alertKey === undefined ? undefined : "alert"}>
      {text}
    </p>
  );
