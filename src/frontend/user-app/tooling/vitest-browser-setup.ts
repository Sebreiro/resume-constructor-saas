import { afterAll, afterEach, beforeAll } from "vitest";
import { resetMockScenarios, startMockWorker, stopMockWorker } from "@/api";
import "@/app/global.css";

beforeAll(async () => {
  await startMockWorker();
});

afterEach(() => {
  resetMockScenarios();
});

afterAll(async () => {
  await stopMockWorker();
});
