import { useId } from "react";
import { useTranslation } from "@/shared/i18n";
import { FormMessage } from "@/shared/ui";
import { GoogleRow } from "./google-row";
import { PasswordRow } from "./password-row";
import { TryAgainButton } from "./try-again-button";
import { useAskedMessage, useWaysIn } from "./use-ways-in";
import type { AskedRequest } from "./use-ways-in";
import styles from "./ways-in-section.module.css";

/**
 * The props of {@link WaysInSection}.
 */
export interface WaysInSectionProps {
  /** The e-mail address of the account, as the session answer holds it. */
  readonly email: string;

  /**
   * The `google` value of the address of the account page, as it is: the result of a trip to Google that connects
   * a Google account. Nothing when the address holds none.
   */
  readonly google?: string | undefined;

  /** Called when the section has read the `google` value, so the page takes the value out of its address. */
  readonly onGoogleRead?: (() => void) | undefined;
}

/**
 * The props of {@link WaysInStatus}.
 */
interface WaysInStatusProps {
  /** What the block knows of the request for the ways in. */
  readonly asked: AskedRequest;

  /** Asks for the ways in again. */
  readonly onTryAgain: () => void;
}

/**
 * The status block of the section, shown in place of the rows while the section has no ways in to show. While
 * they are not known it holds one status line with the checking text, 16 px under the heading. After a request for
 * them failed it holds the problem as an alert, the trace id line when there is one, and the button "Try again" 16
 * px under it. While they are asked again the status line holds the checking text and the old problem is gone; the
 * button stays and waits. A problem that comes back is a new alert element, so it is announced again.
 *
 * @param props - What the block knows of the request, and the "Try again" action.
 * @returns The block with the form message and, after a failure, the button.
 */
const WaysInStatus = ({ asked, onTryAgain }: WaysInStatusProps) => {
  const message = useAskedMessage(asked, "waysIn", "waysIn.checking");

  return (
    <div className={styles["status"]}>
      <FormMessage {...message} />
      {asked.failure === undefined ? null : (
        <TryAgainButton className={styles["retry"]} isWaiting={asked.isAsking} onPress={onTryAgain} />
      )}
    </div>
  );
};

/**
 * The section "Ways to sign in" of the account page: which ways the account has to sign in, and the controls that
 * change them. The account page shows it in its loaded state only, 32 px under the e-mail line.
 *
 * It is a `section` named by its heading of level 2. The heading takes focus from code only: after a change of the
 * ways in, and after "Try again" succeeded, focus goes to it, and Tab never stops on it. Under the heading the
 * section shows its status block while the ways in are not known and after a request for them failed, and else its
 * two rows, Password and then Google, 24 px apart; each row is a group named by its row name.
 *
 * While a request of the section runs the section is marked with `aria-busy`, and every button of it waits: the
 * section sends one request at a time.
 *
 * The section also shows how a trip to Google that started on "Connect Google" ended: it reads the `google` value
 * of the address once its rows are on the page, and writes the text of the result into the message of the Google
 * row.
 *
 * @param props - The address of the account, and the `google` value of the address of the page with its callback.
 * @returns The section.
 */
export const WaysInSection = ({ email, google: value, onGoogleRead: onRead }: WaysInSectionProps) => {
  const { t } = useTranslation("account");
  const headingId = useId();
  const { ways, asked, isBusy, headingRef, tryAgain, password, google } = useWaysIn({ value, onRead });

  return (
    <section className={styles["section"]} aria-labelledby={headingId} aria-busy={isBusy}>
      <h2 ref={headingRef} id={headingId} tabIndex={-1} className={styles["heading"]}>
        {t("waysIn.title")}
      </h2>
      {ways === undefined ? (
        <WaysInStatus asked={asked} onTryAgain={tryAgain} />
      ) : (
        <>
          <PasswordRow ways={ways} email={email} isBusy={isBusy} row={password} />
          <GoogleRow ways={ways} isBusy={isBusy} row={google} />
        </>
      )}
    </section>
  );
};
