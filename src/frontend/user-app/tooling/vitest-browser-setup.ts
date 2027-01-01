import { afterAll, afterEach, beforeAll, beforeEach } from "vitest";
import { page, userEvent } from "vitest/browser";
import { resetMockScenarios, startMockWorker, stopMockWorker } from "@/api";
import "@/app/global.css";
import { initI18n } from "@/shared/i18n";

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
 * After each test the mocks answer as at the start, the browser's storage is empty and the interface is English
 * again. A signed-in session saves the language of its account, and a language choice is saved too, so a test
 * that left the storage as it was would change the test after it.
 */
afterEach(async () => {
  resetMockScenarios();
  window.localStorage.clear();
  await initI18n("en");
});

afterAll(async () => {
  await stopMockWorker();
});
