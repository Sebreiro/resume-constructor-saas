import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "vitest";
import { runLint } from "../proof-runner.ts";

const sampleDirectory = fileURLToPath(new URL("../../proofs/testing-import/", import.meta.url));
const proofTimeout = 120_000;

/**
 * Lints the known-bad sample and keeps the findings of one of its files.
 *
 * @param file - The file, relative to the sample.
 * @returns The rule id of every finding in the file, in line order.
 */
const codesIn = async (file: string): Promise<readonly string[]> => {
  const { diagnostics } = await runLint(join(sampleDirectory, "known-bad"));
  return diagnostics.filter((item) => item.file === file).map(({ code }) => code);
};

const inEveryForm = ["no-restricted-imports", "no-restricted-imports", "no-restricted-syntax"];

test(
  "a feature, a shared module and the app shell importing the test helpers fail lint",
  { timeout: proofTimeout },
  async () => {
    expect(await codesIn("src/features/sample/uses-helpers.ts")).toEqual(inEveryForm);
    expect(await codesIn("src/shared/ui/uses-helpers.ts")).toEqual(inEveryForm);
    expect(await codesIn("src/app/uses-helpers.ts")).toEqual(inEveryForm);
  },
);

test(
  "shared/i18n and shared/formatted-text importing the test helpers fail lint",
  { timeout: proofTimeout },
  async () => {
    expect(await codesIn("src/shared/i18n/uses-helpers.ts")).toEqual(inEveryForm);
    expect(await codesIn("src/shared/formatted-text/uses-helpers.ts")).toEqual(inEveryForm);
  },
);

test("a test file keeps every other ban on imports and raw HTML", { timeout: proofTimeout }, async () => {
  expect(await codesIn("src/features/sample/edits.test.ts")).toEqual([
    "no-restricted-imports",
    "no-restricted-imports",
    "no-restricted-syntax",
  ]);
});

test("a test and a harness of the tests importing the test helpers pass lint", { timeout: proofTimeout }, async () => {
  const result = await runLint(join(sampleDirectory, "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});
