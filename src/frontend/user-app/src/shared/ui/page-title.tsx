import { useLayoutEffect, useRef } from "react";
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
 * The slot of the title now on the page: its `h1` while a {@link PageTitle} is mounted, else `undefined`. A view
 * shows one title at a time, so one slot is enough.
 */
let titleOnPage: HTMLHeadingElement | undefined;

/**
 * Moves keyboard focus to the title now on the page. A screen calls it when one view takes the place of another,
 * and the app shell calls it after a move inside the app.
 *
 * @returns Whether there was a title to focus.
 */
export const focusPageTitle = (): boolean => {
  titleOnPage?.focus();
  return titleOnPage !== undefined;
};

/**
 * A screen's page title: its one `h1`, 32 px, weight 700, line height 1.25 and `--bright`. Every screen uses it
 * instead of styling its own `h1`.
 *
 * The title takes focus from code only: it has `tabIndex={-1}`, so Tab never stops on it, and
 * {@link focusPageTitle} moves focus to it. While mounted it holds the slot of the title on the page. The slot is
 * filled when the title is put on the page, before any later effect or router event runs, and it is emptied on
 * unmount only when it still holds this title, so a title that came after keeps it. The title has no outline rule of
 * its own: the browser's `:focus-visible` rule decides whether the global focus ring shows.
 *
 * @param props - The title text.
 * @returns The `h1` element.
 */
export const PageTitle = ({ children }: PageTitleProps) => {
  const headingRef = useRef<HTMLHeadingElement>(null);

  useLayoutEffect(() => {
    const element = headingRef.current;
    if (element === null) {
      return undefined;
    }
    titleOnPage = element;
    return () => {
      if (titleOnPage === element) {
        titleOnPage = undefined;
      }
    };
  }, []);

  return (
    <h1 ref={headingRef} tabIndex={-1} className={styles["title"]}>
      {children}
    </h1>
  );
};
