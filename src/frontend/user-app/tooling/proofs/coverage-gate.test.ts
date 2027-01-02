import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "vitest";
import { type CommandResult, runCommand } from "../proof-runner.ts";

const appDirectory = fileURLToPath(new URL("../..", import.meta.url));
const vitestPath = join(appDirectory, "node_modules", "vitest", "vitest.mjs");

/**
 * How long a coverage run may take. The real run takes every component test of the app, so it grows with the app; the
 * limit only ends a run that hangs.
 */
const coverageRunLimit = 570_000;

/**
 * How long a test of this file may take: longer than its run, because the run blocks the thread and has to end first.
 */
const coverageTestTimeout = coverageRunLimit + 30_000;

/**
 * How many characters of the end of the error output a failed assertion shows: the failed tests of the child run and
 * their errors stand there.
 */
const shownOutputLength = 6_000;

/**
 * Runs the component project with coverage in a child Vitest, as `pnpm run test:component` does.
 *
 * @param extraArgs - The arguments after `run --project component --coverage`.
 * @returns The exit code and the output of the run.
 */
const runComponentCoverage = (extraArgs: readonly string[]): CommandResult =>
  runCommand(
    process.execPath,
    [vitestPath, "run", "--project", "component", "--coverage", ...extraArgs],
    appDirectory,
    coverageRunLimit,
  );

test(
  "the coverage run fails when the lines of the measured set fall below the threshold",
  () => {
    const run = runComponentCoverage(["--config", "proofs/coverage-drop/vitest.config.ts", "src/shared/ui"]);
    const output = `${run.stdout}\n${run.stderr}`;

    expect(run.exitCode).not.toBe(0);
    expect(output).toMatch(/Coverage for lines \([\d.]+%\) does not meet global threshold \(90%\)/);
  },
  coverageTestTimeout,
);

test(
  "the real component run with coverage passes the gate",
  () => {
    const run = runComponentCoverage(["--coverage.reportsDirectory", ".vitest/coverage-clean"]);

    expect(run.stderr).not.toContain("does not meet global threshold");
    expect(run.exitCode, run.stderr.slice(-shownOutputLength)).toBe(0);
  },
  coverageTestTimeout,
);
