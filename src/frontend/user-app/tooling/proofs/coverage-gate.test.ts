import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "vitest";
import { type CommandResult, runCommand } from "../proof-runner.ts";

const appDirectory = fileURLToPath(new URL("../..", import.meta.url));
const vitestPath = join(appDirectory, "node_modules", "vitest", "vitest.mjs");
const coverageRunTimeout = 180_000;

/**
 * Runs the component project with coverage in a child Vitest, as `pnpm run test:component` does.
 *
 * @param extraArgs - The arguments after `run --project component --coverage`.
 * @returns The exit code and the output of the run.
 */
const runComponentCoverage = (extraArgs: readonly string[]): CommandResult =>
  runCommand(process.execPath, [vitestPath, "run", "--project", "component", "--coverage", ...extraArgs], appDirectory);

test(
  "a source file no test imports drops the component coverage below the lines threshold and fails the run",
  () => {
    const run = runComponentCoverage(["--config", "proofs/coverage-drop/vitest.config.ts"]);
    const output = `${run.stdout}\n${run.stderr}`;

    expect(run.exitCode).not.toBe(0);
    expect(output).toMatch(/Coverage for lines \([\d.]+%\) does not meet global threshold \(90%\)/);
  },
  coverageRunTimeout,
);

test(
  "the real component run with coverage passes the gate",
  () => {
    const run = runComponentCoverage(["--coverage.reportsDirectory", ".vitest/coverage-clean"]);

    expect(run.stderr).not.toContain("does not meet global threshold");
    expect(run.exitCode).toBe(0);
  },
  coverageRunTimeout,
);
