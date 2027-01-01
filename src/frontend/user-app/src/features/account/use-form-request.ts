import { useRef, useState } from "react";
import { toRequestDisplayState } from "@/api";
import type { ProblemCode, RequestDisplayState } from "@/api";
import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import { fieldErrorsOfPage, toFormProblem } from "./form-texts";
import type { AccountPage, FormProblem, PageFieldErrors } from "./form-texts";

/**
 * How a request of a form ended, for the screen to act on: `ok` with what the call answered; `fieldErrors` when the
 * server refused a value of a field of the page, with the server's errors by field, the first it named for each
 * field of the page; `problem` with the code of any other refusal; and `failed` for a request that got no answer
 * the app can use. The hook has already put the message of each outcome into the form message.
 *
 * @typeParam Data - What the call answers.
 */
export type FormRequestOutcome<Data> =
  | { readonly kind: "ok"; readonly data: Data }
  | { readonly kind: "fieldErrors"; readonly errors: PageFieldErrors["errors"]; readonly traceId?: string }
  | { readonly kind: "problem"; readonly code: ProblemCode }
  | { readonly kind: "failed" };

/**
 * The key of a text a form shows while its request runs, in the `account` translation files: the sending text of
 * every form, or a text of the form's own. A form that needs another progress text adds its key here.
 */
export type ProgressKey = "form.sending" | "google.opening";

/**
 * The key of a text a form shows after a request that went well, in the `account` translation files. A form that
 * needs another result text adds its key here.
 */
export type SuccessKey =
  | "inbox.verifySent"
  | "inbox.resetSent"
  | "waysIn.passwordAdded"
  | "waysIn.passwordRemoved"
  | "waysIn.googleDisconnected";

/**
 * What {@link useFormRequest} gives a form.
 */
export interface FormRequest {
  /**
   * Starts a call and shows how it runs and ends. `run` starts the call; the hook takes no field value. The text of
   * the success key is written into the status element when the call went well; the status element stays empty
   * without a key. A `send` while a call runs starts nothing and answers `undefined`.
   */
  readonly send: <Data>(
    run: () => Promise<Data>,
    successKey?: SuccessKey,
  ) => Promise<FormRequestOutcome<Data> | undefined>;

  /** Whether a call runs. */
  readonly isSending: boolean;

  /** The two props of the form message, with every text in the active language. */
  readonly message: FormMessageProps;

  /**
   * The problem of the last call as the form message shows it, kept while the next call runs. Its trace id line may
   * stay under the progress text, for a part whose button is under the message. Nothing when the call had none.
   */
  readonly lastProblem: FormMessageProps["problem"];

  /**
   * What the message of the last call says: the key of its success text, or the code of the problem. Nothing at rest,
   * while a call runs and after a call that got no answer with a code.
   */
  readonly claim: SuccessKey | ProblemCode | undefined;

  /** Removes the message. A call that runs keeps running, with its progress text. */
  readonly clear: () => void;

  /**
   * Runs a submit of the form, the same way for every form. While a call runs it does nothing. Otherwise
   * `showErrors` shows the error lines of the browser's checks and tells whether a field failed: a failed check
   * removes the old message and starts nothing, and a passed check runs `start`, which sends the request.
   */
  readonly submit: (showErrors: () => boolean, start: () => void) => void;
}

/**
 * What the hook keeps between renders: codes and the key of the success text, and no value of a field.
 */
interface RequestState {
  /** Whether a call runs. */
  readonly isSending: boolean;

  /** The key of the success text of the last call that went well, when the screen passed one. */
  readonly successKey: SuccessKey | undefined;

  /** The display state of the last call's error, kept while the next call runs. */
  readonly display: RequestDisplayState;

  /** How many calls have failed so far: the alert key of the problem. */
  readonly alertKey: number;
}

const atRest: RequestState = { isSending: false, successKey: undefined, display: { kind: "none" }, alertKey: 0 };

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
  const { errors } = fieldErrorsOfPage(display, page);
  if (Object.keys(errors).length === 0) {
    return { kind: "failed" };
  }
  return display.traceId === undefined
    ? { kind: "fieldErrors", errors }
    : { kind: "fieldErrors", errors, traceId: display.traceId };
};

