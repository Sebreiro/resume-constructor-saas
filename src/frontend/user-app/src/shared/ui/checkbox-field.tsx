import { useId } from "react";
import type { ComponentProps, ReactNode } from "react";
import styles from "./checkbox-field.module.css";
import { FieldErrorLine } from "./field-error-line";

/**
 * The props of {@link CheckboxField}: its own `children`, `error` and `errorAlertKey`, plus every native `<input>`
 * attribute and the `ref`, passed through to the checkbox. The part sets `type` itself.
 */
export type CheckboxFieldProps = Omit<ComponentProps<"input">, "type" | "children"> & {
  /** The label beside the box: a text that may hold links. */
  readonly children: ReactNode;

  /** The text of the error line under the row; the checkbox has no error when absent. */
  readonly error?: string | undefined;

  /**
   * A number the screen raises on each failed submit. When set, the error line is an `alert` that is a new element
   * for each number, so it is announced every time; when absent, the error line is no live region.
   */
  readonly errorAlertKey?: number | undefined;
};

/**
 * The shared checkbox field: a native checkbox and, beside it, a label bound to it by its id, which is the passed
 * `id` or a generated one. The label wraps and the box stays beside its first line. A click on the label text
 * ticks the box, and a link inside the label is followed without ticking it, as the browser does for a native label.
 * With an error the box is marked invalid and is described by the error line under the row. The error line is the
 * one of the shared text field, with the same alert rule: it is an alert only with an alert key, which a screen
 * sets when keyboard focus is already on the box, where no focus move would read the line. A passed
 * `aria-describedby` stays: the error line is read first, and then what it names. The part adds a passed `className`
 * to the checkbox after its own.
 *
 * @param props - The label, the error, the alert key and the native checkbox attributes.
 * @returns The field: the row of the box and its label, and the error line under it.
 */
export const CheckboxField = ({
  children,
  error,
  errorAlertKey,
  id,
  className,
  "aria-describedby": hintIds,
  ...native
}: CheckboxFieldProps) => {
  const generatedId = useId();
  const boxId = id ?? generatedId;
  const errorId = error === undefined ? undefined : `${boxId}-error`;
  const classNames = [styles["box"], className].filter((name) => name !== undefined);
  const describedBy = [errorId, hintIds].filter((ids) => ids !== undefined);

  return (
    <div className={styles["field"]}>
      <div className={styles["row"]}>
        <input
          {...native}
          id={boxId}
          type="checkbox"
          className={classNames.join(" ")}
          aria-invalid={error === undefined ? undefined : true}
          aria-describedby={describedBy.length === 0 ? undefined : describedBy.join(" ")}
        />
        <label className={styles["label"]} htmlFor={boxId}>
          {children}
        </label>
      </div>
      <FieldErrorLine id={errorId} text={error} alertKey={errorAlertKey} />
    </div>
  );
};
