import { ApiHttpError, ApiNetworkError, ApiTimeoutError, ApiValidationError, isAbortError } from "./errors";

/**
 * What a screen shows for a request's error: nothing, or a short English message with the server's trace id when
 * it sent one. It never holds a response body, a stack or validation details.
 */
export type RequestDisplayState =
  | { readonly kind: "none" }
  | {
      readonly kind: "failed" | "offline" | "timed-out" | "invalid-response";
      readonly message: string;
      readonly traceId?: string;
    };

/**
 * How {@link toRequestDisplayState} shows an abort: `none` shows nothing, because an abort is the caller's own choice
 * (D-22); `failed` shows the failed state with the fixed "The server failed to answer.", for a screen whose one
 * automatic re-ask after an abort was aborted too.
 */
export type AbortDisplay = "none" | "failed";

const none: RequestDisplayState = { kind: "none" };

const serverFailedMessage = "The server failed to answer.";

const serverFailed: RequestDisplayState = { kind: "failed", message: serverFailedMessage };

const fixedStates = [
  [ApiNetworkError, "offline", "The app cannot reach the server. Check your connection."],
  [ApiTimeoutError, "timed-out", "The server did not answer in time."],
  [ApiValidationError, "invalid-response", "The server sent an answer the app cannot read."],
] as const;

const fromHttpError = (error: ApiHttpError): RequestDisplayState => {
  const title = error.problem?.title?.trim();
  const message = title === undefined || title === "" ? serverFailedMessage : title;
  return error.traceId === undefined
    ? { kind: "failed", message }
    : { kind: "failed", message, traceId: error.traceId };
};

/**
 * The one shared mapper from a request error to what a screen shows (D-22). Screens pass `query.error` and render the
 * result, so no screen handles request errors itself. No error maps to `none`, and an abort to `none` unless
 * `abortDisplay` is `failed`; an HTTP error maps to `failed` with the problem-details title and trace id; a network
 * error to `offline`; a timeout to `timed-out`; a body that breaks the contract to `invalid-response`; any other error
 * to `failed` with a fixed message and none of its text. A provider's failed status inside a successful response is
 * data, not an error, and never reaches here.
 *
 * @param error - The request error, usually `query.error`; `null` and `undefined` mean no error.
 * @param abortDisplay - How an abort is shown; `none` when absent.
 * @returns The display state.
 */
export const toRequestDisplayState = (error: unknown, abortDisplay: AbortDisplay = "none"): RequestDisplayState => {
  if (error === null || error === undefined) {
    return none;
  }
  if (isAbortError(error)) {
    return abortDisplay === "failed" ? serverFailed : none;
  }
  if (error instanceof ApiHttpError) {
    return fromHttpError(error);
  }
  const fixed = fixedStates.find(([type]) => error instanceof type);
  return fixed === undefined ? serverFailed : { kind: fixed[1], message: fixed[2] };
};
