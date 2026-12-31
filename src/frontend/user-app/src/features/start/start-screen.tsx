import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { serviceStatusQueryOptions, toRequestDisplayState } from "@/api";
import type { RequestDisplayState } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { PageTitle, PrimaryButton } from "@/shared/ui";
import styles from "./start-screen.module.css";
import { useAbortReask } from "./use-abort-reask";

/**
 * The last answer about the service: the backend's own answer (`ready` or `not-ready`), or the kind of a failed
 * request with the server's trace id when it sent one.
 */
interface StatusAnswer {
  /** What the answer says. */
  readonly kind: "ready" | "not-ready" | Exclude<RequestDisplayState["kind"], "none">;

  /** The trace id of a failed request, when the server sent one. */
  readonly traceId?: string;
}

/**
 * What the status line shows: `checking` while there is no answer at all, else the kind of the last answer.
 */
type StatusKind = "checking" | StatusAnswer["kind"];

const answerOf = (
  readiness: "Ready" | "NotReady" | undefined,
  failure: RequestDisplayState,
): StatusAnswer | undefined => {
  if (failure.kind !== "none") {
    return failure;
  }
  if (readiness === undefined) {
    return undefined;
  }
  return { kind: readiness === "Ready" ? "ready" : "not-ready" };
};

const isSameAnswer = (answer: StatusAnswer, other: StatusAnswer | undefined): boolean =>
  answer.kind === other?.kind && answer.traceId === other.traceId;

/**
 * Keeps the last answer while a later request runs, so the status line does not jump back to "checking" after a
 * first answer: a query that failed with no data loses its error as soon as it is asked again.
 *
 * @param answer - The answer the query holds now, or `undefined` while it holds none.
 * @returns The answer the query holds now, else the last one it held, else `undefined`.
 */
const useLastAnswer = (answer: StatusAnswer | undefined): StatusAnswer | undefined => {
  const [lastAnswer, setLastAnswer] = useState(answer);
  if (answer !== undefined && !isSameAnswer(answer, lastAnswer)) {
    setLastAnswer(answer);
  }
  return answer ?? lastAnswer;
};

/**
 * Picks the text of a state of the status line by its key: the screen's own texts for checking, ready and not
 * ready, and the shared request texts for the four kinds of a failed request. The kind `problem` shows the text of
 * `failed`, because the status request has no problem code of its own.
 *
 * @param kind - The state of the status line.
 * @returns The text in the active language.
 */
const useStatusMessage = (kind: StatusKind): string => {
  const { t: startText } = useTranslation("start");
  const { t: commonText } = useTranslation();
  const messages: Record<StatusKind, string> = {
    checking: startText("status.checking"),
    ready: startText("status.ready"),
    "not-ready": startText("status.notReady"),
    failed: commonText("request.failed"),
    offline: commonText("request.offline"),
    "timed-out": commonText("request.timedOut"),
    "invalid-response": commonText("request.invalidResponse"),
    problem: commonText("request.failed"),
  };
  return messages[kind];
};

/**
 * The props of {@link StatusBlock}.
 */
interface StatusBlockProps {
  /** The last answer about the service, or `undefined` while there is none. */
  readonly answer: StatusAnswer | undefined;

  /** When the query got its last answer, as the query's own time stamp; it changes with every new answer. */
  readonly answeredAt: number;

  /** Whether a request for the status runs. */
  readonly isAsking: boolean;

  /** Asks for the status again. */
  readonly onTryAgain: () => void;
}

/**
 * The status block: the dot and the message, then the trace id line and "Try again" when the state is a failure.
 * Checking and ready are shown in a `status` region; not ready and a failed request are shown in an `alert`. A
 * region holds the message only: the dot is hidden from assistive technology, and the trace id line and the button
 * are outside it.
 *
 * The `status` region is one element for the whole life of the screen and is empty in a failure state, so the
 * ready text that follows "Try again" is a change inside a region that is already on the page, which a screen reader
 * announces. The `alert` is a new element for every new answer, so a failure that comes back with the same text is
 * announced again; a language change keeps the element. While a request runs the block is marked with `aria-busy`
 * and the button is disabled.
 *
 * @param props - The last answer, when it came, whether a request runs, and the "Try again" action.
 * @returns The status block.
 */
const StatusBlock = ({ answer, answeredAt, isAsking, onTryAgain }: StatusBlockProps) => {
  const { t } = useTranslation();
  const kind = answer?.kind ?? "checking";
  const message = useStatusMessage(kind);
  const isCalm = kind === "checking" || kind === "ready";

  return (
    <div className={styles["status"]} aria-busy={isAsking}>
      <div className={styles["line"]}>
        <span className={styles["dot"]} data-tone={isCalm ? kind : "problem"} aria-hidden="true" />
        <div className={styles["texts"]}>
          <p className={styles["message"]} role="status">
            {isCalm ? message : null}
          </p>
          {isCalm ? null : (
            <p key={answeredAt} className={styles["message"]} role="alert">
              {message}
            </p>
          )}
        </div>
      </div>
      {answer?.traceId === undefined ? null : (
        <p className={styles["trace"]}>{t("request.traceId", { traceId: answer.traceId })}</p>
      )}
      {isCalm ? null : (
        <PrimaryButton className={styles["retry"]} disabled={isAsking} onClick={onTryAgain}>
          {t("request.tryAgain")}
        </PrimaryButton>
      )}
    </div>
  );
};

/**
 * The start screen at `/`: the title, one sentence that says what the product is, and one status line about the
 * service. The screen asks the backend for the service status once, through the api module's query options, and
 * shows one of four states: checking while there is no answer, ready, not ready, and a failed request in one of the
 * shared mapper's four kinds. Not ready is an answer, not an error. The last two states show "Try again", and the
 * server's trace id when it sent one. Every text comes from the translation files by its key: the screen's own from
 * the `start` namespace and the request texts from `common`. The title and the detail of a problem never reach the
 * page. An aborted request is not a failure: the screen stays on checking and asks again once; when that request is
 * aborted too, it shows the failed kind. After a first answer the message stays while a later request runs.
 *
 * @returns The section with the title, the sentence and the status block.
 */
export const StartScreen = () => {
  const { t } = useTranslation("start");
  const query = useQuery(serviceStatusQueryOptions());
  const { gaveUp, tryAgain } = useAbortReask(query);
  const failure = toRequestDisplayState(query.error, gaveUp ? "failed" : "none");
  const answer = useLastAnswer(answerOf(query.data?.status, failure));
  const answeredAt = Math.max(query.dataUpdatedAt, query.errorUpdatedAt);

  return (
    <section>
      <PageTitle>{t("title")}</PageTitle>
      <p className={styles["sentence"]}>{t("sentence")}</p>
      <StatusBlock answer={answer} answeredAt={answeredAt} isAsking={query.isFetching} onTryAgain={tryAgain} />
    </section>
  );
};
