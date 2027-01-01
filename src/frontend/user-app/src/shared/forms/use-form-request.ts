import { useRef, useState } from "react";
import { toRequestDisplayState } from "@/api";
import type { ProblemCode, RequestDisplayState } from "@/api";
import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import { fieldErrorsOfPage, toFormProblem } from "./request-problem";
import type { FormProblem, PageFieldErrors, PageProblems } from "./request-problem";

/**
 * How a request of a form ended, for the screen to act on: `ok` with what the call answered; `fieldErrors` when the
 * server refused a value of a field of the page, with the server's errors by field, the first it named for each
 * field of the page; `problem` with the code of any other refusal; and `failed` for a request that got no answer
 * the app can use. The hook has already put the message of each outcome into the form message.
 *
 * @typeParam Data - What the call answers.
 * @typeParam Field - The fields of the page.
 */
export type FormRequestOutcome<Data, Field extends string> =
  | { readonly kind: "ok"; readonly data: Data }
  | { readonly kind: "fieldErrors"; readonly errors: PageFieldErrors<Field>["errors"]; readonly traceId?: string }
  | { readonly kind: "problem"; readonly code: ProblemCode }
  | { readonly kind: "failed" };

/**
 * What a form tells {@link useFormRequest}: the fields and the problem texts of its page, and the two texts of a
 * request. The form reads every text from its own translation files at each render.
 *
 * @typeParam Field - The fields of the page.
 * @typeParam SuccessKey - The names of the texts the form shows after a request that went well.
 */
export interface FormRequestPage<Field extends string, SuccessKey extends string> extends PageProblems<Field> {
  /** The text shown while a call runs, in the active language. */
  readonly progressText: string;

  /** Gives the text of a request that went well, in the active language, for the name `send` was given. */
  readonly successText: (key: SuccessKey) => string;
}

/**
 * What {@link useFormRequest} gives a form.
 *
 * @typeParam Field - The fields of the page.
 * @typeParam SuccessKey - The names of the texts the form shows after a request that went well.
 */
export interface FormRequest<Field extends string, SuccessKey extends string> {
  /**
   * Starts a call and shows how it runs and ends. `run` starts the call; the hook takes no field value. The text of
   * the success key is written into the status element when the call went well; the status element stays empty
   * without a key. A `send` while a call runs starts nothing and answers `undefined`.
   */
  readonly send: <Data>(
    run: () => Promise<Data>,
    successKey?: SuccessKey,
  ) => Promise<FormRequestOutcome<Data, Field> | undefined>;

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
interface RequestState<SuccessKey extends string> {
  /** Whether a call runs. */
  readonly isSending: boolean;

  /** The key of the success text of the last call that went well, when the screen passed one. */
  readonly successKey: SuccessKey | undefined;

  /** The display state of the last call's error, kept while the next call runs. */
  readonly display: RequestDisplayState;

