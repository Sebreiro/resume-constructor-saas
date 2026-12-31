import type { ReactNode } from "react";

/**
 * What the status element of a form message says: a request that runs, or a result that went well.
 */
export interface FormMessageStatus {
  /** `progress` while a request runs, `success` for a result that went well. */
  readonly tone: "progress" | "success";

  /** The text, in the active language. */
  readonly text: string;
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
 * The message of a form.
 *
 * @returns The block of the message.
 */
export const FormMessage: (props: FormMessageProps) => ReactNode = () => null;
