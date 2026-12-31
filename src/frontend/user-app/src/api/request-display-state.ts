import { ApiHttpError, ApiNetworkError, ApiTimeoutError, ApiValidationError, isAbortError } from "./errors";
import type { ApiFieldError } from "./errors";

/**
 * What a screen shows for a request's error, as codes: nothing; or the kind of the failure with the server's trace
 * id when it sent one; or the kind `problem`, with the server's problem code and its field errors. It holds no text.
 * The screen owns every sentence: it shows its own translated text for the kind, for a problem code and for a field
 * code, and it may show the trace id. A `problem` holds codes only and no trace id, because a screen shows none
 * under the text of a problem it knows. The state never holds the title or the detail of a problem, a response body,
 * a stack or validation details.
 */
export type RequestDisplayState =
  | { readonly kind: "none" }
  | {
      readonly kind: "failed" | "offline" | "timed-out" | "invalid-response";
      readonly traceId?: string;
    }
  | {
      readonly kind: "problem";
      readonly code: NonNullable<ApiHttpError["code"]>;
      readonly fieldErrors: readonly ApiFieldError[];
    };

/**
 * How {@link toRequestDisplayState} shows an abort: `none` shows nothing, because an abort is the caller's own
 * choice; `failed` shows the failed kind, for a screen whose one automatic re-ask after an abort was aborted too.
 */
export type AbortDisplay = "none" | "failed";

const none: RequestDisplayState = { kind: "none" };

const failed: RequestDisplayState = { kind: "failed" };

const kindsOfErrors = [
  [ApiNetworkError, "offline"],
  [ApiTimeoutError, "timed-out"],
  [ApiValidationError, "invalid-response"],
] as const;

const fromHttpError = (error: ApiHttpError): RequestDisplayState => {
  if (error.code !== undefined) {
    return { kind: "problem", code: error.code, fieldErrors: error.fieldErrors };
  }
  return error.traceId === undefined ? failed : { kind: "failed", traceId: error.traceId };
};

/**
 * The one shared mapper from a request error to what a screen shows. Screens pass `query.error` and pick their own
 * text by the kind of the result, so no screen handles request errors itself and no text of the server reaches a
 * page. No error maps to `none`, and an abort to `none` unless `abortDisplay` is `failed`; an HTTP error with a
 * problem code maps to `problem` with that code and the field errors, as codes only and with no trace id; an HTTP
 * error without a code, which a code the app does not know is too, maps to `failed` with its trace id when it has
 * one, and with nothing else of its problem details; a network error to `offline`; a timeout to `timed-out`; a body
 * that breaks the contract to `invalid-response`; any other error to `failed` with none of its text. A provider's
 * failed status inside a successful response is data, not an error, and never reaches here.
 *
 * @param error - The request error, usually `query.error`; `null` and `undefined` mean no error.
 * @param abortDisplay - How an abort is shown; `none` when absent.
 * @returns The display state: a kind, with a trace id when the error has one, or with the codes of a problem.
 */
export const toRequestDisplayState = (error: unknown, abortDisplay: AbortDisplay = "none"): RequestDisplayState => {
  if (error === null || error === undefined) {
    return none;
  }
  if (isAbortError(error)) {
    return abortDisplay === "failed" ? failed : none;
  }
  if (error instanceof ApiHttpError) {
    return fromHttpError(error);
  }
  const kindOfError = kindsOfErrors.find(([type]) => error instanceof type);
  return kindOfError === undefined ? failed : { kind: kindOfError[1] };
};
