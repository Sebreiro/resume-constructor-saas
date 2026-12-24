import { afterEach, expect, test } from "vitest";
import { sampleProblem } from "./mock-scenarios";
import { applyMockScenario, mustBeMocked, resetMockScenarios, startMockWorker, stopMockWorker } from "./mock-worker";

const greetingUrl = "/api/sample-greetings/world";

const testPageUrl = globalThis.location.href;

/**
 * Restarts the mock worker on a page whose `mock` search parameter names a scenario, as a developer's `?mock=` URL
 * does, then puts the test page's own URL back.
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

afterEach(async () => {
  globalThis.history.replaceState(null, "", testPageUrl);
  await stopMockWorker().catch(() => undefined);
  await startMockWorker();
});

test("the page's mock search parameter picks the scenario the worker starts with", async () => {
  await restartWithPageScenario("failed");

  const response = await fetch(greetingUrl);

  expect(response.status).toBe(500);
  await expect(response.json()).resolves.toEqual(sampleProblem);
});

test("an unknown scenario on the page stops the start with an error", async () => {
  await expect(restartWithPageScenario("nope")).rejects.toThrow('The page names the unknown mock scenario "nope".');
});

test("scenario calls without a running worker throw", async () => {
  await stopMockWorker();

  await expect(applyMockScenario("result")).rejects.toThrow("The mock worker is not running");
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
