import { afterEach, expect, test, vi } from "vitest";
import { ApiHttpError, ApiNetworkError, ApiTimeoutError, ApiValidationError } from "./errors";
import { SampleGreetingResponse } from "./generated/model/sample-greeting-response.zod";
import { createHttpClient, httpClient } from "./http-client";
import { applyMockScenario } from "./mock-worker";
import { sampleGreeting, sampleProblem } from "./mock-scenarios";
import { toRequestDisplayState } from "./request-display-state";
import { createTransport } from "./transport";
import type { Transport } from "./transport";

const greetingUrl = "/api/sample-greetings/world";

const greetingOptions = { method: "GET", schema: SampleGreetingResponse };

/**
 * Builds a transport that answers every request with one fixed response and records the requests it received.
 *
 * @param body - The response body.
 * @param init - The response status and headers.
 * @returns The transport and the requests it received.
 */
const answering = (body: BodyInit | null, init: ResponseInit) => {
  const received: Request[] = [];
  const send: Transport = (request) => {
    received.push(request);
    return Promise.resolve(new Response(body, init));
  };
  return { send, received };
};

/**
 * Waits for a promise to reject and returns its reason, so a test can assert on the error itself.
 *
 * @param promise - The promise that must reject.
 * @returns The rejection reason.
 */
const rejectionOf = async (promise: Promise<unknown>): Promise<unknown> => {
  try {
    await promise;
  } catch (error) {
    return error;
  }
  throw new Error("The promise resolved, but the test expected it to reject.");
};

/**
 * Sends the greeting request with the controller's signal, aborts the controller, and returns the rejection reason.
 *
 * @param client - The client that sends the request.
 * @param controller - The controller whose signal the request carries.
 * @returns The rejection reason.
 */
const abortedRejectionOf = async (client: typeof httpClient, controller: AbortController): Promise<unknown> => {
  const pending = rejectionOf(client(greetingUrl, { ...greetingOptions, signal: controller.signal }));
  controller.abort();
  return pending;
};

/**
 * Asserts that an error is the abort error and that the display mapper shows nothing for it.
 *
 * @param error - The rejection reason of an aborted request.
 */
const expectAbortError = (error: unknown): void => {
  expect(error).toBeInstanceOf(DOMException);
  expect(error).toMatchObject({ name: "AbortError" });
  expect(toRequestDisplayState(error)).toEqual({ kind: "none" });
};

/**
 * Reads the reason of an aborted signal as an error, as fetch rejects with it. The reason ky and AbortController set
 * is a DOMException; any other reason becomes a plain AbortError.
 *
 * @param signal - The aborted signal.
 * @returns The abort reason.
 */
const abortReasonOf = (signal: AbortSignal): Error =>
  signal.reason instanceof Error ? signal.reason : new DOMException("The request was aborted.", "AbortError");

/**
 * A fetch stand-in that never answers and rejects with the abort reason once the request's signal or the signal ky
 * passes beside it aborts, like a server that does not respond.
 *
 * @param input - The request ky sends.
 * @param init - The options ky passes beside the request.
 * @returns A promise that rejects only when the request is aborted.
 */
const answerOnlyOnAbort = (input: Request, init?: RequestInit): Promise<Response> => {
  const signals = [input.signal, init?.signal].filter((signal) => signal !== undefined && signal !== null);
  return new Promise<Response>((_resolve, reject) => {
    for (const signal of signals) {
      if (signal.aborted) {
        reject(abortReasonOf(signal));
      }
      signal.addEventListener("abort", () => {
        reject(abortReasonOf(signal));
      });
    }
  });
};

/**
 * Builds a 503 answer with a problem-details body and a `Retry-After` header.
 *
 * @param retryAfter - The value of the `Retry-After` header, delay seconds or an HTTP date.
 * @returns A function that builds a fresh response on each call.
 */
const busyFor = (retryAfter: string) => (): Response =>
  new Response(JSON.stringify(sampleProblem), {
    status: 503,
    headers: { "Content-Type": "application/problem+json", "Retry-After": retryAfter },
  });

const busy = busyFor("0");

const greeting = (): Response =>
  new Response(JSON.stringify(sampleGreeting), { status: 200, headers: { "Content-Type": "application/json" } });

/**
 * Builds a fetch stand-in that answers with the given responses in turn, and with the last one again once they run
 * out, and records the requests it received.
 *
 * @param responses - The functions that build each answer.
 * @returns The fetch stand-in and the requests it received.
 */
