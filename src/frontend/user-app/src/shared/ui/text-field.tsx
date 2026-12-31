import { useId } from "react";
import type { ComponentProps } from "react";
import styles from "./text-field.module.css";

/**
 * The props of {@link TextField}: its own `label`, `error`, `hint` and `errorAlertKey`, plus every native `<input>`
 * attribute and the `ref`, passed through to the input.
 */
export type TextFieldProps = ComponentProps<"input"> & {
  /** The text of the label above the input. */
  readonly label: string;

  /** The text of the error line under the input; the field has no error when absent. */
  readonly error?: string | undefined;

  /** The text of the hint line under the input; the field has no hint line when absent. */
  readonly hint?: string | undefined;

  /**
   * A number the screen raises on each failed submit. When set, the error line is an `alert` that is a new element
   * for each number, so it is announced every time; when absent, the error line is no live region.
   */
  readonly errorAlertKey?: number | undefined;
};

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
export const TextField = ({ label, error, hint, errorAlertKey, id, className, ...native }: TextFieldProps) => {
  const generatedId = useId();
  const inputId = id ?? generatedId;
  const errorId = error === undefined ? undefined : `${inputId}-error`;
  const hintId = hint === undefined ? undefined : `${inputId}-hint`;
  const describedBy = [errorId, hintId].filter((lineId) => lineId !== undefined);
  const classNames = [styles["input"], className].filter((name) => name !== undefined);

  return (
    <div className={styles["field"]}>
      <label className={styles["label"]} htmlFor={inputId}>
        {label}
      </label>
      <input
        {...native}
        id={inputId}
        className={classNames.join(" ")}
        aria-invalid={error === undefined ? undefined : true}
        aria-describedby={describedBy.length === 0 ? undefined : describedBy.join(" ")}
      />
      {error === undefined ? null : (
        <p
          key={errorAlertKey}
          id={errorId}
          className={styles["error"]}
          role={errorAlertKey === undefined ? undefined : "alert"}
        >
          {error}
        </p>
      )}
      {hint === undefined ? null : (
        <p id={hintId} className={styles["hint"]}>
          {hint}
        </p>
      )}
    </div>
  );
};
