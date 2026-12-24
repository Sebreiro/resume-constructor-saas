import { join } from "node:path";
import { fileURLToPath } from "node:url";
import ts from "typescript";
import { expect, test } from "vitest";
import { collectFileNameInput } from "../check-file-names.ts";
import { findFileNameProblems, type FileNameInput } from "../file-names.ts";
import { runLint, type ProofDiagnostic } from "../proof-runner.ts";

const proofsDirectory = fileURLToPath(new URL("../../proofs/", import.meta.url));
const proofTimeout = 60_000;

const sample = (folder: "known-bad" | "clean"): string => join(proofsDirectory, "kebab-case", folder);

const ruleSample = (rule: string, folder: "known-bad" | "clean"): string => join(proofsDirectory, rule, folder);

const inFile =
  (file: string) =>
  (diagnostic: ProofDiagnostic): boolean =>
    diagnostic.file === file;

const emptyInput: FileNameInput = {
  appPath: "src/frontend/user-app",
  paths: [],
  lintedPaths: new Set(),
  exemptions: [{ pathGlob: "src/frontend/user-app/docs/README.md", text: "README.md" }],
};

const problems = (paths: readonly string[], lintedPaths: readonly string[] = []): readonly string[] =>
  findFileNameProblems({ ...emptyInput, paths, lintedPaths: new Set(lintedPaths) });

test(
  "a PascalCase TypeScript file name fails lint with check-file/filename-naming-convention",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(sample("known-bad"));

    expect(result.exitCode).not.toBe(0);
    expect(result.diagnostics).toContainEqual({
      file: "src/shared/sample/BadName.ts",
      code: "check-file/filename-naming-convention",
    });
  },
);

test(
  "a PascalCase folder under src fails lint with check-file/folder-naming-convention",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(sample("known-bad"));

    expect(result.diagnostics).toEqual([
      { file: "src/shared/sample/BadName.ts", code: "check-file/filename-naming-convention" },
      { file: "src/shared/sample/SubFolder/sample-text.ts", code: "check-file/folder-naming-convention" },
    ]);
  },
);

test(
  "the kebab-case clean control with middle extensions and a kebab-case folder passes lint",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(sample("clean"));

    expect(result.diagnostics).toEqual([]);
    expect(result.exitCode).toBe(0);
  },
);

test("the file-name check reports a CSS file named BadName.module.css", () => {
  expect(problems(["src/features/sample/BadName.module.css"])).toEqual([
    'src/features/sample/BadName.module.css: the file name "BadName.module.css" is not kebab-case',
  ]);
});

test("the file-name check reports a folder that is not kebab-case once", () => {
  expect(problems(["docs/SubFolder/notes.md", "docs/SubFolder/more-notes.md"])).toEqual([
    'docs/SubFolder/: the folder "SubFolder" is not kebab-case',
  ]);
});

test("the file-name check passes kebab-case names with digits, middle extensions and leading dots", () => {
  expect(
    problems([
      "docs/decisions/0001-frontend-stack.md",
      "src/features/sample/sample-greeting-screen.module.css",
      "src/api/generated/model/greeting-mood.zod.ts",
      ".prettierrc.json",
      ".node-version",
      "tsconfig.app.json",
      "pnpm-lock.yaml",
      "public-dev/sample-worker.js",
    ]),
  ).toEqual([]);
});

test("the file-name check leaves the TypeScript files that ESLint lints to check-file", () => {
  expect(problems(["src/BadName.ts"], ["src/BadName.ts"])).toEqual([]);
  expect(problems(["proofs/sample/clean/src/BadName.ts"])).toEqual([
    'proofs/sample/clean/src/BadName.ts: the file name "BadName.ts" is not kebab-case',
  ]);
});

test("a file-name exemption row covers only its own file", () => {
  expect(problems(["docs/README.md", "src/README.md"])).toEqual([
    'src/README.md: the file name "README.md" is not kebab-case',
  ]);
});

test("the known-bad proof samples are outside the file-name check", () => {
  expect(problems(["proofs/kebab-case/known-bad/src/SubFolder/BadName.module.css"])).toEqual([]);
});

test("the real app's tracked file and folder names pass the file-name check", { timeout: proofTimeout }, async () => {
  const input = await collectFileNameInput();

  expect(findFileNameProblems(input)).toEqual([]);
  expect(input.paths).toContain("docs/README.md");
  expect(input.lintedPaths.has("src/app/app.tsx")).toBe(true);
  expect(input.lintedPaths.has("src/api/generated/endpoints/sample/sample.ts")).toBe(false);
});

