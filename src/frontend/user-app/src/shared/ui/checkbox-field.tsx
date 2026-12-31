import type { ComponentProps, ReactNode } from "react";

/**
 * The props of {@link CheckboxField}: its own `children` and `error`, plus every native `<input>` attribute and the
 * `ref`, passed through to the checkbox. The part sets `type` itself.
 */
export type CheckboxFieldProps = Omit<ComponentProps<"input">, "type" | "children"> & {
  /** The label beside the box: a text that may hold links. */
  readonly children: ReactNode;

  /** The text of the error line under the row; the checkbox has no error when absent. */
  readonly error?: string | undefined;
};

/**
 * The shared checkbox field. It renders nothing yet: the tests beside it describe what it has to do.
 *
 * @param _props - The label, the error and the native checkbox attributes.
 * @returns Nothing.
 */
export const CheckboxField = (_props: CheckboxFieldProps) => null;
