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
 * ready, and the shared request texts for the four kinds of a failed request.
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
  };
  return messages[kind];
};

/**
 * The props of {@link StatusBlock}.
 */
interface StatusBlockProps {
  /** The last answer about the service, or `undefined` while there is none. */
  readonly answer: StatusAnswer | undefined;

  /** Whether a request for the status runs. */
  readonly isAsking: boolean;

  /** Asks for the status again. */
  readonly onTryAgain: () => void;
}

/**
 * The status block: the dot and the message, then the trace id line and "Try again" when the state is a failure.
 * Checking and ready are a `status` region; not ready and a failed request are an `alert`. The region holds the
 * message only: the dot is hidden from assistive technology, and the trace id line and the button are outside it.
 * While a request runs the button is disabled.
 *
 * @param props - The last answer, whether a request runs, and the "Try again" action.
 * @returns The status block.
 */
const StatusBlock = ({ answer, isAsking, onTryAgain }: StatusBlockProps) => {
  const { t } = useTranslation();
  const kind = answer?.kind ?? "checking";
  const message = useStatusMessage(kind);
  const isCalm = kind === "checking" || kind === "ready";
  const role = isCalm ? "status" : "alert";

  return (
    <div className={styles["status"]}>
      <div className={styles["line"]}>
        <span className={styles["dot"]} data-tone={isCalm ? kind : "problem"} aria-hidden="true" />
        <p key={role} className={styles["message"]} role={role}>
          {message}
        </p>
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

  return (
    <section>
      <PageTitle>{t("title")}</PageTitle>
      <p className={styles["sentence"]}>{t("sentence")}</p>
      <StatusBlock answer={answer} isAsking={query.isFetching} onTryAgain={tryAgain} />
    </section>
  );
};
