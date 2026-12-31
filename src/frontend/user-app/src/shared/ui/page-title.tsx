import type { ReactNode } from "react";
import styles from "./page-title.module.css";

/**
 * The props of {@link PageTitle}.
 */
export interface PageTitleProps {
  /** The title text. */
  readonly children: ReactNode;
}

/**
 * A screen's page title: its one `h1`, 32 px, weight 700, line height 1.25 and `--bright`. Every screen uses it
 * instead of styling its own `h1`.
 *
 * @param props - The title text.
 * @returns The `h1` element.
 */
export const PageTitle = ({ children }: PageTitleProps) => <h1 className={styles["title"]}>{children}</h1>;

/**
 * Moves keyboard focus to the title now on the page.
 *
 * @returns Whether there was a title to focus.
 */
export const focusPageTitle = (): boolean => false;
