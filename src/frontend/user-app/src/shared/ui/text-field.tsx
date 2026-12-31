import type { ComponentProps } from "react";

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
   * for each number; when absent, the error line is no live region.
   */
  readonly errorAlertKey?: number | undefined;
};

/**
 * The shared text field. It renders nothing yet: the tests beside it describe what it has to do.
 *
 * @param _props - The label, the error, the hint, the alert key and the native input attributes.
 * @returns Nothing.
 */
export const TextField = (_props: TextFieldProps) => null;