test("a default export in every form fails lint with no-restricted-exports", { timeout: proofTimeout }, async () => {
  const result = await runLint(ruleSample("default-export", "known-bad"));

  expect(result.exitCode).not.toBe(0);
  expect(result.diagnostics).toEqual([
    { file: "src/shared/sample/default-from.ts", code: "no-restricted-exports" },
    { file: "src/shared/sample/direct-default.ts", code: "no-restricted-exports" },
    { file: "src/shared/sample/named-default.ts", code: "no-restricted-exports" },
    { file: "src/shared/sample/named-from.ts", code: "no-restricted-exports" },
    { file: "src/shared/sample/namespace-from.ts", code: "no-restricted-exports" },
  ]);
});

test("named exports and the default export of a tool config pass lint", { timeout: proofTimeout }, async () => {
  const result = await runLint(ruleSample("default-export", "clean"));

  expect(result.diagnostics).toEqual([]);
  expect(result.exitCode).toBe(0);
});

test(
  "an exported function, const, type, interface and class without TSDoc fail lint with jsdoc/require-jsdoc",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(ruleSample("tsdoc", "known-bad"));

    expect(result.exitCode).not.toBe(0);
    expect(result.diagnostics.filter(inFile("src/shared/sample/undocumented.ts"))).toEqual(
      Array.from({ length: 6 }, () => ({ file: "src/shared/sample/undocumented.ts", code: "jsdoc/require-jsdoc" })),
    );
  },
);

test("malformed TSDoc fails lint with tsdoc/syntax under TypeScript 6", { timeout: proofTimeout }, async () => {
  const result = await runLint(ruleSample("tsdoc", "known-bad"));

  expect(ts.version).toMatch(/^6\./);
  expect(result.diagnostics.filter(inFile("src/shared/sample/malformed.ts"))).toEqual([
    { file: "src/shared/sample/malformed.ts", code: "tsdoc/syntax" },
  ]);
});

test(
  "documented exports and an undocumented private helper pass the TSDoc rules",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(ruleSample("tsdoc", "clean"));

    expect(result.diagnostics).toEqual([]);
    expect(result.exitCode).toBe(0);
  },
);

test(
  "an index file below a module root, in the app shell or as index.tsx fails with check-file/filename-blocklist",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(ruleSample("nested-barrel", "known-bad"));

    expect(result.exitCode).not.toBe(0);
    expect(result.diagnostics).toEqual([
      { file: "src/api/parts/index.ts", code: "check-file/filename-blocklist" },
      { file: "src/app/index.ts", code: "check-file/filename-blocklist" },
      { file: "src/features/a/parts/index.ts", code: "check-file/filename-blocklist" },
      { file: "src/shared/b/index.tsx", code: "check-file/filename-blocklist" },
    ]);
  },
);

test(
  "an index.ts at the root of the api, a feature and a shared module passes lint",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(ruleSample("nested-barrel", "clean"));

    expect(result.diagnostics).toEqual([]);
    expect(result.exitCode).toBe(0);
  },
);

test(
  "a spec file under src and a test file under e2e fail lint with check-file/filename-blocklist",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(ruleSample("test-placement", "known-bad"));

    expect(result.exitCode).not.toBe(0);
    expect(result.diagnostics.filter((item) => item.code === "check-file/filename-blocklist")).toEqual([
      { file: "e2e/first-page.test.ts", code: "check-file/filename-blocklist" },
      { file: "src/shared/sample/first-letter.spec.ts", code: "check-file/filename-blocklist" },
    ]);
  },
);

test(
  "a colocated test file with a non-null assertion fails lint like production code",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(ruleSample("test-placement", "known-bad"));

    expect(result.diagnostics.filter(inFile("src/shared/sample/first-letter.test.ts"))).toEqual([
      { file: "src/shared/sample/first-letter.test.ts", code: "@typescript-eslint/no-non-null-assertion" },
    ]);
  },
);

test(
  "a colocated component test and an e2e spec pass the test-placement rules",
  { timeout: proofTimeout },
  async () => {
    const result = await runLint(ruleSample("test-placement", "clean"));

    expect(result.diagnostics).toEqual([]);
    expect(result.exitCode).toBe(0);
  },
);
