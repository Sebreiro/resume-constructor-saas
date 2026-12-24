import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "vitest";
import { runTypeCheck } from "../proof-runner.ts";

const proofsDirectory = fileURLToPath(new URL("../../proofs/", import.meta.url));
const proofTimeout = 60_000;

const sample = (rule: string, kind: "known-bad" | "clean"): string => join(proofsDirectory, rule, kind);

test("a string assigned to a number fails with TS2322", { timeout: proofTimeout }, () => {
  const result = runTypeCheck(sample("type-error", "known-bad"));

  expect(result.exitCode).not.toBe(0);
  expect(result.codes).toContain("TS2322");
});

test("the type-error clean control compiles", { timeout: proofTimeout }, () => {
  const result = runTypeCheck(sample("type-error", "clean"));

  expect(result.codes).toEqual([]);
  expect(result.exitCode).toBe(0);
});

test("an untyped parameter fails with TS7006", { timeout: proofTimeout }, () => {
  const result = runTypeCheck(sample("implicit-any", "known-bad"));

  expect(result.exitCode).not.toBe(0);
  expect(result.codes).toContain("TS7006");
});

test("the implicit-any clean control compiles", { timeout: proofTimeout }, () => {
  const result = runTypeCheck(sample("implicit-any", "clean"));

  expect(result.codes).toEqual([]);
  expect(result.exitCode).toBe(0);
});

test("an enum and a namespace each fail with TS1294", { timeout: proofTimeout }, () => {
  const result = runTypeCheck(sample("enum-namespace", "known-bad"));

  expect(result.exitCode).not.toBe(0);
  expect(result.diagnostics).toEqual(
    expect.arrayContaining([
      expect.objectContaining({ file: "enum.ts", code: "TS1294" }),
      expect.objectContaining({ file: "namespace.ts", code: "TS1294" }),
    ]),
  );
});

test("the enum-namespace clean control compiles", { timeout: proofTimeout }, () => {
  const result = runTypeCheck(sample("enum-namespace", "clean"));

  expect(result.codes).toEqual([]);
  expect(result.exitCode).toBe(0);
});
