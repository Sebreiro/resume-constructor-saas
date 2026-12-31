import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { sessionQueryOptions, toRequestDisplayState } from "@/api";
import type { SessionResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { FormMessage, PageTitle, PrimaryButton, focusPageTitle } from "@/shared/ui";
import type { FormMessageProps } from "@/shared/ui";
import styles from "./account-screen.module.css";
import { toFormProblem } from "./form-texts";

/**
 * What the status block knows of the session request.
 */
interface SessionAsk {
  /**
   * The error the last session request ended with, kept while the session is asked again; `undefined` while no
   * request has failed.
   */
  readonly failure: Error | undefined;

  /** How many session requests have failed so far: the alert key of the problem. */
  readonly failedTimes: number;

  /** Whether a session request runs. */
  readonly isAsking: boolean;
}

/**
 * The props of {@link SessionStatus}: what it knows of the session request, and the "Try again" action.
 */
interface SessionStatusProps extends SessionAsk {
  /** Asks the session again. */
  readonly onTryAgain: () => void;
}

/**
 * The props of {@link TryAgainButton}.
 */
interface TryAgainButtonProps {
  /** Whether a session request runs, so a press starts nothing. */
  readonly isWaiting: boolean;

  /** Called for a press. */
  readonly onPress: () => void;
}

/**
 * The props of {@link AccountPair}.
 */
interface AccountPairProps {
  /** The e-mail address of the account, as the session answer holds it. */
  readonly email: string;
}

/**
 * Keeps the error of the session query while the query asks again. A query that failed with no answer loses its
 * error as soon as it is asked again, and the page would fall back to its first look and drop the button that has
 * keyboard focus. The kept error is dropped when the query rests without one.
 *
 * @param error - The error the query holds now, or `null`.
 * @param isAsking - Whether a request of the query runs.
 * @returns The error the query holds now, else the last one while a request runs, else `undefined`.
 */
const useKeptFailure = (error: Error | null, isAsking: boolean): Error | undefined => {
  const [kept, setKept] = useState<Error>();
  const failure = error ?? (isAsking ? kept : undefined);

  if (failure !== kept) {
    setKept(failure);
  }
  return failure;
};

/**
 * Builds the two props of the form message of the status block, in the active language: the checking text while
 * the session is not known or is asked again, and else the problem of the failed request. The problem is the shared
 * text of the request kind, with the trace id line when the server sent a trace id; an aborted request is shown as
 * a failed one, so the page never waits without a way on. Neither the title nor the detail of a problem is shown.
 *
 * @param ask - What the status block knows of the session request.
 * @returns The props of the form message.
 */
const useSessionMessage = ({ failure, failedTimes, isAsking }: SessionAsk): FormMessageProps => {
  const { t: accountText } = useTranslation("account");
  const { t: commonText } = useTranslation();
  const shown = failure === undefined || isAsking ? undefined : toRequestDisplayState(failure, "failed");
  const problem = shown === undefined ? undefined : toFormProblem(shown, "account");

  if (problem === undefined) {
    return { status: { tone: "progress", text: accountText("account.checking") } };
  }
  const text = problem.text.namespace === "account" ? accountText(problem.text.key) : commonText(problem.text.key);
  const traceIdLine = problem.traceIdLine && commonText("request.traceId", problem.traceIdLine);

  return { problem: { text, alertKey: failedTimes, traceIdLine } };
};

/**
 * The button "Try again" of the status block, with the shared text. While a session request runs it is marked with
 * `aria-disabled` and not disabled, so keyboard focus stays on it.
 *
 * @param props - Whether a session request runs, and the action of a press.
 * @returns The primary button, 16 px under the form message.
 */
const TryAgainButton = ({ isWaiting, onPress }: TryAgainButtonProps) => {
  const { t } = useTranslation();

  return (
    <PrimaryButton className={styles["retry"]} aria-disabled={isWaiting} onClick={onPress}>
      {t("request.tryAgain")}
    </PrimaryButton>
  );
};

/**
 * The status block of the account page, shown while the page has no session answer. While the session is not
 * known it holds one status line with the checking text. After a session request failed it holds the problem as an
 * alert, the trace id line when there is one, and the button "Try again". While the session is asked again the
 * block is marked with `aria-busy`, the status line holds the checking text and the old problem is gone; the button
 * stays and waits. A problem that comes back is a new alert element, so it is announced again.
 *
 * @param props - What the block knows of the session request, and the "Try again" action.
 * @returns The block with the form message and, after a failure, the button.
 */
const SessionStatus = ({ onTryAgain, ...ask }: SessionStatusProps) => {
  const message = useSessionMessage(ask);
  const hasFailed = ask.failure !== undefined;

  return (
    <div className={styles["status"]} aria-busy={ask.isAsking}>
      <FormMessage {...message} />
      {hasFailed ? <TryAgainButton isWaiting={ask.isAsking} onPress={onTryAgain} /> : null}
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
 * because the button has left. With a signed-in answer the page shows the e-mail address of the account and
 * nothing else of it. With a signed-out answer it shows the title only: the guard of the route moves a visitor to
 * the sign-in page. While the session is asked again with an answer on the page, the page keeps what it shows.
 *
 * @returns The section with the title and the status block or the pair.
 */
export const AccountScreen = () => {
  const { t } = useTranslation("account");
  const { data: session, error, errorUpdateCount, isFetching, refetch } = useQuery(sessionQueryOptions());
  const failure = useKeptFailure(error, isFetching);
  const address = addressOf(session);

  const tryAgain = (): void => {
    if (isFetching) {
      return;
    }
    void refetch().then((answer) => {
      if (answer.data !== undefined) {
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
      {address === undefined ? null : <AccountPair email={address} />}
    </section>
  );
};
