import { spawnSync } from "node:child_process";
import { copyFileSync, cpSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, symlinkSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, relative, sep } from "node:path";
import { fileURLToPath } from "node:url";
import { ESLint } from "eslint";
import { format, resolveConfig } from "prettier";

/**
 * One diagnostic of a tool run: the file it points at, relative to the sample folder (empty for a diagnostic with no
 * file), and its code or rule id.
 */
export interface ProofDiagnostic {
  readonly file: string;
  readonly code: string;
}

/**
 * The result of running a check against a proof sample: the exit code and every diagnostic it reported.
 */
export interface ProofResult {
  readonly exitCode: number;
  readonly codes: readonly string[];
  readonly diagnostics: readonly ProofDiagnostic[];
}

/**
 * The result of a command: its exit code and its output.
 */
export interface CommandResult {
  readonly exitCode: number;
  readonly stdout: string;
  readonly stderr: string;
}

const appDirectory = fileURLToPath(new URL("..", import.meta.url));
const tscPath = join(appDirectory, "node_modules", "typescript", "bin", "tsc");
const eslintPath = join(appDirectory, "node_modules", "eslint", "bin", "eslint.js");
const prettierConfigPath = join(appDirectory, ".prettierrc.json");
const localRulesDirectory = join("tooling", "eslint-rules");
const lintCopyFiles = [
  "eslint.config.ts",
  "package.json",
  "tsconfig.json",
  "tsconfig.app.json",
  "tsconfig.node.json",
  "tsconfig.test.json",
] as const;
const typeScriptDiagnosticPattern = /^(?:(.+?)\(\d+,\d+\): )?error (TS\d+):/gm;

/**
 * Runs a command to completion without a shell. A command that cannot start throws; a command killed by a signal
 * counts as exit code 1. The run blocks the thread, so the time limit of a test cannot end it: a command that may hang
 * gets its own limit, and throws when it is over.
 *
 * @param command - The executable to run.
 * @param args - Its arguments.
 * @param cwd - The folder to run it in.
 * @param timeLimit - After how many milliseconds the command is ended; it has no limit when absent.
 * @returns The exit code, standard output and standard error.
 */
export const runCommand = (
  command: string,
  args: readonly string[],
  cwd: string,
  timeLimit?: number,
): CommandResult => {
  const result = spawnSync(command, args, { cwd, encoding: "utf8", timeout: timeLimit });
  if (result.error !== undefined) {
    throw result.error;
  }
  return { exitCode: result.status ?? 1, stdout: result.stdout, stderr: result.stderr };
};

/**
 * Reads the `error TSnnnn` diagnostics from tsc output printed with `--pretty false`.
 *
 * @param output - The tsc output.
 * @returns The diagnostics in output order.
 */
export const parseTypeScriptDiagnostics = (output: string): readonly ProofDiagnostic[] =>
  [...output.matchAll(typeScriptDiagnosticPattern)].map((match) => ({ file: match[1] ?? "", code: match[2] ?? "" }));

/**
 * Type-checks a proof sample with its own `tsconfig.json`, which extends the app's real one, using the app's
 * installed TypeScript. tsc runs inside the sample folder, so diagnostic file paths are relative to it.
 *
 * @param sampleDirectory - The absolute path of the sample folder.
 * @returns The exit code, the distinct `TSnnnn` codes and every diagnostic tsc reported.
 */
export const runTypeCheck = (sampleDirectory: string): ProofResult => {
  const run = runCommand(
    process.execPath,
    [tscPath, "-p", "tsconfig.json", "--noEmit", "--pretty", "false"],
    sampleDirectory,
  );
  const diagnostics = parseTypeScriptDiagnostics(`${run.stdout}\n${run.stderr}`);
  return { exitCode: run.exitCode, codes: [...new Set(diagnostics.map((item) => item.code))], diagnostics };
};

/**
 * The result of a Prettier check of one file: whether the file is formatted, and the text Prettier would print.
 */
export interface FormatCheckResult {
  readonly formatted: boolean;
  readonly expected: string;
}

/**
 * A temporary copy of the app's lint setup with one proof sample in it.
 */
interface LintCopy {
  readonly root: string;
  readonly files: readonly string[];
}

const toPosixPath = (path: string): string => path.split(sep).join("/");

const filesUnder = (directory: string): readonly string[] =>
  readdirSync(directory, { recursive: true, withFileTypes: true })
    .filter((entry) => entry.isFile())
    .map((entry) => toPosixPath(relative(directory, join(entry.parentPath, entry.name))))
    .sort();

const createLintCopy = (sampleDirectory: string): LintCopy => {
  const root = mkdtempSync(join(tmpdir(), "user-app-lint-"));
  for (const file of lintCopyFiles) {
    copyFileSync(join(appDirectory, file), join(root, file));
  }
  cpSync(join(appDirectory, localRulesDirectory), join(root, localRulesDirectory), {
    recursive: true,
    filter: (source) => !source.endsWith(".test.ts"),
  });
  symlinkSync(join(appDirectory, "node_modules"), join(root, "node_modules"), "junction");
  const files = filesUnder(sampleDirectory);
  for (const file of files) {
    mkdirSync(dirname(join(root, file)), { recursive: true });
    copyFileSync(join(sampleDirectory, file), join(root, file));
  }
  return { root, files };
};

