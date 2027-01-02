import { expect, test } from "vitest";
import { runCommand } from "./proof-runner.ts";

const waitsFor = (milliseconds: number): readonly string[] => ["-e", `setTimeout(() => {}, ${String(milliseconds)})`];

test("a command that runs longer than its time limit is ended and throws", () => {
  const startedAt = performance.now();

  expect(() => runCommand(process.execPath, waitsFor(4_000), import.meta.dirname, 300)).toThrow("ETIMEDOUT");
  expect(performance.now() - startedAt).toBeLessThan(3_000);
});

test("a command that ends within its time limit gives its exit code", () => {
  expect(runCommand(process.execPath, waitsFor(0), import.meta.dirname, 30_000).exitCode).toBe(0);
});
