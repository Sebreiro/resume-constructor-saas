import { execFileSync } from "node:child_process";
import { readFileSync } from "node:fs";
import { join, relative, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";
import { checkRuleMatrix, type RuleMatrixInput } from "./rule-matrix.ts";

const appDirectory = fileURLToPath(new URL("..", import.meta.url));

/**
 * The most output one git command may print, 64 MiB: the listing of every tracked file of the repository must fit.
 */
const gitOutputLimit = 64 * 1024 * 1024;

const git = (args: readonly string[], cwd: string): string =>
  execFileSync("git", args, { cwd, encoding: "utf8", maxBuffer: gitOutputLimit });

/**
 * Collects the input of the rule-matrix check from the working tree: the repository root from
 * `git rev-parse --show-toplevel`, the tracked files from `git ls-files`, and the app's docs. A doc that is not
 * tracked reads as empty, so the check reports it instead of failing to start.
 *
 * @returns The input for {@link checkRuleMatrix}.
 */
export const collectRuleMatrixInput = (): RuleMatrixInput => {
  const repositoryRoot = git(["rev-parse", "--show-toplevel"], appDirectory).trim();
  const trackedFiles = git(["ls-files", "-z"], repositoryRoot)
    .split("\0")
    .filter((path) => path.length > 0);
  const tracked = new Set(trackedFiles);
  const appPath = relative(repositoryRoot, appDirectory).split(sep).join("/");
  const readTrackedFile = (path: string): string =>
    tracked.has(path) ? readFileSync(join(repositoryRoot, path), "utf8") : "";
  const recordsPrefix = `${appPath}/docs/decisions/`;
  const decisionRecords = trackedFiles
    .filter((path) => path.startsWith(recordsPrefix) && path.endsWith(".md"))
    .map((path) => ({ name: path.slice(recordsPrefix.length), text: readTrackedFile(path) }));
  return {
    appPath,
    rulesText: readTrackedFile(`${appPath}/docs/rules.md`),
    matrixText: readTrackedFile(`${appPath}/docs/rule-matrix.md`),
    readmeText: readTrackedFile(`${appPath}/docs/README.md`),
    decisionRecords,
    trackedFiles,
    readTrackedFile,
  };
};

const runCheck = (): number => {
  const violations = checkRuleMatrix(collectRuleMatrixInput());
  for (const violation of violations) {
    console.error(violation);
  }
  if (violations.length > 0) {
    console.error(`Rule matrix check failed with ${String(violations.length)} violation(s).`);
    return 1;
  }
  console.log("Rule matrix check passed: every rule has a row, and every row a mechanism and an existing proof.");
  return 0;
};

const isEntryPoint = process.argv[1] !== undefined && resolve(process.argv[1]) === fileURLToPath(import.meta.url);

if (isEntryPoint) {
  process.exitCode = runCheck();
}
