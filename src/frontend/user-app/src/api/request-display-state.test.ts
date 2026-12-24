import { CancelledError, QueryClient } from "@tanstack/react-query";
import { expect, test } from "vitest";
import { ApiHttpError, ApiNetworkError, ApiTimeoutError, ApiValidationError } from "./errors";
import { toRequestDisplayState } from "./request-display-state";

const serverFailed = "The server failed to answer.";

test("no error maps to none", () => {
  expect(toRequestDisplayState(null)).toEqual({ kind: "none" });
  expect(toRequestDisplayState(undefined)).toEqual({ kind: "none" });
});

test("an abort and a query cancellation map to none", () => {
  expect(toRequestDisplayState(new DOMException("The user aborted a request.", "AbortError"))).toEqual({
    kind: "none",
  });
  expect(toRequestDisplayState(new CancelledError())).toEqual({ kind: "none" });
  expect(toRequestDisplayState(new CancelledError({ revert: false }))).toEqual({ kind: "none" });
});

test("an abort maps to failed with the fixed message when the caller asks to show it", () => {
  const failed = { kind: "failed", message: serverFailed };
  const timeout = new ApiTimeoutError();

  expect(toRequestDisplayState(new DOMException("The user aborted a request.", "AbortError"), "failed")).toEqual(
    failed,
  );
  expect(toRequestDisplayState(new CancelledError({ revert: false }), "failed")).toEqual(failed);
  expect(toRequestDisplayState(null, "failed")).toEqual({ kind: "none" });
  expect(toRequestDisplayState(timeout, "failed")).toEqual(toRequestDisplayState(timeout));
});

test("the rejection of a query that TanStack Query cancels maps to none", async () => {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  const queryKey = ["never-answered"];
  const rejection = queryClient.query({ queryKey, queryFn: () => new Promise<never>(() => undefined) }).then(
    () => undefined,
    (error: unknown) => error,
  );

  await queryClient.cancelQueries({ queryKey }, { revert: false });

  expect(toRequestDisplayState(await rejection)).toEqual({ kind: "none" });
});

test("an HTTP error maps to failed with the problem title and trace id", () => {
  const error = new ApiHttpError(503, { title: "The greeting service is busy", traceId: "00-trace-01" });

  expect(toRequestDisplayState(error)).toEqual({
    kind: "failed",
    message: "The greeting service is busy",
    traceId: "00-trace-01",
  });
});

test("an HTTP error without a usable title maps to failed with the fixed message", () => {
  expect(toRequestDisplayState(new ApiHttpError(500, undefined))).toEqual({ kind: "failed", message: serverFailed });
  expect(toRequestDisplayState(new ApiHttpError(500, { title: "   ", traceId: "00-trace-02" }))).toEqual({
    kind: "failed",
    message: serverFailed,
    traceId: "00-trace-02",
  });
});

test("a network error maps to offline", () => {
  expect(toRequestDisplayState(new ApiNetworkError())).toEqual({
    kind: "offline",
    message: "The app cannot reach the server. Check your connection.",
  });
});

test("a timeout maps to timed-out", () => {
  expect(toRequestDisplayState(new ApiTimeoutError())).toEqual({
    kind: "timed-out",
    message: "The server did not answer in time.",
  });
});

test("a body that breaks the contract maps to invalid-response", () => {
  expect(toRequestDisplayState(new ApiValidationError([]))).toEqual({
    kind: "invalid-response",
    message: "The server sent an answer the app cannot read.",
  });
});

test("an unknown error maps to failed without exposing its text", () => {
  const state = toRequestDisplayState(new Error("SELECT * FROM secrets failed at line 9"));

  expect(state).toEqual({ kind: "failed", message: serverFailed });
  expect(JSON.stringify(state)).not.toContain("secrets");
});

test("no fixed message repeats the Try again action that the failed state ends with", () => {
  const errors = [
    new ApiNetworkError(),
    new ApiTimeoutError(),
    new ApiValidationError([]),
    new ApiHttpError(500, undefined),
  ];

  for (const error of errors) {
    const state = toRequestDisplayState(error);
    expect(state.kind === "none" ? "" : state.message).not.toMatch(/try again/iu);
  }
});
