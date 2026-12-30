import { Outlet } from "@tanstack/react-router";
import { PageHeader } from "./page-header";
import styles from "./root-layout.module.css";

/**
 * The root route's layout: the page header, then the page's `main` landmark around the current route. The header is
 * above `main` on every route and outside it, so the page box keeps its place. `main` sets the page padding once,
 * the 16 px top offset (`--box-top`) and the 24 px gutter (`--gutter`), so a screen's first line, such as its page
 * title, sits at the same position on every screen and no screen sets its own padding. Inside the gutter, the
 * route's content is a page box capped at `min(100%, var(--box-w))`, 1120 px, and centred with `margin: 0 auto`, so
 * a wide window does not stretch it and the 24 px gutter is the least gap to the window edge.
 *
 * @returns The page header and the `main` element around the matched route.
 */
export const RootLayout = () => (
  <>
    <PageHeader />
    <main className={styles["main"]}>
      <div className={styles["page"]}>
        <Outlet />
      </div>
    </main>
  </>
);
