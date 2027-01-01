import type { ComponentProps } from "react";
import styles from "./screen-reader-text.module.css";

/**
 * A text that only a screen reader reads: a paragraph hidden from sight by clipping it to one pixel, so it stays in
 * the accessibility tree and takes no room on the page. With `role="status"` it is an announcement region: a screen
 * keeps it mounted and changes its text. The part adds a passed `className` after its own.
 *
 * @param props - The text and the native attributes of a paragraph, the `role` and the `ref` included.
 * @returns The hidden paragraph.
 */
export const ScreenReaderText = ({ className, ...native }: ComponentProps<"p">) => {
  const classNames = [styles["text"], className].filter((name) => name !== undefined);
  return <p {...native} className={classNames.join(" ")} />;
};
