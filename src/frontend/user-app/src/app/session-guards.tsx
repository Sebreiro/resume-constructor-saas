import { useQuery } from "@tanstack/react-query";
import { Navigate, useMatch } from "@tanstack/react-router";
import { Fragment } from "react";
import type { ReactNode } from "react";
import { sessionQueryOptions } from "@/api";
import { safeReturnPath } from "./return-path";
import { usePageOfAccount } from "./user-data-rule";

/**
 * The props of {@link RequireSession}.
 */
export interface RequireSessionProps {
  /** The screen of a page that needs a session. */
  readonly children: ReactNode;
}

/**
 * The props of {@link VisitorOnly}.
 */
export interface VisitorOnlyProps {
  /**
   * The return address of the page, as the address bar holds it, of any type. A signed-in user is sent there when
   * it is a page of the app, and to `/account` when it is missing or is anything else.
   */
  readonly returnTo?: unknown;

  /** The screen of a page for visitors. */
  readonly children: ReactNode;
}

/**
 * The guard of a page that needs a session. It reads the app's one session query and shows the screen while the
 * session is not known, while the session request has failed, and for a signed-in user; the screen itself shows no
 * content of the account before the answer says signed in. When the answer says signed out, the guard shows nothing
 * and moves to `/sign-in` with the path of the page as the search value `returnTo`, so the sign-in page brings the
 * user back. That holds for a visitor who opens the page and for a session that ended while the page was open. The
 * move replaces the entry in the browser's history, so "Back" does not return to a page that moves again.
 *
 * The path is the one of the route the guard is rendered in, not the address the router is moving to: the guard is
 * still on the page while its own move runs, and the address is then the sign-in page already.
 *
 * The screen gets the number of {@link usePageOfAccount} as its key here, and not in the route of each page: so every
 * page behind the guard, a new one too, starts anew when the session answer names another account.
 *
 * A guard is a rule of what is shown, not of what is allowed: the server refuses every request that needs a session
 * and has none.
 *
 * @param props - The screen.
 * @returns The screen, or the move to the sign-in page.
 */
export const RequireSession = ({ children }: RequireSessionProps) => {
  const { data: session } = useQuery(sessionQueryOptions());
  const returnTo = useMatch({ strict: false, select: (match) => match.pathname });
  const pageOfAccount = usePageOfAccount();

  return session?.state === "SignedOut" ? (
    <Navigate to="/sign-in" search={{ returnTo }} replace />
  ) : (
    <Fragment key={pageOfAccount}>{children}</Fragment>
  );
};

/**
 * The guard of a page for visitors, the sign-in page and the sign-up page. It reads the app's one session query and
 * shows the screen at once, without waiting for the answer, and keeps it for a signed-out answer and for a session
 * request that failed. As soon as the answer says signed in, on a first load and after a sign-in on the page alike,
 * the guard shows nothing and moves on: to the return address when it is a page of the app, else to `/account`. The
 * return address goes through `safeReturnPath`, so no value of the address bar can move the app to another site.
 * The move replaces the entry in the browser's history.
 *
 * @param props - The return address and the screen.
 * @returns The screen, or the move for a signed-in user.
 */
export const VisitorOnly = ({ returnTo, children }: VisitorOnlyProps) => {
  const { data: session } = useQuery(sessionQueryOptions());

  return session?.state === "SignedIn" ? <Navigate to={safeReturnPath(returnTo)} replace /> : children;
};
