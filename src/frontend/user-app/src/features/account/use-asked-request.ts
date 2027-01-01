import { useState } from "react";
import { toRequestDisplayState } from "@/api";
import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import { toFormProblem } from "./form-texts";
import type { AccountPage } from "./form-texts";
import { useProblemProps } from "./use-form-request";

/**
 * What a status block knows of a request that a page or a section asks on its own, with no press of the user: the
 * session of the account page, the ways in of its section, and the pending sign-up of the consent page.
 */
export interface AskedRequest {
  /**
   * The error the last request ended with, kept while it is asked again; `undefined` while no request has failed.
   */
  readonly failure: Error | undefined;

  /** How many of the requests have failed so far: the alert key of the problem. */
  readonly failedTimes: number;

  /** Whether a request runs. */
  readonly isAsking: boolean;
}

/**
 * The key of the text a status block shows while its request runs, in the `account` translation files.
 */
export type CheckingKey = "account.checking" | "waysIn.checking" | "googleSignUp.checking";

/**
 * Keeps the error of a query while the query asks again. A query that failed with no answer loses its error as
 * soon as it is asked again, and the block would fall back to its first look and drop the button that has keyboard
 * focus. The kept error is dropped when the query rests without one.
 *
 * @param error - The error the query holds now, or `null`.
 * @param isAsking - Whether a request of the query runs.
 * @returns The error the query holds now, else the last one while a request runs, else `undefined`.
 */
export const useKeptFailure = (error: Error | null, isAsking: boolean): Error | undefined => {
  const [kept, setKept] = useState<Error>();
  const failure = error ?? (isAsking ? kept : undefined);

  if (failure !== kept) {
    setKept(failure);
  }
  return failure;
};

/**
 * Builds the two props of the form message of a status block, in the active language: the checking text while the
 * answer is not known or is asked again, and else the problem of the failed request. The problem is the shared text
 * of the request kind, with the trace id line when the server sent a trace id; an aborted request is shown as a
 * failed one, so the block never waits without a way on. Neither the title nor the detail of a problem is shown.
 * While the request is asked again, the trace id line of the failure stays under the checking text, so the button
 * "Try again" under the message keeps its place.
 *
 * @param asked - What the block knows of the request.
 * @param page - The page of the texts.
 * @param checkingKey - The key of the checking text.
 * @returns The props of the form message.
 */
export const useAskedMessage = (
  { failure, failedTimes, isAsking }: AskedRequest,
  page: AccountPage,
  checkingKey: CheckingKey,
): FormMessageProps => {
  const { t } = useTranslation("account");
  const problemProps = useProblemProps();
  const shown = failure === undefined ? undefined : toRequestDisplayState(failure, "failed");
  const formProblem = shown === undefined ? undefined : toFormProblem(shown, page);
  const problem = formProblem === undefined ? undefined : problemProps(formProblem, failedTimes);

  return problem === undefined || isAsking
    ? { status: { tone: "progress", text: t(checkingKey), traceIdLine: problem?.traceIdLine } }
    : { problem };
};
