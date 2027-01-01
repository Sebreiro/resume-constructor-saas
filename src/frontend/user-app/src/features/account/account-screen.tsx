import { useQuery } from "@tanstack/react-query";
import { sessionQueryOptions } from "@/api";
import type { SessionResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { FormMessage, PageTitle, focusPageTitle } from "@/shared/ui";
import styles from "./account-screen.module.css";
import { TryAgainButton } from "./try-again-button";
import { useAskedMessage, useKeptFailure } from "./use-asked-request";
import type { AskedRequest } from "./use-asked-request";
import { useIsOnPage } from "./use-is-on-page";
import { WaysInSection } from "./ways-in-section";

/**
 * The props of {@link AccountScreen}.
 */
export interface AccountScreenProps {
  /**
   * The `google` value of the address of the page, as it is: the result of a trip to Google that connects a Google
   * account, which the callback of the server writes there. Nothing when the address holds none.
   */
  readonly google?: string | undefined;

  /** Called when the page has read the `google` value, so the route takes the value out of the address. */
  readonly onGoogleRead?: () => void;
}

/**
 * The props of {@link SessionStatus}: what it knows of the session request, and the "Try again" action.
 */
interface SessionStatusProps extends AskedRequest {
  /** Asks the session again. */
  readonly onTryAgain: () => void;
}

/**
 * The props of {@link AccountPair}.
 */
interface AccountPairProps {
  /** The e-mail address of the account, as the session answer holds it. */
  readonly email: string;
}

/**
 * The status block of the account page, shown while the page has no session answer. While the session is not
 * known it holds one status line with the checking text. After a session request failed it holds the problem as an
 * alert, the trace id line when there is one, and the button "Try again". While the session is asked again the
 * block is marked with `aria-busy`, the status line holds the checking text and the old problem is gone; the trace id
 * line stays, and the button stays and waits, 16 px under the form message. A problem that comes back is a new alert
 * element, so it is announced again. The section "Ways to sign in" builds the message of its own status block with
 * the same hooks.
 *
 * @param props - What the block knows of the session request, and the "Try again" action.
 * @returns The block with the form message and, after a failure, the button.
 */
const SessionStatus = ({ onTryAgain, ...ask }: SessionStatusProps) => {
  const message = useAskedMessage(ask, "account", "account.checking");
  const hasFailed = ask.failure !== undefined;

  return (
    <div className={styles["status"]} aria-busy={ask.isAsking}>
      <FormMessage {...message} />
      {hasFailed ? <TryAgainButton className={styles["retry"]} isWaiting={ask.isAsking} onPress={onTryAgain} /> : null}
    </div>
  );
};

/**
 * The one pair of the account page: a description list with the label of the e-mail address as its term and the
 * address as its value. The address is rendered as text, and it may break anywhere, so a long one stays inside the
 * text column.
 *
 * @param props - The address.
 * @returns The description list.
 */
const AccountPair = ({ email }: AccountPairProps) => {
  const { t } = useTranslation("account");

  return (
    <dl className={styles["pair"]}>
      <dt className={styles["term"]}>{t("field.email")}</dt>
      <dd className={styles["value"]}>{email}</dd>
    </dl>
  );
};

/**
 * Reads the address the page shows from a session answer.
 *
 * @param session - The session answer, or `undefined` while there is none.
 * @returns The address of a signed-in answer that holds one, else `undefined`.
 */
const addressOf = (session: SessionResponseDto | undefined): string | undefined =>
  session?.state === "SignedIn" ? (session.email ?? undefined) : undefined;

/**
 * The account page at `/account`. It reads the app's one session query and shows its title in every state.
 *
 * While the session is not known, a status line says so. When the session request failed and left no answer, the
 * page shows the shared text of the request kind as an alert, the trace id line when the server sent a trace id,
 * and "Try again", which asks the session again; when that gives an answer, keyboard focus goes to the title,
 * because the button has left; a user who has gone to another page by then keeps focus where it is. With a signed-in
 * answer the page shows the e-mail address of the account and, under it, the section "Ways to sign in", which gets
 * that address; the section is on the page in this state only.
 * With a signed-out answer the page shows the title only: the guard of the route moves a visitor to the sign-in
 * page. While the session is asked again with an answer on the page, the page keeps what it shows.
 *
 * The page hands the `google` value of its address and the callback to the section "Ways to sign in", which shows
 * the result of a connect in its Google row. So a value is read only when a signed-in answer has put the section
 * on the page, and a visitor never gets a text for it.
 *
 * @param props - The `google` value of the address and the callback for a value that was read.
 * @returns The section with the title and the status block, or the pair and the section of the ways in.
 */
export const AccountScreen = ({ google, onGoogleRead }: AccountScreenProps) => {
  const { t } = useTranslation("account");
  const { data: session, error, errorUpdateCount, isFetching, refetch } = useQuery(sessionQueryOptions());
  const failure = useKeptFailure(error, isFetching);
  const isOnPage = useIsOnPage();
  const address = addressOf(session);

  const tryAgain = (): void => {
    if (isFetching) {
      return;
    }
    void refetch().then((answer) => {
      if (answer.data !== undefined && isOnPage()) {
        focusPageTitle();
      }
    });
  };

  return (
    <section>
      <PageTitle>{t("account.title")}</PageTitle>
      {session === undefined ? (
        <SessionStatus failure={failure} failedTimes={errorUpdateCount} isAsking={isFetching} onTryAgain={tryAgain} />
      ) : null}
      {address === undefined ? null : (
        <>
          <AccountPair email={address} />
          <WaysInSection email={address} googleResult={{ value: google, onRead: onGoogleRead }} />
        </>
      )}
    </section>
  );
};
