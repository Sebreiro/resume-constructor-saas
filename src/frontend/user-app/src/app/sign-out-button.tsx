import { useRef } from "react";
import { isSessionLostError, toRequestDisplayState, useSignOut } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { focusPageTitle } from "@/shared/ui";
import styles from "./account-nav.module.css";

/**
 * The kind of a sign-out that failed, as the shared mapper of the api module names the kinds of a failed request.
 */
export type SignOutFailure = "failed" | "offline" | "timed-out" | "invalid-response";

/**
 * The props of {@link SignOutButton}.
 */
export interface SignOutButtonProps {
  /** Called at a press that starts the sign-out, before the request is sent. */
  readonly onStart: () => void;

  /**
   * Called when the sign-out has ended: with the kind of the failure, or with no value when it did not fail.
   */
  readonly onEnd: (failure?: SignOutFailure) => void;
}

/**
 * Reads the kind of a failed sign-out from what the call rejected with. A lost session is no failure: the server
 * said there is no session, which is what a sign-out is for. A problem code has no text of its own in the header
 * and counts as a failed request, and so does an abort.
 *
 * @param error - What the sign-out call rejected with.
 * @returns The kind of the failure, or no value for a lost session.
 */
const failureOf = (error: unknown): SignOutFailure | undefined => {
  if (isSessionLostError(error)) {
    return undefined;
  }
  const { kind } = toRequestDisplayState(error, "failed");
  return kind === "none" || kind === "problem" ? "failed" : kind;
};

/**
 * The button "Sign out" of the page header: a native `button` with the look of a header item. A press sends the
 * sign-out at once, with no question, because nothing is lost by signing out.
 *
 * While the call runs the button has `aria-disabled="true"`, muted text and the `not-allowed` cursor, and keeps
 * focus; a second press does nothing. It is never `disabled`, so focus does not fall off a button that waits.
 *
 * When the call succeeds, its own effect has already set the session to signed out, so the header shows the
 * visitor's links and this button leaves the page. Keyboard focus then goes to the title of the page: on a public
 * page the user stays there, and on a page that needs a session the guard moves the user to the sign-in page, whose
 * title gets focus by the focus rule of the app. A sign-out the server refuses because there is no session ends the
 * same way; the query client asks the session again by its 401 rule. Any other failure is given to the caller as a
 * kind, and the button works again.
 *
 * @param props - The callbacks for the start and the end of the sign-out.
 * @returns The button.
 */
export const SignOutButton = ({ onStart, onEnd }: SignOutButtonProps) => {
  const { t } = useTranslation();
  const { mutateAsync, isPending } = useSignOut();
  const isRunningRef = useRef(false);

  const signOut = async (): Promise<void> => {
    isRunningRef.current = true;
    onStart();
    const failure = await mutateAsync().then(() => undefined, failureOf);
    isRunningRef.current = false;
    onEnd(failure);
    if (failure === undefined) {
      focusPageTitle();
    }
  };

  const press = (): void => {
    if (!isRunningRef.current) {
      void signOut();
    }
  };

  return (
    <button type="button" className={styles["item"]} aria-disabled={isPending ? "true" : undefined} onClick={press}>
      {t("header.signOut")}
    </button>
  );
};
