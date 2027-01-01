import { afterAll, afterEach, beforeAll, beforeEach, vi } from "vitest";
import { cleanup } from "vitest-browser-react";
import { page, userEvent } from "vitest/browser";
import { resetMockScenarios, startMockWorker, stopMockWorker } from "@/api";
import "@/app/global.css";
import { initI18n } from "@/shared/i18n";

/**
 * The calls of the api module that have not ended. A call ends after its last try: a failed read is sent again after a
 * pause, in which no request runs.
 */
const openCalls = vi.hoisted(() => new Set<Promise<unknown>>());

vi.mock(import("../src/api/http-client"), async (importOriginal) => {
  const original = await importOriginal();
  const httpClient: typeof original.httpClient = (url, options) => {
    const call = original.httpClient(url, options);
    const ended = call
      .catch(() => undefined)
      .finally(() => {
        openCalls.delete(ended);
      });
    openCalls.add(ended);
    return call;
  };
  return { ...original, httpClient };
});

/**
 * Waits until no call runs, also none that the app makes because of the end of another one.
 */
const callsEnded = async (): Promise<void> => {
  while (openCalls.size > 0) {
    await Promise.all(openCalls);
    await new Promise<void>((resolve) => {
      setTimeout(resolve);
    });
  }
};

beforeAll(async () => {
  await startMockWorker();
  await initI18n("en");
});

/**
 * Before each test the pointer moves to the last corner of the window, where no screen has a control. The browser
 * keeps one pointer for all tests and all test files, and a control that is drawn under it takes its hover look, so a
 * test that left the pointer anywhere else would change the colors the test after it reads.
 */
beforeEach(async () => {
  await userEvent.hover(page.elementLocator(document.documentElement), {
    position: { x: window.innerWidth - 1, y: window.innerHeight - 1 },
    force: true,
  });
});

/**
 * After each test its page leaves, and the test ends only when no call of it runs. A request of a call that still runs
 * would be counted in the next test, and at the end of a file it would reach the test server. The first reset answers
 * the requests that a mock holds, and the second one forgets what came after it.
 *
 * Then the mocks answer as at the start, the browser's storage is empty and the interface is English again. A
 * signed-in session saves the language of its account, and a language choice is saved too, so a test that left the
 * storage as it was would change the test after it.
 */
afterEach(async () => {
  await cleanup();
  resetMockScenarios();
  await callsEnded();
  resetMockScenarios();
  window.localStorage.clear();
  await initI18n("en");
});

afterAll(async () => {
  await stopMockWorker();
});
