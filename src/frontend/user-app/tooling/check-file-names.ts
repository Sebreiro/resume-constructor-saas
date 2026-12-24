import { execFileSync } from "node:child_process";
import { readFileSync } from "node:fs";
import { join, relative, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";
import { ESLint } from "eslint";
import { fileNamesRuleId, findFileNameProblems, type FileNameInput } from "./file-names.ts";
import { parseRuleMatrix } from "./rule-matrix.ts";

const appDirectory = fileURLToPath(new URL("..", import.meta.url));
const lintedExtension = /\.tsx?$/;

const git = (args: readonly string[]): string => execFileSync("git", args, { cwd: appDirectory, encoding: "utf8" });

/**
 * Collects the input of the file-name check: the files of the app that `git ls-files` lists, relative to the app
 * folder; the TypeScript files among them that the app's ESLint config does not ignore, which the check-file rules
 * cover; and the exemption rows of the kebab-case rule from `docs/rule-matrix.md`.
 *
 * @returns The input for {@link findFileNameProblems}.
 */
export const collectFileNameInput = async (): Promise<FileNameInput> => {
  const repositoryRoot = git(["rev-parse", "--show-toplevel"]).trim();
  const appPath = relative(repositoryRoot, appDirectory).split(sep).join("/");
  const paths = git(["ls-files", "-z"])
    .split("\0")
    .filter((path) => path.length > 0);
  const eslint = new ESLint({ cwd: appDirectory });
  const lintedPaths = new Set<string>();
  for (const path of paths.filter((candidate) => lintedExtension.test(candidate))) {
    if (!(await eslint.isPathIgnored(path))) {
      lintedPaths.add(path);
    }
  }
  const matrix = parseRuleMatrix(readFileSync(join(appDirectory, "docs", "rule-matrix.md"), "utf8"));
  const exemptions = matrix.exemptions.filter((row) => row.ruleId === fileNamesRuleId);
  return { appPath, paths, lintedPaths, exemptions };
};

const runCheck = async (): Promise<number> => {
  const input = await collectFileNameInput();
  const problems = findFileNameProblems(input);
  for (const problem of problems) {
    console.error(problem);
  }
  if (problems.length > 0) {
    console.error(
      `File-name check failed with ${String(problems.length)} name(s) that are not kebab-case. Rename the file or ` +
        `folder and its imports, or add an exemption row of ${fileNamesRuleId} to docs/rule-matrix.md.`,
    );
    return 1;
  }
  console.log(
    `File-name check passed: every tracked file of the app that ESLint does not lint, and its folders, has a ` +
      `kebab-case name; check-file covers the ${String(input.lintedPaths.size)} linted TypeScript files.`,
  );
  return 0;
};

const isEntryPoint = process.argv[1] !== undefined && resolve(process.argv[1]) === fileURLToPath(import.meta.url);

if (isEntryPoint) {
  process.exitCode = await runCheck();
}
