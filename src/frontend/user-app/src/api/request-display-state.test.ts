import { CancelledError, QueryClient } from "@tanstack/react-query";
import { expect, test } from "vitest";
import { ApiHttpError, ApiNetworkError, ApiTimeoutError, ApiValidationError } from "./errors";
import { toRequestDisplayState } from "./request-display-state";

const problemTitle = "The status service is busy";

const problemDetail = "ServiceStatusReader.Read threw InvalidOperationException at line 42.";

const abort = (): DOMException => new DOMException("The user aborted a request.", "AbortError");

test("no error maps to none", () => {
  expect(toRequestDisplayState(null)).toEqual({ kind: "none" });
  expect(toRequestDisplayState(undefined)).toEqual({ kind: "none" });
});

test("an abort and a query cancellation map to none", () => {
  expect(toRequestDisplayState(abort())).toEqual({ kind: "none" });
  expect(toRequestDisplayState(new CancelledError())).toEqual({ kind: "none" });
  expect(toRequestDisplayState(new CancelledError({ revert: false }))).toEqual({ kind: "none" });
});

test("an abort maps to failed when the caller asks to show it", () => {
  const timeout = new ApiTimeoutError();

  expect(toRequestDisplayState(abort(), "failed")).toStrictEqual({ kind: "failed" });
  expect(toRequestDisplayState(new CancelledError({ revert: false }), "failed")).toStrictEqual({ kind: "failed" });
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

test("an HTTP error maps to failed with its trace id and no text of the problem", () => {
  const error = new ApiHttpError(503, { title: problemTitle, detail: problemDetail, traceId: "00-trace-01" });

  const state = toRequestDisplayState(error);

  expect(state).toStrictEqual({ kind: "failed", traceId: "00-trace-01" });
  expect(JSON.stringify(state)).not.toContain(problemTitle);
  expect(JSON.stringify(state)).not.toContain(problemDetail);
});

test("an HTTP error without a trace id maps to failed alone", () => {
  const withoutBody = toRequestDisplayState(new ApiHttpError(500, undefined));
  const withoutTraceId = toRequestDisplayState(new ApiHttpError(500, { title: problemTitle, detail: problemDetail }));

  expect(Object.keys(withoutBody)).toEqual(["kind"]);
  expect(withoutBody).toStrictEqual({ kind: "failed" });
  expect(Object.keys(withoutTraceId)).toEqual(["kind"]);
  expect(withoutTraceId).toStrictEqual({ kind: "failed" });
});

test("an HTTP error without a code maps to failed with its trace id", () => {
  const error = new ApiHttpError(409, { title: problemTitle, detail: problemDetail, traceId: "00-trace-02" });

  expect(toRequestDisplayState(error)).toStrictEqual({ kind: "failed", traceId: "00-trace-02" });
});

test("an HTTP error with a known code maps to problem with the code and the field errors", () => {
  const refused = new ApiHttpError(401, { code: "InvalidCredentials" });
  const invalid = new ApiHttpError(400, {
    code: "ValidationFailed",
    errors: [
      { field: "email", code: "InvalidEmail" },
      { field: "password", code: "TooShort", limit: 12 },
    ],
  });

  expect(toRequestDisplayState(refused)).toStrictEqual({
    kind: "problem",
    code: "InvalidCredentials",
    fieldErrors: [],
  });
  expect(toRequestDisplayState(invalid)).toStrictEqual({
    kind: "problem",
    code: "ValidationFailed",
    fieldErrors: [
      { field: "email", code: "InvalidEmail" },
      { field: "password", code: "TooShort", limit: 12 },
    ],
  });
});

test("an HTTP error with a code and a trace id maps to problem with the code, the field errors and the trace id", () => {
  const refused = new ApiHttpError(429, { code: "RateLimited", traceId: "00-trace-03" });
  const invalid = new ApiHttpError(400, {
    code: "ValidationFailed",
    errors: [{ field: "email", code: "Required" }],
    traceId: "00-trace-06",
  });

  expect(toRequestDisplayState(refused)).toStrictEqual({
    kind: "problem",
    code: "RateLimited",
    fieldErrors: [],
    traceId: "00-trace-03",
  });
  expect(toRequestDisplayState(invalid)).toStrictEqual({
    kind: "problem",
    code: "ValidationFailed",
    fieldErrors: [{ field: "email", code: "Required" }],
    traceId: "00-trace-06",
  });
});

test("an HTTP error with a code and no trace id maps to problem without the member", () => {
  const withoutTraceId = toRequestDisplayState(new ApiHttpError(429, { code: "RateLimited" }));
  const withNoValue = toRequestDisplayState(new ApiHttpError(429, { code: "RateLimited", traceId: null }));

  expect(Object.keys(withoutTraceId)).toEqual(["kind", "code", "fieldErrors"]);
  expect(withoutTraceId).toStrictEqual({ kind: "problem", code: "RateLimited", fieldErrors: [] });
  expect(Object.keys(withNoValue)).toEqual(["kind", "code", "fieldErrors"]);
  expect(withNoValue).toStrictEqual({ kind: "problem", code: "RateLimited", fieldErrors: [] });
});

test("the mapper output never holds the title or the detail of a problem", () => {
  const withCode = new ApiHttpError(400, {
    title: problemTitle,
    detail: problemDetail,
    traceId: "00-trace-04",
    code: "ValidationFailed",
    errors: [{ field: "email", code: "Required" }],
  });
  const withoutCode = new ApiHttpError(500, { title: problemTitle, detail: problemDetail, traceId: "00-trace-05" });

  const states = [toRequestDisplayState(withCode), toRequestDisplayState(withoutCode)];

  expect(states.map((state) => state.kind)).toEqual(["problem", "failed"]);
  for (const state of states) {
    expect(JSON.stringify(state)).not.toContain(problemTitle);
    expect(JSON.stringify(state)).not.toContain(problemDetail);
  }
});

test("a network error maps to offline", () => {
  expect(toRequestDisplayState(new ApiNetworkError())).toStrictEqual({ kind: "offline" });
});

test("a timeout maps to timed-out", () => {
  expect(toRequestDisplayState(new ApiTimeoutError())).toStrictEqual({ kind: "timed-out" });
});

test("a body that breaks the contract maps to invalid-response", () => {
  expect(toRequestDisplayState(new ApiValidationError([]))).toStrictEqual({ kind: "invalid-response" });
});

test("an unknown error maps to failed without exposing its text", () => {
  const state = toRequestDisplayState(new Error("SELECT * FROM secrets failed at line 9"));

  expect(state).toStrictEqual({ kind: "failed" });
  expect(JSON.stringify(state)).not.toContain("secrets");
});

test("no display state holds a message", () => {
  const states = [
    toRequestDisplayState(
      new ApiHttpError(503, { title: problemTitle, detail: problemDetail, traceId: "00-trace-01" }),
    ),
    toRequestDisplayState(new ApiHttpError(500, undefined)),
    toRequestDisplayState(new ApiNetworkError()),
    toRequestDisplayState(new ApiTimeoutError()),
    toRequestDisplayState(new ApiValidationError([])),
    toRequestDisplayState(new Error("SELECT * FROM secrets failed at line 9")),
    toRequestDisplayState(abort()),
    toRequestDisplayState(abort(), "failed"),
  ];

  const otherMembers = states.flatMap((state) =>
    Object.keys(state).filter((member) => member !== "kind" && member !== "traceId"),
  );

  expect(otherMembers).toEqual([]);
});
