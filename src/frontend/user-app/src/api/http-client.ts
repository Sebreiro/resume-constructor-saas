import { isNetworkError, isTimeoutError } from "ky";
import { omit } from "zod/mini";
import type { ZodMiniType, core } from "zod/mini";
import { ApiHttpError, ApiNetworkError, ApiTimeoutError, ApiValidationError } from "./errors";
import type { ApiProblemDetails } from "./errors";
import { ProblemDetails } from "./generated/model/problem-details.zod";
import { transport } from "./transport";
import type { Transport } from "./transport";

/**
 * The request options the generated client passes to {@link httpClient}: the fetch options plus the generated Zod
 * schema of the success body.
 *
 * @typeParam T - The type of the success body.
 */
export type HttpClientOptions<T> = RequestInit & {
  /**
   * The generated schema of the 2xx body; an operation without one must answer with an empty body. A schema of any
   * body is accepted too, because a generated call with an empty answer passes on request options that are typed
   * for any call.
   */
  schema?: ZodMiniType<T> | ZodMiniType;
};

const acceptedMediaTypes = "application/json, application/problem+json";

const notJsonIssue = (text: string): core.$ZodIssue => ({
  code: "custom",
  path: [],
  input: text,
  message: "The response body is not valid JSON.",
});

const unexpectedBodyIssue = (text: string): core.$ZodIssue => ({
  code: "custom",
  path: [],
  input: text,
  message: "The operation declares no response body, but the server sent one.",
});

const parseJson = (text: string): { ok: true; value: unknown } | { ok: false } => {
  try {
    return { ok: true, value: JSON.parse(text) as unknown };
  } catch {
    return { ok: false };
  }
};

const problemWithoutCodes = omit(ProblemDetails, { code: true, errors: true });

const readProblem = (text: string): ApiProblemDetails | undefined => {
  const json = parseJson(text);
  if (!json.ok) {
    return undefined;
  }
  const whole = ProblemDetails.safeParse(json.value);
  if (whole.success) {
    return whole.data;
  }
  const known = problemWithoutCodes.safeParse(json.value);
  return known.success ? known.data : undefined;
};

const validateBody = <T>(text: string, schema: ZodMiniType<T> | ZodMiniType | undefined): T => {
  if (schema === undefined) {
    if (text.length > 0) {
      throw new ApiValidationError([unexpectedBodyIssue(text)]);
    }
    return undefined as T;
  }
  const json = parseJson(text);
  if (!json.ok) {
    throw new ApiValidationError([notJsonIssue(text)]);
  }
  const result = schema.safeParse(json.value);
  if (!result.success) {
    throw new ApiValidationError(result.error.issues);
  }
  return result.data as T;
};

const toRequestError = (error: unknown, signal: AbortSignal): unknown => {
  if (signal.aborted) {
    return error;
  }
  if (isTimeoutError(error)) {
    return new ApiTimeoutError({ cause: error });
  }
  if (isNetworkError(error)) {
    return new ApiNetworkError({ cause: error });
  }
  return error;
};

const receive = async (send: Transport, request: Request): Promise<Response> => {
  try {
    return await send(request);
  } catch (error) {
    throw toRequestError(error, request.signal);
  }
};

const readText = async (response: Response, signal: AbortSignal): Promise<string> => {
  try {
    return await response.text();
  } catch (error) {
    throw signal.aborted ? (signal.reason as unknown) : new ApiNetworkError({ cause: error });
  }
};

const sendThrough = async <T>(send: Transport, url: string, options: HttpClientOptions<T>): Promise<T> => {
  const { schema, ...init } = options;
  const headers = new Headers(init.headers);
  if (!headers.has("Accept")) {
    headers.set("Accept", acceptedMediaTypes);
  }
  const request = new Request(url, { ...init, headers });
  const response = await receive(send, request);
  const text = await readText(response, request.signal);
  if (!response.ok) {
    throw new ApiHttpError(response.status, readProblem(text));
  }
  return validateBody(text, schema);
};

/**
 * Creates a mutator over one transport. The app uses {@link httpClient}; tests pass a transport with a short timeout.
 *
 * @param send - The transport the requests go through.
 * @returns A mutator with the contract of {@link httpClient}.
 */
export const createHttpClient =
  (send: Transport) =>
  <T>(url: string, options: HttpClientOptions<T>): Promise<T> =>
    sendThrough(send, url, options);

/**
 * The orval mutator: every generated request goes through it. It sends the request through the transport seam and
 * throws one of the api module's errors: {@link ApiHttpError} on a status outside 2xx, with the problem body read
 * through the generated schema, and read again without its code and its field errors when the app's copy of the
 * contract does not know one of them, so the trace id is kept; {@link ApiValidationError} when
 * a 2xx body does not match the generated schema, {@link ApiNetworkError} when no response arrives and
 * {@link ApiTimeoutError} when the transport times out. An abort rejects with the abort reason unchanged, so a
 * cancelled query is never reported as a failure. It is written as a function with its own parameters, because orval
 * reads them to give the generated client its request options.
 *
 * @typeParam T - The type of the success body.
 * @param url - The request URL the generated URL builder produced.
 * @param options - The fetch options and the schema of the success body.
 * @returns The validated success body.
 */
export const httpClient = <T>(url: string, options: HttpClientOptions<T>): Promise<T> =>
  sendThrough(transport, url, options);