const fetchInTurn = (responses: readonly (() => Response)[]) => {
  const requests: Request[] = [];
  const fetch = (input: Request): Promise<Response> => {
    requests.push(input);
    const next = responses[Math.min(requests.length, responses.length) - 1];
    return next === undefined ? Promise.reject(new TypeError("No answer is left.")) : Promise.resolve(next());
  };
  return { fetch, requests };
};

/**
 * Sends the greeting request over a fetch stand-in through a transport with a 50 ms attempt timeout and no retry,
 * and asserts that it rejects with ApiTimeoutError and maps to `timed-out`.
 *
 * @param fetch - The fetch stand-in.
 */
const expectTimeoutOver = async (fetch: (input: Request, init?: RequestInit) => Promise<Response>): Promise<void> => {
  vi.stubGlobal("fetch", fetch);
  const client = createHttpClient(createTransport({ attemptTimeoutMs: 50, retryLimit: 0 }));

  const error = await rejectionOf(client(greetingUrl, greetingOptions));

  expect(error).toBeInstanceOf(ApiTimeoutError);
  expect(toRequestDisplayState(error)).toMatchObject({ kind: "timed-out" });
};

afterEach(() => {
  vi.unstubAllGlobals();
});

test("a valid 2xx body returns the data", async () => {
  await expect(httpClient(greetingUrl, greetingOptions)).resolves.toEqual(sampleGreeting);
});

test("an invalid 2xx body throws ApiValidationError", async () => {
  const { send } = answering(JSON.stringify({ greeting: 7, mood: "Angry" }), { status: 200 });

  const error = await rejectionOf(createHttpClient(send)(greetingUrl, greetingOptions));

  expect(error).toBeInstanceOf(ApiValidationError);
  expect(toRequestDisplayState(error)).toMatchObject({ kind: "invalid-response" });
});

test("a 2xx body that is not JSON throws ApiValidationError", async () => {
  const { send } = answering("<html>", { status: 200 });

  await expect(createHttpClient(send)(greetingUrl, greetingOptions)).rejects.toBeInstanceOf(ApiValidationError);
});

test("an operation without a schema resolves an empty body and rejects any other body", async () => {
  const empty = answering(null, { status: 204 });
  const filled = answering("{}", { status: 200 });

  await expect(createHttpClient(empty.send)(greetingUrl, { method: "DELETE" })).resolves.toBeUndefined();
  await expect(createHttpClient(filled.send)(greetingUrl, { method: "DELETE" })).rejects.toBeInstanceOf(
    ApiValidationError,
  );
});

test("a 500 ProblemDetails body throws ApiHttpError with its status and traceId", async () => {
  await applyMockScenario("failed");
  const client = createHttpClient(createTransport({ retryLimit: 0 }));

  const error = await rejectionOf(client(greetingUrl, greetingOptions));

  expect(error).toBeInstanceOf(ApiHttpError);
  expect(error).toMatchObject({ status: 500, traceId: sampleProblem.traceId });
  expect(toRequestDisplayState(error)).toEqual({
    kind: "failed",
    message: sampleProblem.title,
    traceId: sampleProblem.traceId,
  });
});

test("an error status without a problem-details body throws ApiHttpError without a traceId", async () => {
  const notJson = answering("Bad gateway", { status: 502 });
  const notProblem = answering(JSON.stringify({ title: 5 }), { status: 400 });

  const first = await rejectionOf(createHttpClient(notJson.send)(greetingUrl, greetingOptions));
  const second = await rejectionOf(createHttpClient(notProblem.send)(greetingUrl, greetingOptions));

  expect(first).toMatchObject({ status: 502, problem: undefined, traceId: undefined });
  expect(second).toMatchObject({ status: 400, problem: undefined, traceId: undefined });
});

test("a network error throws ApiNetworkError", async () => {
  vi.stubGlobal("fetch", () => Promise.reject(new TypeError("Failed to fetch")));
  const client = createHttpClient(createTransport({ retryLimit: 0 }));

  const error = await rejectionOf(client(greetingUrl, greetingOptions));

  expect(error).toBeInstanceOf(ApiNetworkError);
  expect(toRequestDisplayState(error)).toMatchObject({ kind: "offline" });
});

test("a body that breaks off while it is read throws ApiNetworkError", async () => {
  const brokenBody = new ReadableStream<Uint8Array>({
    start: (controller) => {
      controller.error(new TypeError("The connection dropped."));
    },
  });
  const { send } = answering(brokenBody, { status: 200 });

  await expect(createHttpClient(send)(greetingUrl, greetingOptions)).rejects.toBeInstanceOf(ApiNetworkError);
});

test("a response slower than the transport timeout throws ApiTimeoutError", async () => {
  await expectTimeoutOver(answerOnlyOnAbort);
});