/**
 * Gives the one way a problem becomes the `problem` prop of the form message, in the active language: the text of
 * its key from the translation files the problem names, the alert key, and the trace id line through the shared
 * text `request.traceId` when the problem has a trace id. Every part of the feature that shows a problem in a form
 * message builds the prop with it.
 *
 * @returns A function from the keys of a problem and its alert key to the `problem` prop of the form message.
 */
export const useProblemProps = (): ((
  problem: FormProblem,
  alertKey: number,
) => NonNullable<FormMessageProps["problem"]>) => {
  const { t: accountText } = useTranslation("account");
  const { t: commonText } = useTranslation();

  return ({ text, traceIdLine }, alertKey) => ({
    text: text.namespace === "account" ? accountText(text.key) : commonText(text.key),
    alertKey,
    traceIdLine: traceIdLine === undefined ? undefined : commonText("request.traceId", traceIdLine),
  });
};

/**
 * Builds the two props of the form message from the hook's state, in the active language: the progress text while
 * a call runs, the problem of a call that went wrong, or the success text of a call that went well.
 *
 * @param state - The hook's state.
 * @param page - The page of the texts.
 * @param progressKey - The key of the text shown while a call runs.
 * @returns The props of the form message, empty at rest, and the problem of the last call.
 */
const useMessage = (
  state: RequestState,
  page: AccountPage,
  progressKey: ProgressKey,
): Pick<FormRequest, "message" | "lastProblem"> => {
  const { t } = useTranslation("account");
  const problemProps = useProblemProps();
  const formProblem = toFormProblem(state.display, page);
  const lastProblem = formProblem === undefined ? undefined : problemProps(formProblem, state.alertKey);

  if (state.isSending) {
    return { message: { status: { tone: "progress", text: t(progressKey) } }, lastProblem };
  }
  if (lastProblem !== undefined) {
    return { message: { problem: lastProblem }, lastProblem };
  }
  if (state.successKey !== undefined) {
    return { message: { status: { tone: "success", text: t(state.successKey) } }, lastProblem };
  }
  return { message: {}, lastProblem };
};

/**
 * The one way an account form runs a request and shows it. While the call runs the form message holds the progress
 * text, which is the sending text unless the form names one of its own; after it, the success text the screen
 * named, or the problem: the text of a problem code the page knows, else the shared text of the request kind, with
 * the trace id line when the server sent a trace id. Every failure gets a new alert key, so the same problem twice
 * in a row is announced twice. A new `send` removes the message of the last one. The server's field errors are in
 * the outcome of `send` and in no state of the hook: the form shows them on its fields. A field error for a field
 * the page does not have is shown as the failed text.
 *
 * The hook keeps codes and keys only and reads every text at render, so a message follows a language change. It
 * takes a function that starts the call and never a value of a field, so no password reaches its state or a message,
 * and it shows no text of the server.
 *
 * @param page - The page of the form, which picks the texts and names the fields a field error may belong to.
 * @param progressKey - The key of the text shown while a call runs; the sending text when absent.
 * @returns `send`, whether a call runs, the props of the form message, the last problem, what the message says,
 * `clear` and `submit`.
 */
export const useFormRequest = (page: AccountPage, progressKey: ProgressKey = "form.sending"): FormRequest => {
  const [state, setState] = useState(atRest);
  const isRunningRef = useRef(false);
  const { message, lastProblem } = useMessage(state, page, progressKey);
  const code = state.display.kind === "problem" ? state.display.code : undefined;
  const claim = state.isSending ? undefined : (code ?? state.successKey);

  const send: FormRequest["send"] = async (run, successKey) => {
    if (isRunningRef.current) {
      return undefined;
    }
    isRunningRef.current = true;
    setState(({ alertKey, display }) => ({ ...atRest, isSending: true, alertKey, display }));
    try {
      const data = await run();
      setState(({ alertKey }) => ({ ...atRest, successKey, alertKey }));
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

  const submit: FormRequest["submit"] = (showErrors, start) => {
    if (state.isSending) {
      return;
    }
    if (showErrors()) {
      clear();
      return;
    }
    start();
  };

  return { send, isSending: state.isSending, message, lastProblem, claim, clear, submit };
};