const removeLintCopy = (copy: LintCopy): void => {
  rmSync(copy.root, { recursive: true, force: true });
};

const lintScriptArguments = (root: string): readonly string[] => {
  const manifest: unknown = JSON.parse(readFileSync(join(root, "package.json"), "utf8"));
  const scripts: unknown =
    typeof manifest === "object" && manifest !== null && "scripts" in manifest ? manifest.scripts : undefined;
  const script: unknown =
    typeof scripts === "object" && scripts !== null && "lint" in scripts ? scripts.lint : undefined;
  if (typeof script !== "string" || !script.startsWith("eslint ")) {
    throw new Error("package.json has no lint script that runs eslint.");
  }
  return script.split(/\s+/).slice(1);
};

/**
 * Lints a proof sample with the app's real ESLint config through the ESLint Node API. The real `eslint.config.ts`, the
 * local rule plugin it imports from `tooling/eslint-rules/` (without its tests), `package.json` and the tsconfig files
 * are copied byte for byte into a temporary folder, `node_modules` is linked, and
 * the sample's files are copied in at the same relative paths, so the config's `files` globs and the TypeScript
 * project service see them as app files. Turning a rule off in the real config turns its proof red.
 *
 * @param sampleDirectory - The absolute path of the sample folder, laid out like the app (for example `src/x.ts`).
 * @returns Exit code 1 when ESLint reports any error or warning (as `--max-warnings 0` does), else 0; the distinct
 * rule ids; and every message as its file, relative to the sample folder, and its rule id.
 */
export const runLint = async (sampleDirectory: string): Promise<ProofResult> => {
  const diagnostics = (await runLintMessages(sampleDirectory)).map(({ file, code }) => ({ file, code }));
  return {
    exitCode: diagnostics.length > 0 ? 1 : 0,
    codes: [...new Set(diagnostics.map((item) => item.code))],
    diagnostics,
  };
};

/**
 * One ESLint message of a proof sample: its file relative to the sample folder, its rule id, its line and its text.
 */
export interface LintMessage extends ProofDiagnostic {
  readonly line: number;
  readonly message: string;
}

/**
 * Lints a proof sample like {@link runLint} and returns every message with its line and text, so a proof can assert
 * which import a rule reported and what the message names. Sample files that the real config ignores, such as a
 * stand-in for the generated client, are copied so imports resolve, but not linted, as in the real lint run.
 *
 * @param sampleDirectory - The absolute path of the sample folder, laid out like the app.
 * @returns Every message in file and line order.
 */
export const runLintMessages = async (sampleDirectory: string): Promise<readonly LintMessage[]> => {
  const copy = createLintCopy(sampleDirectory);
  try {
    const eslint = new ESLint({ cwd: copy.root });
    const linted: string[] = [];
    for (const file of copy.files) {
      if (!(await eslint.isPathIgnored(file))) {
        linted.push(file);
      }
    }
    const results = await eslint.lintFiles(linted);
    return results.flatMap((result) =>
      result.messages.map((message) => ({
        file: toPosixPath(relative(copy.root, result.filePath)),
        code: message.ruleId ?? `fatal: ${message.message}`,
        line: message.line,
        message: message.message,
      })),
    );
  } finally {
    removeLintCopy(copy);
  }
};

/**
 * Runs the app's real `lint` script, read from `package.json`, against a proof sample in the same temporary copy
 * that {@link runLint} uses, with extra arguments after the script's own, such as a `--rule` layer.
 *
 * @param sampleDirectory - The absolute path of the sample folder, laid out like the app.
 * @param extraArgs - Arguments added after the script's own arguments.
 * @returns The exit code and output of the ESLint command line.
 */
export const runLintCommand = (sampleDirectory: string, extraArgs: readonly string[]): CommandResult => {
  const copy = createLintCopy(sampleDirectory);
  try {
    return runCommand(process.execPath, [eslintPath, ...lintScriptArguments(copy.root), ...extraArgs], copy.root);
  } finally {
    removeLintCopy(copy);
  }
};

/**
 * Checks one file with Prettier's API and the app's real `.prettierrc.json`, the way `prettier --check` does.
 *
 * @param filePath - The absolute path of the file.
 * @returns Whether the file is already formatted, and the text Prettier prints for it.
 */
export const runFormatCheck = async (filePath: string): Promise<FormatCheckResult> => {
  const options = await resolveConfig(filePath, { config: prettierConfigPath, editorconfig: true });
  const text = readFileSync(filePath, "utf8");
  const expected = await format(text, { ...options, filepath: filePath });
  return { formatted: expected === text, expected };
};