test("an aborted request rejects with the abort error and maps to none", async () => {
  vi.stubGlobal("fetch", answerOnlyOnAbort);

  expectAbortError(await abortedRejectionOf(httpClient, new AbortController()));
});

test("an abort while the body is read rejects with the abort reason", async () => {
  const controller = new AbortController();
  const send: Transport = () => {
    const body = new ReadableStream<Uint8Array>({
      start: (stream) => {
        controller.signal.addEventListener("abort", () => {
          stream.error(new TypeError("The body read broke off."));
        });
      },
    });
    return Promise.resolve(new Response(body, { status: 200 }));
  };

  expectAbortError(await abortedRejectionOf(createHttpClient(send), controller));
});

test("an error the transport throws that is not a ky error passes through unchanged", async () => {
  const failure = new RangeError("The transport broke.");
  const send: Transport = () => Promise.reject(failure);

  await expect(createHttpClient(send)(greetingUrl, greetingOptions)).rejects.toBe(failure);
});

test("the mutator asks for JSON unless the caller sets Accept", async () => {
  const defaults = answering(JSON.stringify(sampleGreeting), { status: 200 });
  const custom = answering(JSON.stringify(sampleGreeting), { status: 200 });

  await createHttpClient(defaults.send)(greetingUrl, greetingOptions);
  await createHttpClient(custom.send)(greetingUrl, { ...greetingOptions, headers: { Accept: "application/json" } });

  expect(defaults.received[0]?.headers.get("Accept")).toBe("application/json, application/problem+json");
  expect(custom.received[0]?.headers.get("Accept")).toBe("application/json");
});

test("a GET answered 503 twice and then 200 is retried and resolves the body", async () => {
  const server = fetchInTurn([busy, busy, greeting]);
  vi.stubGlobal("fetch", server.fetch);

  await expect(createHttpClient(createTransport())(greetingUrl, greetingOptions)).resolves.toEqual(sampleGreeting);
  expect(server.requests).toHaveLength(3);
});

test("a GET still answered 503 after the last retry throws ApiHttpError with the problem details", async () => {
  const server = fetchInTurn([busy]);
  vi.stubGlobal("fetch", server.fetch);

  const error = await rejectionOf(createHttpClient(createTransport())(greetingUrl, greetingOptions));

  expect(error).toBeInstanceOf(ApiHttpError);
  expect(error).toMatchObject({ status: 503, traceId: sampleProblem.traceId });
  expect(server.requests).toHaveLength(3);
});

test("a 503 with Retry-After waits the seconds it names before the retry", async () => {
  const server = fetchInTurn([busyFor("1"), greeting]);
  vi.stubGlobal("fetch", server.fetch);
  const startedAt = performance.now();

  await createHttpClient(createTransport({ retryLimit: 1 }))(greetingUrl, greetingOptions);

  expect(performance.now() - startedAt).toBeGreaterThanOrEqual(950);
  expect(server.requests).toHaveLength(2);
});

test.each([
  ["120 seconds", "120"],
  ["an HTTP date two minutes away", new Date(Date.now() + 120_000).toUTCString()],
])("a 503 with a Retry-After of %s is not retried and throws its ApiHttpError at once", async (_name, after) => {
  const server = fetchInTurn([busyFor(after), greeting]);
  vi.stubGlobal("fetch", server.fetch);
  const startedAt = performance.now();

  const error = await rejectionOf(
    createHttpClient(createTransport({ totalTimeoutMs: 2_000 }))(greetingUrl, greetingOptions),
  );

  expect(performance.now() - startedAt).toBeLessThan(1_000);
  expect(error).toBeInstanceOf(ApiHttpError);
  expect(error).toMatchObject({ status: 503, traceId: sampleProblem.traceId });
  expect(server.requests).toHaveLength(1);
});

test("a request other than GET is not retried and keeps a text error body", async () => {
  const server = fetchInTurn([() => new Response("Bad gateway", { status: 502 }), greeting]);
  vi.stubGlobal("fetch", server.fetch);

  const error = await rejectionOf(
    createHttpClient(createTransport())(greetingUrl, { ...greetingOptions, method: "POST" }),
  );

  expect(error).toMatchObject({ status: 502, problem: undefined, traceId: undefined });
  expect(server.requests).toHaveLength(1);
});

test("a body that stalls after the headers throws ApiTimeoutError", async () => {
  const stalledBody = new ReadableStream<Uint8Array>({
    start: (controller) => {
      controller.enqueue(new TextEncoder().encode("{"));
    },
  });

  await expectTimeoutOver(() => Promise.resolve(new Response(stalledBody, { status: 200 })));
});
