import { useRef, useState } from "react";
import { toRequestDisplayState } from "@/api";
import type { ProblemCode, RequestDisplayState } from "@/api";
import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import { fieldErrorsOfPage, toFormProblem } from "./form-texts";
import type { AccountPage, PageFieldErrors } from "./form-texts";

/**
 * How a request of a form ended, for the screen to act on: `ok` with what the call answered; `fieldErrors` when the
 * server refused a value of a field of the page, which the hook gives as `fieldErrors`; `problem` with the code of
 * any other refusal; and `failed` for a request that got no answer the app can use. The hook has already put the
 * message of each outcome into the form message.
 *
 * @typeParam Data - What the call answers.
 */
export type FormRequestOutcome<Data> =
  | { readonly kind: "ok"; readonly data: Data }
  | { readonly kind: "fieldErrors" }
  | { readonly kind: "problem"; readonly code: ProblemCode }
  | { readonly kind: "failed" };

/**
 * What {@link useFormRequest} gives a form.
 */
export interface FormRequest {
  /**
   * Starts a call and shows how it runs and ends. `run` starts the call; the hook takes no field value. The success
   * text, finished, is written into the status element when the call went well; the status element stays empty
   * without one. A `send` while a call runs starts nothing and answers `undefined`.
   */
  readonly send: <Data>(
    run: () => Promise<Data>,
    successText?: string,
  ) => Promise<FormRequestOutcome<Data> | undefined>;

  /** Whether a call runs. */
  readonly isSending: boolean;

  /** The two props of the form message, with every text in the active language. */
  readonly message: FormMessageProps;

  /** The server's field errors of the last call, by field: the first the server named for each field of the page. */
  readonly fieldErrors: PageFieldErrors["errors"];

  /** Removes the message and the field errors. A call that runs keeps running, with its sending text. */
  readonly clear: () => void;
}

/**
 * What the hook keeps between renders: codes and the success text the screen passed, and no value of a field.
 */
interface RequestState {
  /** Whether a call runs. */
  readonly isSending: boolean;

  /** The success text of the last call that went well, when the screen passed one. */
  readonly successText: string | undefined;

  /** The display state of the last call's error. */
  readonly display: RequestDisplayState;

  /** How many calls have failed so far: the alert key of the problem. */
  readonly alertKey: number;
}

const atRest: RequestState = { isSending: false, successText: undefined, display: { kind: "none" }, alertKey: 0 };

const failedDisplay: RequestDisplayState = { kind: "failed" };

/**
 * Reads a rejected call as a display state. A rejection is always shown: an abort and a rejection with no error
 * are shown as a failed request, because the user started the call and waits for its answer.
 *
 * @param error - What the call rejected with.
 * @returns The display state, never the kind `none`.
 */
const displayOf = (error: unknown): RequestDisplayState => {
  const display = toRequestDisplayState(error, "failed");
  return display.kind === "none" ? failedDisplay : display;
};

const outcomeOf = (display: RequestDisplayState, page: AccountPage): FormRequestOutcome<never> => {
  if (display.kind !== "problem") {
    return { kind: "failed" };
  }
  if (display.code !== "ValidationFailed") {
    return { kind: "problem", code: display.code };
  }
  const hasFieldError = Object.keys(fieldErrorsOfPage(display, page).errors).length > 0;
  return { kind: hasFieldError ? "fieldErrors" : "failed" };
};

/**
 * Builds the two props of the form message from the hook's state, in the active language: the sending text while a
 * call runs, the problem of a call that went wrong, or the success text of a call that went well.
 *
 * @param state - The hook's state.
 * @param page - The page of the texts.
 * @returns The props of the form message; empty at rest.
 */
const useMessage = (state: RequestState, page: AccountPage): FormMessageProps => {
  const { t: accountText } = useTranslation("account");
  const { t: commonText } = useTranslation();
  const problem = toFormProblem(state.display, page);

  if (state.isSending) {
    return { status: { tone: "progress", text: accountText("form.sending") } };
  }
  if (problem !== undefined) {
    const { text, traceIdLine } = problem;
    return {
      problem: {
        text: text.namespace === "account" ? accountText(text.key) : commonText(text.key),
        alertKey: state.alertKey,
        traceIdLine: traceIdLine === undefined ? undefined : commonText("request.traceId", traceIdLine),
      },
    };
  }
  return state.successText === undefined ? {} : { status: { tone: "success", text: state.successText } };
};

/**
 * The one way an account form runs a request and shows it. While the call runs the form message holds the sending
 * text; after it, the success text the screen passed, or the problem: the text of a problem code the page knows,
 * else the shared text of the request kind, with the trace id line when the server sent a trace id. Every failure
 * gets a new alert key, so the same problem twice in a row is announced twice. A new `send` removes the message and
 * the field errors of the last one. A field error for a field the page does not have is shown as the failed text.
 *
 * The hook keeps codes only and reads every text at render, so a message follows a language change; the success
 * text is the screen's finished text and stays as it was passed. It takes a function that starts the call and never
 * a value of a field, so no password reaches its state or a message, and it shows no text of the server.
 *
 * @param page - The page of the form, which picks the texts and names the fields a field error may belong to.
 * @returns `send`, whether a call runs, the props of the form message, the server's field errors and `clear`.
 */
export const useFormRequest = (page: AccountPage): FormRequest => {
  const [state, setState] = useState(atRest);
  const isRunningRef = useRef(false);
  const message = useMessage(state, page);

  const send: FormRequest["send"] = async (run, successText) => {
    if (isRunningRef.current) {
      return undefined;
    }
    isRunningRef.current = true;
    setState(({ alertKey }) => ({ ...atRest, isSending: true, alertKey }));
    try {
      const data = await run();
      setState(({ alertKey }) => ({ ...atRest, successText, alertKey }));
      return { kind: "ok", data };
    } catch (error: unknown) {
      const display = displayOf(error);
      setState(({ alertKey }) => ({ ...atRest, display, alertKey: alertKey + 1 }));
      return outcomeOf(display, page);
    } finally {
      isRunningRef.current = false;
    }
  };

  const clear = (): void => {
    setState(({ alertKey, isSending }) => ({ ...atRest, isSending, alertKey }));
  };

  return {
    send,
    isSending: state.isSending,
    message,
    fieldErrors: fieldErrorsOfPage(state.display, page).errors,
    clear,
  };
};
