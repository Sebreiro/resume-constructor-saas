import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "vitest";
import type { ProofDiagnostic } from "../proof-runner.ts";
import { runLint } from "../proof-runner.ts";

const proofsDirectory = fileURLToPath(new URL("../../proofs/", import.meta.url));
const proofTimeout = 120_000;

const sample = (rule: string, kind: "known-bad" | "clean"): string => join(proofsDirectory, rule, kind);

/**
 * Lints a known-bad sample and keeps the findings of one of its files.
 *
 * @param rule - The name of the sample.
 * @param file - The file, relative to the sample.
 * @returns The rule id of every finding in the file, in line order.
 */
const codesIn = async (rule: string, file: string): Promise<readonly string[]> => {
  const { diagnostics } = await runLint(sample(rule, "known-bad"));
  return diagnostics.filter((item: ProofDiagnostic) => item.file === file).map(({ code }) => code);
};

test(
  "a feature importing the editor packages by name, by sub-path, by re-export and by import() fails lint",
  { timeout: proofTimeout },
  async () => {
    expect(await codesIn("editor-import", "src/features/sample/uses-editor.ts")).toEqual([
      "no-restricted-imports",
      "no-restricted-imports",
      "no-restricted-imports",
      "no-restricted-syntax",
      "no-restricted-syntax",
    ]);
  },
);

test("shared/i18n importing the editor packages fails lint", { timeout: proofTimeout }, async () => {
  expect(await codesIn("editor-import", "src/shared/i18n/uses-editor.ts")).toEqual([
    "no-restricted-imports",
    "no-restricted-syntax",
  ]);
});

test("shared/formatted-text importing the translation library fails lint", { timeout: proofTimeout }, async () => {
  expect(await codesIn("editor-import", "src/shared/formatted-text/uses-translations.ts")).toEqual([
    "no-restricted-imports",
    "no-restricted-imports",
    "no-restricted-syntax",
  ]);
});

test("shared/formatted-text importing the editor packages passes lint", { timeout: proofTimeout }, async () => {
  const result = await runLint(sample("editor-import", "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});

test("every spelling of raw HTML fails lint with no-restricted-syntax", { timeout: proofTimeout }, async () => {
  const assignmentsByName = ["no-restricted-syntax", "no-restricted-syntax", "no-restricted-syntax"];
  const inBrackets = ["no-restricted-syntax", "@typescript-eslint/dot-notation"];
  const insertCallByName = ["no-restricted-syntax"];
  const objectKeys = ["no-restricted-syntax", "no-restricted-syntax"];
  const jsxAttribute = ["@eslint-react/dom-no-dangerously-set-innerhtml", "no-restricted-syntax"];

  expect(await codesIn("raw-html", "src/features/sample/raw-html.tsx")).toEqual([
    ...assignmentsByName,
    ...inBrackets,
    ...inBrackets,
    ...insertCallByName,
    ...inBrackets,
    ...objectKeys,
    ...jsxAttribute,
  ]);
});

test("raw HTML in shared/i18n fails lint", { timeout: proofTimeout }, async () => {
  expect(await codesIn("raw-html", "src/shared/i18n/raw-html.ts")).toEqual(["no-restricted-syntax"]);
});

test("raw HTML in shared/formatted-text fails lint", { timeout: proofTimeout }, async () => {
  expect(await codesIn("raw-html", "src/shared/formatted-text/raw-html.ts")).toEqual(["no-restricted-syntax"]);
});

test("a component that shows a text as a React element passes lint", { timeout: proofTimeout }, async () => {
  const result = await runLint(sample("raw-html", "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});
