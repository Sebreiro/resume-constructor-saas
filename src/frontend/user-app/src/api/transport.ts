import ky, { isHTTPError } from "ky";
import type { KyInstance, ShouldRetryState } from "ky";

/**
 * The api module's fetch-shaped seam: sends one request and resolves with the final response, whatever its status.
 * The app's transport reads the body before it resolves, so the body read is bounded by its timeouts too.
 */
export type Transport = (request: Request) => Promise<Response>;

/**
 * The timeouts and the retry limit of a transport.
 */
export interface TransportOptions {
  /** The timeout of each attempt, in milliseconds. */
  readonly attemptTimeoutMs: number;

  /** The timeout of the whole call, retries and their delays included, in milliseconds. */
  readonly totalTimeoutMs: number;

  /** How many times a GET request is repeated after a retryable status or a network error. */
  readonly retryLimit: number;
}

/**
 * The app's transport settings: 10 seconds per attempt, 30 seconds per call, two GET retries.
 */
export const defaultTransportOptions: TransportOptions = {
  attemptTimeoutMs: 10_000,
  totalTimeoutMs: 30_000,
  retryLimit: 2,
};

/**
 * The name of the request header every call of the app carries. The backend refuses a request that changes
 * something and comes without it, and a form of another site cannot set it. The published contract does not carry
 * the header, so the app holds its own constants for it.
 */
const requestHeaderName = "X-RC-Request";

/**
 * The value of the request header {@link requestHeaderName}.
 */
const requestHeaderValue = "1";

/**
 * Calls the fetch function that is current at call time, so a fetch replaced after start-up, such as the spy a
 * component test puts on `fetch`, handles the request. The mock worker runs in the component tests only.
 */
const currentFetch = (input: Request, init?: RequestInit): Promise<Response> => globalThis.fetch(input, init);

/**
 * The statuses a GET request is retried on. ky retries a status only when it throws an `HTTPError` for it, so the
 * transport lets ky throw for exactly these statuses and turns the last error back into a response.
 */
const retryableStatuses: readonly number[] = [408, 429, 500, 502, 503, 504];

/**
 * The retryable statuses whose retry waits the time the server names in `Retry-After`.
 */
const retryAfterStatuses: readonly number[] = [408, 429, 503];

/**
 * The longest wait the transport accepts before a retry, in milliseconds. A server that asks for a longer wait gets
 * no retry, so its answer comes back at once instead of the call waiting out its total timeout.
 */
const maxRetryAfterMs = 5_000;

/**
 * Reads a `Retry-After` value, delay seconds or an HTTP date, as the wait in milliseconds; `undefined` when it is
 * neither, so ky's backoff applies.
 */
const retryAfterMsOf = (value: string): number | undefined => {
  if (/^\d+$/.test(value)) {
    return Number(value) * 1000;
  }
  const date = Date.parse(value);
  return Number.isNaN(date) ? undefined : date - Date.now();
};

/**
 * Refuses the retry of an answer whose `Retry-After` asks for a wait longer than {@link maxRetryAfterMs}, so the
 * transport resolves with that answer. Every other error keeps ky's own retry decision.
 */
const refuseLongRetryAfter = ({ error }: ShouldRetryState): false | undefined => {
  if (!isHTTPError(error) || !retryAfterStatuses.includes(error.response.status)) {
    return undefined;
  }
  const after = error.response.headers.get("Retry-After");
  const waitMs = after === null ? undefined : retryAfterMsOf(after.trim());
  return waitMs !== undefined && waitMs > maxRetryAfterMs ? false : undefined;
};

/**
 * Builds a response whose body is already read, with the status and headers of the response it was read from.
 */
const bufferedResponse = (response: Response, body: string | undefined): Response =>
  new Response(body === undefined || body === "" ? null : body, {
    status: response.status,
    statusText: response.statusText,
    headers: response.headers,
  });

/**
 * The body of the last attempt that ky read into an `HTTPError`'s `data`, parsed when it is JSON, written back as
 * text.
 */
const errorBodyOf = (data: unknown): string | undefined =>
  data === undefined || typeof data === "string" ? data : JSON.stringify(data);

/**
 * Sends a request through ky and reads the body with ky's `text()`, which bounds the read by the attempt timeout and
 * the rest of the total timeout, so a body that stalls after the headers rejects with ky's `TimeoutError` instead of
 * hanging. A retryable status that is still failing after the last attempt comes back from its `HTTPError`.
 */
const sendWith =
  (client: KyInstance) =>
  async (request: Request): Promise<Response> => {
    try {
      const pending = client(request);
      const response = await pending;
      return bufferedResponse(response, await pending.text());
    } catch (error) {
      if (isHTTPError(error)) {
        return bufferedResponse(error.response, errorBodyOf(error.data));
      }
      throw error;
    }
  };

/**
 * Creates a transport: one ky instance over the current fetch. Every request, a GET included, carries the request
 * header `X-RC-Request: 1` and keeps its own headers and credentials. GET requests are retried on 408, 429 and 5xx with
 * backoff, honouring a `Retry-After` of at most 5 seconds, and on network errors; after the last attempt, or at once
 * when the server asks for a longer wait, the transport resolves with its response, whatever its status, with the
 * body already read. A run past a timeout, the body read included, rejects with ky's `TimeoutError`, a request with
 * no response or a body that breaks off with ky's `NetworkError`, and the request's own signal aborts it. Tests pass
 * a short timeout; the app uses {@link transport}.
 *
 * @param options - The settings that differ from {@link defaultTransportOptions}.
 * @returns The transport.
 */
export const createTransport = (options: Partial<TransportOptions> = {}): Transport => {
  const { attemptTimeoutMs, totalTimeoutMs, retryLimit } = { ...defaultTransportOptions, ...options };
  const client = ky.create({
    fetch: currentFetch,
    headers: { [requestHeaderName]: requestHeaderValue },
    throwHttpErrors: (status) => retryableStatuses.includes(status),
    timeout: attemptTimeoutMs,
    totalTimeout: totalTimeoutMs,
    retry: {
      limit: retryLimit,
      methods: ["get"],
      statusCodes: [...retryableStatuses],
      afterStatusCodes: [...retryAfterStatuses],
      maxRetryAfter: maxRetryAfterMs,
      shouldRetry: refuseLongRetryAfter,
    },
  });
  return sendWith(client);
};

/**
 * The app's transport, built with {@link defaultTransportOptions}.
 */
export const transport: Transport = createTransport();
