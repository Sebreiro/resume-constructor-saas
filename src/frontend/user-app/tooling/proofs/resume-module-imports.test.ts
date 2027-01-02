import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "vitest";
import type { LintMessage } from "../proof-runner.ts";
import { runLint, runLintMessages } from "../proof-runner.ts";

const sampleDirectory = fileURLToPath(new URL("../../proofs/resume-module-imports/", import.meta.url));
const proofTimeout = 120_000;

/**
 * Lints the known-bad sample and keeps the findings of one of its files.
 *
 * @param file - The name of the file in the folder of the module.
 * @returns Every finding in the file, in line order.
 */
const messagesIn = async (file: string): Promise<readonly LintMessage[]> =>
  (await runLintMessages(join(sampleDirectory, "known-bad"))).filter(
    (item) => item.file === `src/shared/resume/${file}`,
  );

const codesIn = async (file: string): Promise<readonly string[]> => (await messagesIn(file)).map(({ code }) => code);

test("shared/resume importing anything from outside its folder fails lint", { timeout: proofTimeout }, async () => {
  const packageByName = "no-restricted-imports";
  const apiModule = "no-restricted-imports";
  const moduleBesideIt = "no-restricted-imports";
  const pathThatClimbsLater = "no-restricted-imports";
  const typeOnly = "no-restricted-imports";
  const reExport = "no-restricted-imports";
  const typeWithoutAnImport = "no-restricted-syntax";
  const packageOnDemand = "no-restricted-syntax";
  const neighbourOnDemand = "no-restricted-syntax";

  expect(await codesIn("outside-imports.ts")).toEqual([
    packageByName,
    apiModule,
    moduleBesideIt,
    pathThatClimbsLater,
    typeOnly,
    reExport,
    typeWithoutAnImport,
    packageOnDemand,
    neighbourOnDemand,
  ]);
});

test("shared/resume using a clock, chance or the browser fails lint", { timeout: proofTimeout }, async () => {
  const messages = await messagesIn("outside-world.ts");
  const nameOf = ({ message }: LintMessage): string | undefined => /'([\w.]+)'/.exec(message)?.[1];

  expect(messages.map((message) => `${message.code} ${String(nameOf(message))}`)).toEqual([
    "no-restricted-globals Date",
    "no-restricted-globals crypto",
    "no-restricted-globals performance",
    "no-restricted-globals window",
    "no-restricted-globals document",
    "no-restricted-globals navigator",
    "no-restricted-globals location",
    "no-restricted-globals localStorage",
    "no-restricted-globals sessionStorage",
    "no-restricted-globals fetch",
    "no-restricted-globals console",
    "no-restricted-globals globalThis",
    "no-restricted-globals self",
    "no-restricted-globals setTimeout",
    "no-restricted-globals setInterval",
    "no-restricted-globals queueMicrotask",
    "no-restricted-globals requestAnimationFrame",
    "no-restricted-properties Math.random",
  ]);
});

test("shared/resume and its tests keep every other ban", { timeout: proofTimeout }, async () => {
  const testHelpersByBothBans = ["no-restricted-imports", "no-restricted-imports"];

  expect(await codesIn("other-bans.ts")).toEqual([...testHelpersByBothBans, "no-restricted-syntax"]);
  expect(await codesIn("other-bans.test.ts")).toEqual([
    "no-restricted-imports",
    "no-restricted-imports",
    "no-restricted-syntax",
  ]);
});

test("shared/resume importing its neighbours passes lint", { timeout: proofTimeout }, async () => {
  const result = await runLint(join(sampleDirectory, "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});
