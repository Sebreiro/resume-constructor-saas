import type { ButtonHTMLAttributes } from "react";
import styles from "./button.module.css";

/**
 * The look of a button: `filled` for the one primary action of a view, `tonal` for a secondary action beside it,
 * `outlined` for an in-content action, `danger` for the one button that confirms a delete.
 */
export type ButtonVariant = "filled" | "tonal" | "outlined" | "danger";

/**
 * The height of a button: `default` is 40 px, `compact` is 36 px.
 */
export type ButtonSize = "default" | "compact";

/**
 * The props of {@link Button}: its own `variant` and `size`, plus every native `<button>` attribute, passed through.
 */
export type ButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  /** The look; `filled` when absent. */
  readonly variant?: ButtonVariant;

  /** The height; `default` when absent. */
  readonly size?: ButtonSize;
};

/**
 * The shared base button. Variant components wrap it with fixed props instead of copying it. It renders a
 * native `<button>` of type `button` unless `type` says otherwise, and adds a passed `className` after its own.
 *
 * @param props - The variant, the size and the native button attributes.
 * @returns The button element.
 */
export const Button = ({
  variant = "filled",
  size = "default",
  type = "button",
  className,
  ...native
}: ButtonProps) => {
  const classNames = [styles["button"], styles[variant], styles[size], className].filter((name) => name !== undefined);
  return <button {...native} type={type} className={classNames.join(" ")} />;
};
