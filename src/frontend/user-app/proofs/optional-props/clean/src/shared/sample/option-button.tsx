import type { ButtonHTMLAttributes } from "react";

/**
 * The props of {@link OptionButton}: 3 optional props of its own, plus every native `<button>` attribute.
 */
export type OptionButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  /** The look. */
  readonly tone?: "plain" | "strong";

  /** The height. */
  readonly size?: "default" | "compact";

  /** The text shown in the button. */
  readonly hint?: string;
};

/**
 * A button with 3 optional props of its own and the native button attributes passed through.
 *
 * @param props - The tone, the size, the hint and the native button attributes.
 * @returns The button element.
 */
export const OptionButton = ({
  tone = "plain",
  size = "default",
  hint = "",
  type = "button",
  ...native
}: OptionButtonProps) => (
  <button {...native} type={type} data-tone={tone} data-size={size}>
    {hint}
  </button>
);
