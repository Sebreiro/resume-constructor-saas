import { Outlet } from "@tanstack/react-router";
import { PageFooter } from "./page-footer";
import { PageHeader } from "./page-header";
import styles from "./root-layout.module.css";

/**
 * The root route's layout: the page header, then the page's `main` landmark around the current route, then the page
 * footer. The header is above `main` and the footer is under it, both on every route and outside `main`, so the page
 * box keeps its place. `main` sets the page padding once, the 16 px top offset (`--box-top`) and the 24 px gutter
 * (`--gutter`), so a screen's first line, such as its page title, sits at the same position on every screen and no
 * screen sets its own padding. Inside the gutter, the route's content is a page box capped at
 * `min(100%, var(--box-w))`, 1120 px, and centred with `margin: 0 auto`, so a wide window does not stretch it and the
 * 24 px gutter is the least gap to the window edge. The footer starts 32 px under `main`; with the 16 px bottom
 * padding of `main`, its hairline is 48 px under the end of the content. It follows the content and is not pinned to
 * the bottom of the window.
 *
 * @returns The page header, the `main` element around the matched route, and the page footer.
 */
export const RootLayout = () => (
  <>
    <PageHeader />
    <main className={styles["main"]}>
      <div className={styles["page"]}>
        <Outlet />
      </div>
    </main>
    <PageFooter />
  </>
);
