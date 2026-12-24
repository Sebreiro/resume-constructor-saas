import { readFileSync } from "node:fs";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "vitest";
import { runFormatCheck, runLint, runLintCommand } from "../proof-runner.ts";

const proofsDirectory = fileURLToPath(new URL("../../proofs/", import.meta.url));
const proofTimeout = 120_000;
const warningLayer = ["--rule", JSON.stringify({ "@typescript-eslint/no-floating-promises": "warn" })];

const sample = (rule: string, kind: "known-bad" | "clean"): string => join(proofsDirectory, rule, kind);

test(
  "a floating promise fails lint with @typescript-eslint/no-floating-promises",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(sample("lint-error", "known-bad"));

    expect(result.exitCode).not.toBe(0);
    expect(result.diagnostics).toEqual([
      { file: "src/shared/sample/save-draft.ts", code: "@typescript-eslint/no-floating-promises" },
    ]);
  },
);

test("the lint-error clean control passes lint", { timeout: proofTimeout }, async () => {
  const result = await runLint(sample("lint-error", "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});

test("a lint warning fails the lint script because of --max-warnings 0", { timeout: proofTimeout }, () => {
  const result = runLintCommand(sample("lint-warning", "known-bad"), warningLayer);
  const output = `${result.stdout}\n${result.stderr}`;

  expect(result.exitCode).toBe(1);
  expect(output).toContain("0 errors, 1 warning");
  expect(output).toContain("@typescript-eslint/no-floating-promises");
  expect(output).toContain("ESLint found too many warnings (maximum: 0)");
});

test(
  "the lint-warning clean control passes the lint script with the same warning layer",
  { timeout: proofTimeout },
  () => {
    const result = runLintCommand(sample("lint-warning", "clean"), warningLayer);

    expect(`${result.stdout}\n${result.stderr}`.trim()).toBe("");
    expect(result.exitCode).toBe(0);
  },
);

test("a 4-space indent and an unwrapped long call fail the Prettier check", { timeout: proofTimeout }, async () => {
  const file = join(sample("format-violation", "known-bad"), "greeting.ts");

  const result = await runFormatCheck(file);

  expect(result.formatted).toBe(false);
  expect(readFileSync(file, "utf8")).toContain("\n    [first, second, third, fourth]");
  expect(result.expected).toContain("\n  [first, second, third, fourth]");
  expect(result.expected).toContain('joinWords(\n  "Hello there, reader of this sample",\n');
});

test("the format-violation clean control passes the Prettier check", { timeout: proofTimeout }, async () => {
  const result = await runFormatCheck(join(sample("format-violation", "clean"), "greeting.ts"));

  expect(result.formatted).toBe(true);
});

test(
  "a non-null assertion fails lint with @typescript-eslint/no-non-null-assertion",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(sample("non-null-assertion", "known-bad"));

    expect(result.exitCode).not.toBe(0);
    expect(result.diagnostics).toEqual([
      { file: "src/shared/sample/first-letter.ts", code: "@typescript-eslint/no-non-null-assertion" },
    ]);
  },
);

test("the non-null-assertion clean control passes lint", { timeout: proofTimeout }, async () => {
  const result = await runLint(sample("non-null-assertion", "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});

test("a 121-character line fails lint with @stylistic/max-len", { timeout: proofTimeout }, async () => {
  const result = await runLint(sample("line-length", "known-bad"));

  expect(result.exitCode).not.toBe(0);
  expect(result.diagnostics).toEqual([{ file: "src/shared/sample/sample-message.ts", code: "@stylistic/max-len" }]);
});

test("the line-length clean control with a 120-character line passes lint", { timeout: proofTimeout }, async () => {
  const result = await runLint(sample("line-length", "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});

test(
  "a non-null assertion in a colocated test file fails lint like production code",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(sample("test-file-lint", "known-bad"));

    expect(result.exitCode).not.toBe(0);
    expect(result.diagnostics).toEqual([
      { file: "src/shared/sample/first-letter.test.ts", code: "@typescript-eslint/no-non-null-assertion" },
    ]);
  },
);

test("the test-file-lint clean control passes lint", { timeout: proofTimeout }, async () => {
  const result = await runLint(sample("test-file-lint", "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});
