import { readFileSync } from "node:fs";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test } from "vitest";
import { runLintMessages, type LintMessage } from "../proof-runner.ts";

const proofsDirectory = fileURLToPath(new URL("../../proofs/boundaries/", import.meta.url));
const proofTimeout = 60_000;
const importLine = /from "|import\(/;

const sample = (edge: string, folder: "known-bad" | "clean"): string => join(proofsDirectory, edge, folder);

const importLines = (edge: string, file: string): readonly number[] =>
  readFileSync(join(sample(edge, "known-bad"), file), "utf8")
    .split("\n")
    .flatMap((text, index) => (importLine.test(text) ? [index + 1] : []));

const reportedIn = (messages: readonly LintMessage[], file: string): readonly LintMessage[] =>
  messages.filter((message) => message.file === file);

const expectEveryImportReported = async (edge: string, file: string, from: string, to: string): Promise<void> => {
  const messages = reportedIn(await runLintMessages(sample(edge, "known-bad")), file);
  const lines = importLines(edge, file);

  expect(lines).toHaveLength(5);
  expect(messages).toHaveLength(5);
  expect(messages.map((message) => message.line)).toEqual(lines);
  for (const message of messages) {
    expect(message.code).toBe("boundaries/dependencies");
    expect(message.message).toContain(`from elements of type "${from}"`);
    expect(message.message).toContain(`to elements of type "${to}"`);
  }
};

test(
  "a shared module importing a feature fails in all five import forms with boundaries/dependencies",
  { timeout: proofTimeout },
  async () => {
    await expectEveryImportReported("shared-to-feature", "src/shared/text/uses-feature.ts", "shared", "feature");
  },
);

test(
  "a shared module importing the app shell fails in all five import forms with boundaries/dependencies",
  { timeout: proofTimeout },
  async () => {
    await expectEveryImportReported("shared-to-app", "src/shared/text/uses-app.ts", "shared", "app");
  },
);

test(
  "a feature importing the app shell fails in all five import forms with boundaries/dependencies",
  { timeout: proofTimeout },
  async () => {
    await expectEveryImportReported("feature-to-app", "src/features/search/uses-app.ts", "feature", "app");
  },
);

test(
  "a feature importing another feature fails in all five import forms with boundaries/dependencies",
  { timeout: proofTimeout },
  async () => {
    await expectEveryImportReported("feature-to-feature", "src/features/search/uses-history.ts", "feature", "feature");
  },
);

test(
  "a feature importing the generated client fails in all five import forms with boundaries/dependencies",
  { timeout: proofTimeout },
  async () => {
    await expectEveryImportReported("generated", "src/features/search/uses-generated.ts", "feature", "generated");
  },
);

test(
  "the app shell and a shared module importing the generated client fail with boundaries/dependencies",
  { timeout: proofTimeout },
  async () => {
    const messages = await runLintMessages(sample("generated", "known-bad"));

    for (const [file, from] of [
      ["src/app/uses-generated.ts", "app"],
      ["src/shared/text/uses-generated.ts", "shared"],
    ] as const) {
      const reported = reportedIn(messages, file);
      expect(reported.map((message) => [message.code, message.line])).toEqual([["boundaries/dependencies", 1]]);
      expect(reported[0]?.message).toContain(`from elements of type "${from}"`);
      expect(reported[0]?.message).toContain('to elements of type "generated"');
    }
  },
);

test(
  "a source file outside every layer fails with boundaries/no-unknown-files",
  { timeout: proofTimeout },
  async () => {
    const messages = await runLintMessages(sample("unknown-file", "known-bad"));

    expect(messages.map(({ file, code }) => ({ file, code }))).toEqual([
      { file: "src/stray/stray-name.ts", code: "boundaries/no-unknown-files" },
    ]);
  },
);

test(
  "a feature importing a shared module past its index.ts fails with boundaries/dependencies",
  { timeout: proofTimeout },
  async () => {
    const messages = await runLintMessages(sample("deep-import", "known-bad"));

    expect(messages.map(({ file, code, line }) => ({ file, code, line }))).toEqual([
      { file: "src/features/search/uses-button.ts", code: "boundaries/dependencies", line: 1 },
    ]);
    expect(messages[0]?.message).toContain('to elements of type "shared"');
  },
);

test(
  "imports through module indexes, a sibling file and the api module's use of the generated client pass",
  { timeout: proofTimeout },
  async () => {
    const messages = await runLintMessages(sample("allowed-imports", "clean"));

    expect(messages).toEqual([]);
  },
);
