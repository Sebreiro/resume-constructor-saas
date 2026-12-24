import { CancelledError } from "@tanstack/react-query";
import type { core } from "zod/mini";
import type { ProblemDetailsOutput } from "./generated/model/problem-details.zod";

/**
 * The body of an error response in the RFC 9457 problem-details shape, as the backend sends it.
 */
export type ApiProblemDetails = ProblemDetailsOutput;

/**
 * Thrown by the api module when the server answers with a status outside 2xx.
 */
export class ApiHttpError extends Error {
  /** The HTTP status code of the response. */
  public readonly status: number;

  /** The problem details of the response body, or `undefined` when the body is not a problem-details object. */
  public readonly problem: ApiProblemDetails | undefined;

  /** The trace id the server reported for the failed request, or `undefined` when it sent none. */
  public readonly traceId: string | undefined;

  /**
   * Creates the error for one failed response.
   *
   * @param status - The HTTP status code of the response.
   * @param problem - The parsed problem details, or `undefined` when the body held none.
   * @param options - The standard error options; `cause` keeps the error that led to this one.
   */
  public constructor(status: number, problem: ApiProblemDetails | undefined, options?: ErrorOptions) {
    super(`The server answered with HTTP status ${String(status)}.`, options);
    this.name = "ApiHttpError";
    this.status = status;
    this.problem = problem;
    this.traceId = problem?.traceId ?? undefined;
  }
}

/**
 * Thrown by the api module when a 2xx response body is not valid JSON or does not match its generated schema.
 */
export class ApiValidationError extends Error {
  /** The validation issues; a body that is not JSON has one custom issue. */
  public readonly issues: readonly core.$ZodIssue[];

  /**
   * Creates the error for one rejected response body.
   *
   * @param issues - The issues the schema or the JSON parser reported.
   * @param options - The standard error options; `cause` keeps the error that led to this one.
   */
  public constructor(issues: readonly core.$ZodIssue[], options?: ErrorOptions) {
    super("The server sent a response body that does not match the API contract.", options);
    this.name = "ApiValidationError";
    this.issues = issues;
  }
}

/**
 * Thrown by the api module when a request gets no response: the server cannot be reached, the connection drops, or
 * the browser is offline. The transport's own network error is kept as the `cause`.
 */
export class ApiNetworkError extends Error {
  /**
   * Creates the error for one request that got no response.
   *
   * @param options - The standard error options; `cause` keeps the transport's network error.
   */
  public constructor(options?: ErrorOptions) {
    super("The request did not reach the server.", options);
    this.name = "ApiNetworkError";
  }
}

/**
 * Thrown by the api module when a request runs past the transport's per-attempt or total timeout. The transport's own
 * timeout error is kept as the `cause`.
 */
export class ApiTimeoutError extends Error {
  /**
   * Creates the error for one request that timed out.
   *
   * @param options - The standard error options; `cause` keeps the transport's timeout error.
   */
  public constructor(options?: ErrorOptions) {
    super("The server did not answer in time.", options);
    this.name = "ApiTimeoutError";
  }
}

/**
 * Tells whether a rejection is an abort: the `AbortError` a cancelled fetch rejects with, or TanStack Query's
 * cancellation. An abort is the caller's own choice, so it is never shown as a failure.
 *
 * @param error - The rejection to look at.
 * @returns `true` when the rejection is an abort.
 */
export const isAbortError = (error: unknown): boolean =>
  error instanceof CancelledError || (error instanceof Error && error.name === "AbortError");