  /** How many calls have failed so far: the alert key of the problem. */
  readonly alertKey: number;
}

const atRest: RequestState<never> = { isSending: false, successKey: undefined, display: { kind: "none" }, alertKey: 0 };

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

const outcomeOf = <Field extends string>(
  display: RequestDisplayState,
  fields: readonly Field[],
): FormRequestOutcome<never, Field> => {
  if (display.kind !== "problem") {
    return { kind: "failed" };
  }
  if (display.code !== "ValidationFailed") {
    return { kind: "problem", code: display.code };
  }
  const { errors } = fieldErrorsOfPage(display, fields);
  if (Object.keys(errors).length === 0) {
    return { kind: "failed" };
  }
  return display.traceId === undefined
    ? { kind: "fieldErrors", errors }
    : { kind: "fieldErrors", errors, traceId: display.traceId };
};

/**
 * Turns a problem and its alert key into the `problem` prop of the form message.
 *
 * @typeParam Problem - The problem as the page keeps it; one with finished texts when absent.
 */
export type ToProblemProps<Problem = FormProblem> = (
  problem: Problem,
  alertKey: number,
) => NonNullable<FormMessageProps["problem"]>;

/**
 * Gives the one way a problem becomes the `problem` prop of the form message, in the active language: the page's own
 * finished text or the shared request text, the alert key, and the trace id line through the shared text
 * `request.traceId` when the problem has a trace id. Every part that shows a problem in a form message builds the
 * prop with it.
 *
 * @returns A function from a problem and its alert key to the `problem` prop of the form message.
 */
export const useProblemProps = (): ToProblemProps => {
  const { t } = useTranslation();

  return ({ text, traceIdLine }, alertKey) => ({
    text: typeof text === "string" ? text : t(text.key),
    alertKey,
    traceIdLine: traceIdLine === undefined ? undefined : t("request.traceId", traceIdLine),
  });
};

/**
 * Builds the two props of the form message from the hook's state, in the active language: the progress text while
 * a call runs, the problem of a call that went wrong, or the success text of a call that went well.
 *
 * @param state - The hook's state.
 * @param page - The fields and the texts of the page.
 * @returns The props of the form message, empty at rest, and the problem of the last call.
 */
const useMessage = <Field extends string, SuccessKey extends string>(
  state: RequestState<SuccessKey>,
  page: FormRequestPage<Field, SuccessKey>,
): Pick<FormRequest<Field, SuccessKey>, "message" | "lastProblem"> => {
  const problemProps = useProblemProps();
  const formProblem = toFormProblem(state.display, page);
  const lastProblem = formProblem === undefined ? undefined : problemProps(formProblem, state.alertKey);

  if (state.isSending) {
    return { message: { status: { tone: "progress", text: page.progressText } }, lastProblem };
  }
  if (lastProblem !== undefined) {
    return { message: { problem: lastProblem }, lastProblem };
  }
  if (state.successKey !== undefined) {
    return { message: { status: { tone: "success", text: page.successText(state.successKey) } }, lastProblem };
  }
  return { message: {}, lastProblem };
};

/**
 * The one way a form runs a request and shows it. While the call runs the form message holds the progress text of
 * the form; after it, the success text the screen named, or the problem: the text of a problem code the page knows,
 * else the shared text of the request kind, with the trace id line when the server sent a trace id. Every failure
 * gets a new alert key, so the same problem twice in a row is announced twice. A new `send` removes the message of
 * the last one. The server's field errors are in the outcome of `send` and in no state of the hook: the form shows
 * them on its fields. A field error for a field the page does not have is shown as the failed text.
 *
 * The hook keeps codes and keys only and asks the page for every text at render, so a message follows a language
 * change. It takes a function that starts the call and never a value of a field, so no password reaches its state or
 * a message, and it shows no text of the server.
 *
 * @typeParam Field - The fields of the page.
 * @typeParam SuccessKey - The names of the texts the form shows after a request that went well.
 * @param page - The fields and the texts of the page of the form.
 * @returns `send`, whether a call runs, the props of the form message, the last problem, what the message says,
 * `clear` and `submit`.
 */
export const useFormRequest = <Field extends string, SuccessKey extends string>(
  page: FormRequestPage<Field, SuccessKey>,
): FormRequest<Field, SuccessKey> => {
  const [state, setState] = useState<RequestState<SuccessKey>>(atRest);
  const isRunningRef = useRef(false);
  const { message, lastProblem } = useMessage(state, page);
  const code = state.display.kind === "problem" ? state.display.code : undefined;
  const claim = state.isSending ? undefined : (code ?? state.successKey);

  const send: FormRequest<Field, SuccessKey>["send"] = async (run, successKey) => {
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
      return outcomeOf(display, page.fields);
    } finally {
      isRunningRef.current = false;
    }
  };

  const clear = (): void => {
    setState(({ alertKey, isSending }) => ({ ...atRest, isSending, alertKey }));
  };

  const submit: FormRequest<Field, SuccessKey>["submit"] = (showErrors, start) => {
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
