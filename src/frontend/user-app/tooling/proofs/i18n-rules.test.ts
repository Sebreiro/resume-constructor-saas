import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "vitest";
import { runLint } from "../proof-runner.ts";

const proofsDirectory = fileURLToPath(new URL("../../proofs/", import.meta.url));
const proofTimeout = 120_000;

const sample = (rule: string, kind: "known-bad" | "clean"): string => join(proofsDirectory, rule, kind);

test(
  "a file outside shared/i18n importing the translation library fails with no-restricted-imports",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(sample("i18n-import", "known-bad"));

    expect(result.exitCode).not.toBe(0);
    expect(result.diagnostics).toEqual([
      { file: "src/features/sample/translated-title.ts", code: "no-restricted-imports" },
      { file: "src/features/sample/translated-title.ts", code: "no-restricted-imports" },
      { file: "src/features/sample/translated-title.ts", code: "no-restricted-syntax" },
    ]);
  },
);

test("shared/i18n importing the translation library passes", { timeout: proofTimeout }, async () => {
  const result = await runLint(sample("i18n-import", "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});
