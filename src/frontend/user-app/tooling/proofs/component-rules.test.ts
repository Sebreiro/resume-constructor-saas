import { mkdtempSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "vitest";
import * as z from "zod/mini";
import { runCommand, runLint } from "../proof-runner.ts";

const appDirectory = fileURLToPath(new URL("../../", import.meta.url));
const proofsDirectory = join(appDirectory, "proofs");
const jscpdPath = join(appDirectory, "node_modules", "jscpd", "run-jscpd.js");
const jscpdConfigPath = join(appDirectory, ".jscpd.json");
const proofTimeout = 120_000;

const cloneLocation = z.object({ start: z.number(), end: z.number() });

const cloneReport = z.object({
  duplicates: z.array(z.object({ firstFile: cloneLocation, secondFile: cloneLocation })),
  statistics: z.object({ total: z.object({ sources: z.number() }) }),
});

/**
 * The result of a duplication check of a proof sample: the exit code and jscpd's JSON report.
 */
interface DuplicationResult {
  readonly exitCode: number;
  readonly report: z.infer<typeof cloneReport>;
}

const configuredMinLines = (): number =>
  z.object({ minLines: z.number() }).parse(JSON.parse(readFileSync(jscpdConfigPath, "utf8"))).minLines;

/**
 * Runs jscpd with the app's real `.jscpd.json` over the `src` folder of a proof sample, which mirrors the app's
 * `src/`, and reads its JSON report from a temporary folder outside the repository.
 *
 * @param sampleDirectory - The absolute path of the sample folder.
 * @returns The exit code and the parsed report.
 */
const runDuplication = (sampleDirectory: string): DuplicationResult => {
  const output = mkdtempSync(join(tmpdir(), "user-app-jscpd-"));
  try {
    const run = runCommand(
      process.execPath,
      [jscpdPath, "--config", jscpdConfigPath, "--reporters", "console,json", "--output", output, "src"],
      sampleDirectory,
    );
    const report = cloneReport.parse(JSON.parse(readFileSync(join(output, "jscpd-report.json"), "utf8")));
    return { exitCode: run.exitCode, report };
  } finally {
    rmSync(output, { recursive: true, force: true });
  }
};

const sample = (rule: string, kind: "known-bad" | "clean"): string => join(proofsDirectory, rule, kind);

test(
  "a component with 4 optional own props and native pass-through fails lint with local/max-optional-props",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(sample("optional-props", "known-bad"));

    expect(result.exitCode).not.toBe(0);
    expect(result.diagnostics).toEqual([
      { file: "src/shared/sample/option-button.tsx", code: "local/max-optional-props" },
    ]);
  },
);

test(
  "a component with 3 optional own props and native pass-through passes lint",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(sample("optional-props", "clean"));

    expect(result.diagnostics).toEqual([]);
    expect(result.exitCode).toBe(0);
  },
);

test(
  "two components sharing a block at the duplication threshold fail the duplication check with one clone",
  { timeout: proofTimeout },
  () => {
    const result = runDuplication(sample("duplication", "known-bad"));

    expect(result.exitCode).toBe(1);
    expect(result.report.statistics.total.sources).toBe(2);
    expect(result.report.duplicates.map(({ firstFile }) => firstFile.end - firstFile.start)).toEqual([
      configuredMinLines(),
    ]);
  },
);

test(
  "the same components sharing a block one line below the threshold pass the duplication check",
  { timeout: proofTimeout },
  () => {
    const result = runDuplication(sample("duplication", "clean"));

    expect(result.report.statistics.total.sources).toBe(2);
    expect(result.report.duplicates).toEqual([]);
    expect(result.exitCode).toBe(0);
  },
);
