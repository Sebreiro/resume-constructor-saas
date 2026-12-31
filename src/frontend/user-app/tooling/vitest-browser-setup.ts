import { afterAll, afterEach, beforeAll } from "vitest";
import { resetMockScenarios, startMockWorker, stopMockWorker } from "@/api";
import "@/app/global.css";
import { initI18n } from "@/shared/i18n";

beforeAll(async () => {
  await startMockWorker();
  await initI18n("en");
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
