import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "vitest";
import { runLint, runLintMessages } from "../proof-runner.ts";

const proofsDirectory = fileURLToPath(new URL("../../proofs/", import.meta.url));
const proofTimeout = 120_000;

const sample = (rule: string, kind: "known-bad" | "clean"): string => join(proofsDirectory, rule, kind);

test(
  "a component body of 61 lines with JSX fails lint with local/max-body-lines",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(sample("body-length", "known-bad"));

    expect(result.exitCode).not.toBe(0);
    expect(result.diagnostics).toEqual([{ file: "src/shared/sample/long-panel.tsx", code: "local/max-body-lines" }]);
  },
);

test("a component body of 60 lines with JSX passes lint", { timeout: proofTimeout }, async () => {
  const result = await runLint(sample("body-length", "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});

test(
  "a line comment and a JSX comment inside function bodies fail lint with local/no-body-comments",
  { timeout: proofTimeout },
  async () => {
    const messages = await runLintMessages(sample("body-comment", "known-bad"));

    expect(messages).toHaveLength(2);
    expect(messages.map(({ file, code, line }) => ({ file, code, line }))).toEqual([
      { file: "src/shared/sample/commented-panel.tsx", code: "local/no-body-comments", line: 9 },
      { file: "src/shared/sample/commented-panel.tsx", code: "local/no-body-comments", line: 20 },
    ]);
  },
);

test("TSDoc above a function and comments outside function bodies pass lint", { timeout: proofTimeout }, async () => {
  const result = await runLint(sample("body-comment", "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});
