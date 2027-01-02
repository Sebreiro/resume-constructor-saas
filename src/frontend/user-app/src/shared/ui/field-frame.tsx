import { useId } from "react";
import type { ReactNode } from "react";
import { FieldErrorLine } from "./field-error-line";
import styles from "./text-field.module.css";

/**
 * The texts of a labelled field: the props that the text field and the select field have beside the native
 * attributes of their control.
 */
export interface FieldTexts {
  /** The text of the label above the control. */
  readonly label: string;

  /** The text of the error line under the control; the field has no error when absent. */
  readonly error?: string | undefined;

  /** The text of the hint line under the control; the field has no hint line when absent. */
  readonly hint?: string | undefined;

  /**
   * A number the screen raises on each failed submit. When set, the error line is an `alert` that is a new element
   * for each number, so it is announced every time; when absent, the error line is no live region.
   */
  readonly errorAlertKey?: number | undefined;
}

/**
 * What the frame reads of the native attributes of a control; every other attribute goes to the control unread.
 */
export interface FramedAttributes {
  /** The id a screen gave the control; the frame generates one when it is absent. */
  readonly id?: string | undefined;

  /** A class a screen adds to the control, after the class of the part. */
  readonly className?: string | undefined;
}

/**
 * The attributes that bind a control to the label and the lines of its frame, and its classes.
 */
export interface FrameBinding {
  /** The id the label names the control by. */
  readonly id: string;

  /** The class of the part, then the passed one. */
  readonly className: string;

  /** `true` with an error, else `undefined`. */
  readonly "aria-invalid": true | undefined;

  /** The ids of the error line and of the hint line, in this order; `undefined` with neither. */
  readonly "aria-describedby": string | undefined;
}

/**
 * The props of {@link FieldFrame}: the props of the field, the look of its control and the control itself.
 */
export interface FieldFrameProps<Attributes extends FramedAttributes> {
  /** The props a screen gave the field: its texts and the native attributes of its control. */
  readonly field: Attributes & FieldTexts;

  /** The class of the part, which gives the control its look. */
  readonly controlClassName: string | undefined;

  /** Builds the control; it puts every passed attribute on the native element. */
  readonly renderControl: (attributes: Omit<Attributes, keyof FieldTexts> & FrameBinding) => ReactNode;
}

/**
 * What a labelled field has around its control: a label above it, then the error line, then the hint line. The text
 * field and the select field both render it, so the wiring is written once. The label is bound to the control by
 * its id, which is the passed one or a generated one. With an error the control is marked invalid, and it is
 * described by the error line first and by the hint line second. The hint line stays while an error is shown.
 *
 * @param props - The props of the field, the class of the control and the function that builds the control.
 * @returns The field: the label, the control and the lines under it.
 */
export const FieldFrame = <Attributes extends FramedAttributes>({
  field,
  controlClassName,
  renderControl,
}: FieldFrameProps<Attributes>) => {
  const { label, error, hint, errorAlertKey, ...native } = field;
  const generatedId = useId();
  const id = field.id ?? generatedId;
  const errorId = error === undefined ? undefined : `${id}-error`;
  const hintId = hint === undefined ? undefined : `${id}-hint`;
  const describedBy = [errorId, hintId].filter((lineId) => lineId !== undefined);
  const classNames = [controlClassName, field.className].filter((name) => name !== undefined);

  return (
    <div className={styles["field"]}>
      <label className={styles["label"]} htmlFor={id}>
        {label}
      </label>
      {renderControl({
        ...native,
        id,
        className: classNames.join(" "),
        "aria-invalid": error === undefined ? undefined : true,
        "aria-describedby": describedBy.length === 0 ? undefined : describedBy.join(" "),
      })}
      <FieldErrorLine id={errorId} text={error} alertKey={errorAlertKey} />
      {hint === undefined ? null : (
        <p id={hintId} className={styles["hint"]}>
          {hint}
        </p>
      )}
    </div>
  );
};
