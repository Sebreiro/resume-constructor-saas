import { afterAll, afterEach, beforeAll } from "vitest";
import { resetMockScenarios, startMockWorker, stopMockWorker } from "@/api";
import "@/app/global.css";
import { initI18n } from "@/shared/i18n";

beforeAll(async () => {
  await startMockWorker();
  await initI18n("en");
});

afterEach(async () => {
  resetMockScenarios();
  await initI18n("en");
});

afterAll(async () => {
  await stopMockWorker();
});
