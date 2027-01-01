import styles from "./form-message.module.css";

/**
 * What the status element of a form message says: a request that runs, or a result that went well.
 */
export interface FormMessageStatus {
  /** `progress` while a request runs, `success` for a result that went well. */
  readonly tone: "progress" | "success";

  /** The text, in the active language. */
  readonly text: string;

  /**
   * The finished text of the trace id line of the answer before this request, for a block whose button is under the
   * message: the line keeps its place, so the button does not move while the request runs. There is no line when
   * absent.
   */
  readonly traceIdLine?: string | undefined;
}

/**
 * A problem a form message shows: an answer that went wrong.
 */
export interface FormMessageProblem {
  /** The text of the problem, in the active language. */
  readonly text: string;

  /** A number the screen raises for every new answer, so each answer is announced, the same text included. */
  readonly alertKey: number;

  /** The finished text of the trace id line under the problem; there is no line when absent. */
  readonly traceIdLine?: string | undefined;
}

/**
 * The props of {@link FormMessage}.
 */
export interface FormMessageProps {
  /** The waiting text or the good result; the status element is empty when absent. */
  readonly status?: FormMessageStatus | undefined;

  /** The problem; there is no alert when absent. With a problem the status element is empty. */
  readonly problem?: FormMessageProblem | undefined;
}

/**
 * The message of a form: what a request the user started is doing, and how it ended. The part holds no text of its
 * own: the screen passes every text, finished, and the part renders each one as text.
 *
 * The block always holds one `status` element, which is on the page for the whole life of a screen. While a request
 * runs it holds the waiting text with the muted dot, and a result that went well is written into the same element
 * with the green dot, so a screen reader announces both. A problem is shown in an `alert` beside it, with the red
 * dot, and the status element is empty then. The alert is a new element for every `alertKey`, so the same problem
 * twice in a row is announced twice. The trace id line sits under the alert and outside it, 4 px lower, and only
 * when the screen passes one. It may stay under the waiting text of the next request, outside the status element.
 *
 * At rest the status element is empty, and the block has no height and no margin, so it takes no room. With a
 * message the block sits 16 px under what is above it; the screen sets no gap of its own.
 *
 * @param props - The status and the problem.
 * @returns The block with the status element, the alert and the trace id line.
 */
export const FormMessage = ({ status, problem }: FormMessageProps) => {
  const calm = problem === undefined ? status : undefined;
  const traceIdLine = (problem ?? calm)?.traceIdLine;

  return (
    <div className={styles["message"]} data-filled={calm !== undefined || problem !== undefined}>
      <p className={styles["line"]} role="status" data-tone={calm?.tone}>
        {calm?.text}
      </p>
      {problem === undefined ? null : (
        <p key={problem.alertKey} className={styles["line"]} role="alert" data-tone="problem">
          {problem.text}
        </p>
      )}
      {traceIdLine === undefined ? null : <p className={styles["trace"]}>{traceIdLine}</p>}
    </div>
  );
};
