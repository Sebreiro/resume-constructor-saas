import type { ComponentProps } from "react";
import styles from "./text-link.module.css";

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
 * The attributes of a link that opens a new tab. The new page gets no handle on the page that opened it.
 */
const newTabAttributes = { target: "_blank", rel: "noopener noreferrer" };

/**
 * The class names of the link look, for an element that is a link but is not {@link TextLink}: a router link takes
 * them as its class name. The look is `--blue` and underlined, `--blue-hover` under the pointer, and the same color
 * after a visit. A `body` link has the font size of the text around it, 15 px in the page content; a `small` link is
 * 13 px.
 *
 * @param size - The size; `body` when absent.
 * @returns The class names, separated by spaces.
 */
export const textLinkClassName = (size: TextLinkSize = "body"): string =>
  [styles["link"], size === "small" ? styles["small"] : undefined].filter((name) => name !== undefined).join(" ");

/**
 * The shared text link: a native `<a>` with the link look of {@link textLinkClassName}. It stays in the tab unless
 * `newTab` is set; then it has `target="_blank"` and `rel="noopener noreferrer"`, whatever `target` and `rel` are
 * passed. It adds a passed `className` after its own.
 *
 * @param props - The size, whether the link opens a new tab, and the native link attributes.
 * @returns The link.
 */
export const TextLink = ({ size, newTab = false, className, ...native }: TextLinkProps) => {
  const classNames = [textLinkClassName(size), className].filter((name) => name !== undefined);
  return <a {...native} {...(newTab ? newTabAttributes : undefined)} className={classNames.join(" ")} />;
};
