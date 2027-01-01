import type { ProblemCode, RequestDisplayState } from "@/api";
import type { FieldError } from "./field-error";

/**
 * The key of the text of a request that failed, in the shared (`common`) translation files.
 */
export type RequestKey = "request.failed" | "request.offline" | "request.timedOut" | "request.invalidResponse";

/**
 * What a page tells the shared form parts of itself: the fields it has, and its own texts for problem codes.
 *
 * @typeParam Field - The fields of the page.
 * @typeParam OwnText - What the page gives for a text of its own: a finished text, unless it says otherwise.
 */
export interface PageProblems<Field extends string, OwnText = string> {
  /**
   * The fields of the page, by the names of the members of its request body: the server names a field error by them.
   */
  readonly fields: readonly Field[];

  /**
   * Gives the page's own text of a problem code, and nothing for a code the page has no text for. It is asked at
   * every render, so a shown text follows a language change.
   */
  readonly problemText: (code: ProblemCode) => OwnText | undefined;
}

/**
 * What a form shows for a request that went wrong: a text of the page, or the key of a shared request text, and the
 * trace id line when it has one.
 *
 * @typeParam OwnText - What the page gives for a text of its own.
 */
export interface FormProblem<OwnText = string> {
  /** The text of the page, or the key of the shared text and the translation files that hold it. */
  readonly text: OwnText | { readonly namespace: "common"; readonly key: RequestKey };

  /** The values of the trace id line, the text `request.traceId` of the shared files; there is no line when absent. */
  readonly traceIdLine?: { readonly traceId: string };
}

/**
 * The field errors of a refused request, as one page reads them.
 *
 * @typeParam Field - The fields of the page.
 */
export interface PageFieldErrors<Field extends string> {
  /** The server's error of each field of the page that has one: the first the server named for the field. */
  readonly errors: Readonly<Partial<Record<Field, FieldError>>>;

  /** Whether the server named a field the page does not have, which no field of the page can show. */
  readonly hasOtherField: boolean;
}

const requestKeys: Readonly<Record<"failed" | "offline" | "timed-out" | "invalid-response", RequestKey>> = {
  failed: "request.failed",
  offline: "request.offline",
  "timed-out": "request.timedOut",
  "invalid-response": "request.invalidResponse",
};

/**
 * A display state that holds an error: every kind but `none`.
 */
type ErrorState = Exclude<RequestDisplayState, { readonly kind: "none" }>;

/**
 * Builds the problem of a shared request text: the text, and the trace id line when the state holds a trace id.
 * It is the one place that builds a trace id line.
 *
 * @param key - The key of the request text.
 * @param state - The display state of the request's error.
 * @returns The problem.
 */
const requestProblem = (key: RequestKey, { traceId }: ErrorState): FormProblem<never> => {
  const text = { namespace: "common", key } as const;
  return traceId === undefined ? { text } : { text, traceIdLine: { traceId } };
};

/**
 * Builds the failed text for a request the page has no text of its own for: a problem code with no text on the
 * page, a refused request with no field error, and a field error for a field the page does not have. The trace id
 * line is under it when the server sent a trace id.
 *
 * @param state - The display state of the request's error.
 * @returns The problem.
 */
const failedProblem = (state: ErrorState): FormProblem<never> => requestProblem("request.failed", state);

/**
 * Reads the field errors of a refused request for one page. Only a request the server refused for its values holds
 * field errors; every other state gives none.
 *
 * @typeParam Field - The fields of the page.
 * @param state - The display state of the request's error.
 * @param fields - The fields of the page that sent the request.
 * @returns The first error of each field of the page, and whether the server named a field the page does not have.
 */
export const fieldErrorsOfPage = <Field extends string>(
  state: RequestDisplayState,
  fields: readonly Field[],
): PageFieldErrors<Field> => {
  const errors: Partial<Record<Field, FieldError>> = {};
  if (state.kind !== "problem" || state.code !== "ValidationFailed") {
    return { errors, hasOtherField: false };
  }
  const named = state.fieldErrors.map(({ field, ...error }) => ({
    own: fields.find((name) => name === field),
    error,
  }));
  for (const { own, error } of named) {
    if (own !== undefined) {
      errors[own] ??= error;
    }
  }
  return { errors, hasOtherField: named.some(({ own }) => own === undefined) };
};

const refusedProblem = (state: ErrorState, fields: readonly string[]): FormProblem<never> | undefined => {
  const { errors, hasOtherField } = fieldErrorsOfPage(state, fields);
  return hasOtherField || Object.keys(errors).length === 0 ? failedProblem(state) : undefined;
};

/**
 * Turns the display state of a request's error into what the form message shows. A problem code the page has a text
 * for gives that text and never a trace id line. A refused request gives nothing when every field error belongs to a
 * field of the page, because the fields show them, and the failed text otherwise: with no field error at all, and
 * with a field error for a field the page does not have. A problem code with no text on the page gives the failed
 * text too. Each of the four request kinds gives its shared text; a problem code the app does not know arrives as
 * the failed kind and is shown so. Wherever the result is one of the four request texts, the failed text of a
 * problem among them, it has the trace id line when the state holds a trace id, and no line otherwise. The result
 * never holds the title or the detail of a problem: the display state holds neither.
 *
 * @typeParam OwnText - What the page gives for a text of its own.
 * @param state - The display state of the request's error.
 * @param page - The fields and the texts of the page that shows the message.
 * @returns The problem, or nothing when the form message shows no problem.
 */
export const toFormProblem = <OwnText>(
  state: RequestDisplayState,
  { fields, problemText }: PageProblems<string, OwnText>,
): FormProblem<OwnText> | undefined => {
  if (state.kind === "none") {
    return undefined;
  }
  if (state.kind !== "problem") {
    return requestProblem(requestKeys[state.kind], state);
  }
  if (state.code === "ValidationFailed") {
    return refusedProblem(state, fields);
  }
  const text = problemText(state.code);
  return text === undefined ? failedProblem(state) : { text };
};
