import { afterEach, expect, test } from "vitest";
import { failedProblem } from "./mock-scenarios";
import { applyMockScenario, mustBeMocked, resetMockScenarios, startMockWorker, stopMockWorker } from "./mock-worker";

const statusUrl = "/api/service-status";

const testPageUrl = globalThis.location.href;

/**
 * Restarts the mock worker on a page whose `mock` search parameter names a scenario, as a `?mock=` URL does, then
 * puts the test page's own URL back.
 *
 * @param scenario - The value of the `mock` search parameter.
 * @returns A promise that settles when the worker has started, or rejects with its start error.
 */
const restartWithPageScenario = async (scenario: string): Promise<void> => {
  await stopMockWorker();
  const pageUrl = new URL(testPageUrl);
  pageUrl.searchParams.set("mock", scenario);
  globalThis.history.replaceState(null, "", pageUrl);
  try {
    await startMockWorker();
  } finally {
    globalThis.history.replaceState(null, "", testPageUrl);
  }
};

/**
 * Tells whether a promise settled within a wait.
 *
 * @param promise - The promise to watch, for example a request or the stop of the worker.
 * @param waitMs - The wait in milliseconds.
 * @returns `"settled"` when the promise resolved or rejected in time, `"waiting"` when it did not.
 */
const outcomeWithin = async (promise: Promise<unknown>, waitMs: number): Promise<"settled" | "waiting"> => {
  const settled = promise.then(
    () => "settled" as const,
    () => "settled" as const,
  );
  const waited = new Promise<"waiting">((resolve) => {
    setTimeout(() => {
      resolve("waiting");
    }, waitMs);
  });
  return Promise.race([settled, waited]);
};

afterEach(async () => {
  globalThis.history.replaceState(null, "", testPageUrl);
  await stopMockWorker().catch(() => undefined);
  await startMockWorker();
});

test("a page without a mock search parameter starts the worker with the ready scenario", async () => {
  const response = await fetch(statusUrl);

  expect(response.status).toBe(200);
  await expect(response.json()).resolves.toEqual({ status: "Ready" });
});

test("the page's mock search parameter picks the scenario the worker starts with", async () => {
  await restartWithPageScenario("failed");

  const response = await fetch(statusUrl);

  expect(response.status).toBe(500);
  expect(response.headers.get("Content-Type")).toBe("application/problem+json");
  await expect(response.json()).resolves.toEqual(failedProblem);
});

test("the not-ready scenario on the page answers 200 with the status NotReady", async () => {
  await expect(restartWithPageScenario("not-ready")).resolves.toBeUndefined();

  const response = await fetch(statusUrl);

  expect(response.status).toBe(200);
  await expect(response.json()).resolves.toEqual({ status: "NotReady" });
});

test("the loading scenario on the page never answers", async () => {
  await expect(restartWithPageScenario("loading")).resolves.toBeUndefined();

  await expect(outcomeWithin(fetch(statusUrl), 300)).resolves.toBe("waiting");
});

/**
 * Applies the loading scenario, sends one status request and sees that it is still waiting after a short wait.
 *
 * @returns The request that the scenario holds.
 */
const sendHeldRequest = async (): Promise<{ readonly held: Promise<Response> }> => {
  await applyMockScenario("loading");
  const held = fetch(statusUrl);
  await expect(outcomeWithin(held, 300)).resolves.toBe("waiting");
  return { held };
};

/**
 * Sees that a held request got its answer, the body of the ready scenario.
 *
 * @param held - The request that the loading scenario held.
 */
const expectReleased = async (held: Promise<Response>): Promise<void> => {
  await expect(outcomeWithin(held, 2_000)).resolves.toBe("settled");
  const response = await held;
  await expect(response.json()).resolves.toEqual({ status: "Ready" });
};

test("a reset of the scenarios answers the request that the loading scenario holds", async () => {
  const { held } = await sendHeldRequest();

  resetMockScenarios();

  await expectReleased(held);
});

test("a stop of the worker answers the held request and does not wait for it", async () => {
  const { held } = await sendHeldRequest();

  await expect(outcomeWithin(stopMockWorker(), 2_000)).resolves.toBe("settled");

  await expectReleased(held);
});

test("an applied scenario answers until the scenarios are reset", async () => {
  await applyMockScenario("not-ready");
  const applied = await fetch(statusUrl);
  resetMockScenarios();
  const reset = await fetch(statusUrl);

  await expect(applied.json()).resolves.toEqual({ status: "NotReady" });
  await expect(reset.json()).resolves.toEqual({ status: "Ready" });
});

test("the failed scenario keeps server text and a trace id in its problem body", () => {
  const texts: readonly string[] = [failedProblem.title, failedProblem.detail, failedProblem.traceId];

  expect(failedProblem.status).toBe(500);
  expect(texts.filter((text) => text.trim() === "")).toEqual([]);
});

test("an unknown scenario on the page stops the start with an error", async () => {
  await expect(restartWithPageScenario("nope")).rejects.toThrow('The page names the unknown mock scenario "nope".');
});

test("scenario calls without a running worker throw", async () => {
  await stopMockWorker();

  await expect(applyMockScenario("ready")).rejects.toThrow("The mock worker is not running");
  expect(() => {
    resetMockScenarios();
  }).toThrow("The mock worker is not running");
});

test("a same-origin request outside the API passes through the worker", async () => {
  const response = await fetch("/mockServiceWorker.js");

  expect(response.ok).toBe(true);
});

test("an unhandled request fails when it goes to another origin or to the API path", () => {
  const appUrl = (path: string): string => new URL(path, globalThis.location.origin).href;

  expect(mustBeMocked({ request: new Request("https://example.com/") })).toBe(true);
  expect(mustBeMocked({ request: new Request(appUrl("/api/other")) })).toBe(true);
  expect(mustBeMocked({ request: new Request(appUrl("/src/app/main.tsx")) })).toBe(false);
});

test("an unhandled WebSocket fails only when it goes to another host or to the API path", () => {
  const socketTo = (url: string) => ({ connection: { client: { url: new URL(url) } } });
  const ownHost = globalThis.location.host;

  expect(mustBeMocked(socketTo(`ws://${ownHost}/?token=hmr`))).toBe(false);
  expect(mustBeMocked(socketTo("wss://example.com/live"))).toBe(true);
  expect(mustBeMocked(socketTo(`ws://${ownHost}/api/live`))).toBe(true);
  expect(mustBeMocked({ connection: {} })).toBe(true);
  expect(mustBeMocked(undefined)).toBe(true);
});
