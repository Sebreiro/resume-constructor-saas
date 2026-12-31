import type { ComponentProps, ReactNode } from "react";

/**
 * The size of a text link: `body` for a link in the page content, `small` for a link of the footer.
 */
export type TextLinkSize = "body" | "small";

/**
 * The props of {@link TextLink}: its own `size` and `newTab`, plus every native `<a>` attribute and the `ref`, passed
 * through to the link.
 */
export type TextLinkProps = ComponentProps<"a"> & {
  /** The size; `body` when absent. */
  readonly size?: TextLinkSize | undefined;

  /** Whether the link opens a new tab; it stays in the tab when absent. */
  readonly newTab?: boolean | undefined;
};

/**
 * The class names of the link look.
 *
 * @returns The class names, separated by spaces.
 */
export const textLinkClassName: (size?: TextLinkSize) => string = () => "";

/**
 * The shared text link.
 *
 * @returns The link.
 */
export const TextLink: (props: TextLinkProps) => ReactNode = () => null;
