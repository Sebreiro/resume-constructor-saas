import { Link, useLinkProps, useRouter } from "@tanstack/react-router";
import { useEffect, useState } from "react";
import { createPortal } from "react-dom";
import { useTranslation } from "@/shared/i18n";
import { focusPageTitle } from "@/shared/ui";
import styles from "./account-nav.module.css";
import { useShownSession } from "./shown-session";
import { SignOutButton } from "./sign-out-button";
import type { SignOutFailure } from "./sign-out-button";

/**
 * The props of {@link AccountNav}.
 */
export interface AccountNavProps {
  /**
   * The element of the header box that takes the sign-out failure line, under the row of the header; `null` until
   * the header has put it on the page.
   */
  readonly failurePlace: HTMLElement | null;
}

/**
 * The shared text of each kind of a failed sign-out, as a key of the shared translation files.
 */
const failureTextKeys = {
  offline: "request.offline",
  "timed-out": "request.timedOut",
  "invalid-response": "request.invalidResponse",
  failed: "request.failed",
} as const satisfies Record<SignOutFailure, string>;

/**
 * The two links of a visitor: "Sign in" and "Sign up".
 *
 * @returns The links.
 */
const VisitorLinks = () => {
  const { t } = useTranslation();

  return (
    <>
      <Link to="/sign-in" className={styles["item"]}>
        {t("header.signIn")}
      </Link>
      <Link to="/sign-up" className={styles["item"]} activeOptions={{ exact: true }}>
        {t("header.signUp")}
      </Link>
    </>
  );
};

/**
 * The link "Library". On the library page itself it goes to the top of the page and puts keyboard focus on the title,
 * as a move to another page does. The rule of `focus-after-move.ts` looks at moves of the path only, and a second press
 * is no move at all, so the link does it. Nothing that is open on the page closes. A press that opens another tab or
 * window moves nothing here.
 *
 * @returns The link.
 */
const LibraryLink = () => {
  const { t } = useTranslation();
  const router = useRouter();
  const { onClick, ...link } = useLinkProps({ to: "/library", className: styles["item"] });

  return (
    <a
      {...link}
      onClick={(event) => {
        const isHere = router.state.location.pathname === "/library";
        onClick?.(event);
        if (isHere && event.isDefaultPrevented()) {
          focusPageTitle();
          window.scrollTo({ top: 0, behavior: "instant" });
        }
      }}
    >
      {t("header.library")}
    </a>
  );
};

/**
 * The account items of the page header, inside one `nav` element. They follow the app's one session query, the same
 * answer the guards read, so the header asks nothing of its own.
 *
 * - While the session is not known, with no answer and no error yet, nothing is rendered: no `nav` and no
 *   placeholder.
 * - For a visitor, and when the session request failed before any answer, the `nav` holds the links "Sign in" to
 *   `/sign-in` and "Sign up" to `/sign-up`.
 * - For a signed-in user it holds the link "Resumes" to `/resumes`, the link "Library" to `/library`
 *   ({@link LibraryLink}), the link "Account" to `/account` and the button "Sign out". A longer address counts as
 *   the page of its link, so "Resumes" is also the link of the open page on the page of one resume.
 *
 * The last answer stays while the session is asked again, also by a page that opens, so the items never go blank and
 * never change before the new answer is there. Every item is a fixed text of the shared translation files: the header
 * shows no address of the account. The links are router links, so the router marks the link of the open page with
 * `aria-current="page"`, and that attribute gives it its underline.
 *
 * The component also holds the state of a sign-out. While the call runs the `nav` has `aria-busy="true"`. When the
 * call fails, the sign-out failure line shows the shared text of the kind of the failure as an `alert` with the red
 * dot, and with no trace id line. The line is rendered into `failurePlace`, so it is a second row of the header box
 * and not a part of the `nav`. It leaves on the next press of "Sign out" and when the router has resolved a move to
 * another page. The user stays signed in after a failure, and the header says so: the items do not change.
 *
 * @param props - The place of the sign-out failure line.
 * @returns The `nav` element, or nothing while the session is not known.
 */
export const AccountNav = ({ failurePlace }: AccountNavProps) => {
  const { t } = useTranslation();
  const router = useRouter();
  const { session, isError } = useShownSession();
  const [isSigningOut, setIsSigningOut] = useState(false);
  const [failure, setFailure] = useState<SignOutFailure>();

  useEffect(
    () =>
      router.subscribe("onResolved", ({ pathChanged }) => {
        if (pathChanged) {
          setFailure(undefined);
        }
      }),
    [router],
  );

  if (session === undefined && !isError) {
    return null;
  }

  const startSignOut = (): void => {
    setIsSigningOut(true);
    setFailure(undefined);
  };

  const endSignOut = (kind?: SignOutFailure): void => {
    setIsSigningOut(false);
    setFailure(kind);
  };

  return (
    <nav className={styles["nav"]} aria-busy={isSigningOut ? "true" : undefined}>
      {session?.state === "SignedIn" ? (
        <>
          <Link to="/resumes" className={styles["item"]}>
            {t("header.resumes")}
          </Link>
          <LibraryLink />
          <Link to="/account" className={styles["item"]}>
            {t("header.account")}
          </Link>
          <SignOutButton onStart={startSignOut} onEnd={endSignOut} />
        </>
      ) : (
        <VisitorLinks />
      )}
      {failure === undefined || failurePlace === null
        ? null
        : createPortal(
            <p role="alert" className={styles["failure"]}>
              {t(failureTextKeys[failure])}
            </p>,
            failurePlace,
          )}
    </nav>
  );
};
