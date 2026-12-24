import type { ButtonHTMLAttributes } from "react";

/**
 * The props of {@link OptionButton}: 4 optional props of its own, one more than the cap, plus every native
 * `<button>` attribute.
 */
export type OptionButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  /** The look. */
  readonly tone?: "plain" | "strong";

  /** The height. */
  readonly size?: "default" | "compact";

  /** The text shown after the label. */
  readonly hint?: string;

  /** The text shown before the hint. */
  readonly label?: string;
};

/**
 * A button with 4 optional props of its own and the native button attributes passed through.
 *
 * @param props - The tone, the size, the hint, the label and the native button attributes.
 * @returns The button element.
 */
export const OptionButton = ({
  tone = "plain",
  size = "default",
  hint = "",
  label = "",
  type = "button",
  ...native
}: OptionButtonProps) => (
  <button {...native} type={type} data-tone={tone} data-size={size}>
    {label}
    {hint}
  </button>
);
