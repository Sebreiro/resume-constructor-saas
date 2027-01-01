import { useId } from "react";
import type { SignInMethodsResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { FormMessage } from "@/shared/ui";
import { PasswordRow, WayInRow } from "./password-row";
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
 * The props of {@link GoogleRow}.
 */
interface GoogleRowProps {
  /** The ways in the account has. */
  readonly ways: SignInMethodsResponseDto;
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
 * The Google row of the section: the name of the row and "Connected" or "Not connected". It has no control and no
 * message yet.
 *
 * @param props - The ways in.
 * @returns The group of the row.
 */
const GoogleRow = ({ ways }: GoogleRowProps) => {
  const { t } = useTranslation("account");

  return (
    <WayInRow
      name={t("waysIn.google")}
      state={t(ways.hasGoogle ? "waysIn.googleConnected" : "waysIn.googleNotConnected")}
    />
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
 * @param props - The address of the account.
 * @returns The section.
 */
export const WaysInSection = ({ email }: WaysInSectionProps) => {
  const { t } = useTranslation("account");
  const headingId = useId();
  const { ways, asked, isBusy, headingRef, tryAgain, password } = useWaysIn();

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
          <GoogleRow ways={ways} />
        </>
      )}
    </section>
  );
};
