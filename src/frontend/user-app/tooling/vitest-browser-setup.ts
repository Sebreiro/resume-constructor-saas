import { afterAll, afterEach, beforeAll, beforeEach } from "vitest";
import { cleanup } from "vitest-browser-react";
import { page, server, userEvent } from "vitest/browser";
import { callsEnded } from "./open-calls";
import { resetMockScenarios, startMockWorker, stopMockWorker } from "@/api";
import "@/app/global.css";
import { initI18n } from "@/shared/i18n";

/**
 * What WebKit says when the service worker of the mock answers a request with a network error. A lost connection never
 * says it, so the client takes it for a failure it does not know.
 */
const brokenByWorker = "Response served by service worker is an error";

const { fetch: browserFetch } = globalThis;

/**
 * Lets a connection that a mock breaks end in every browser with the words of a lost connection that the client knows.
 */
const fetchAsWithoutWorker: typeof fetch = async (...request) => {
  try {
    return await browserFetch(...request);
  } catch (error) {
    throw error instanceof TypeError && error.message === brokenByWorker
      ? new TypeError("Failed to fetch", { cause: error })
      : error;
  }
};

beforeAll(async () => {
  globalThis.fetch = fetchAsWithoutWorker;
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

/**
 * In WebKit the service worker of the mock leaves the browser after the last test of a file. It would else serve the
 * modules of the next file, where Vitest then cannot put a spy in the place of a module. In Chromium it does no such
 * thing, and it has to stay there: the files that run at the same time share it.
 */
afterAll(async () => {
  await stopMockWorker();
  if (server.browser !== "webkit") {
    return;
  }
  const registrations = await navigator.serviceWorker.getRegistrations();
  await Promise.all(registrations.map((registration) => registration.unregister()));
});
