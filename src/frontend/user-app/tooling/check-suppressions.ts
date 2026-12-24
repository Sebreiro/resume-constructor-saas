import { execFileSync } from "node:child_process";
import { existsSync, readFileSync } from "node:fs";
import { join, relative, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";
import { parseRuleMatrix } from "./rule-matrix.ts";
import {
  checkSuppressions,
  formatHit,
  isScannedPath,
  suppressionRuleId,
  type ScannedFile,
  type SuppressionExemption,
} from "./suppressions.ts";

/**
 * What the suppression scan reads: the scanned files of the app and the exemption rows of the suppression rule.
 */
export interface SuppressionInput {
  readonly files: readonly ScannedFile[];
  readonly exemptions: readonly SuppressionExemption[];
}

const appDirectory = fileURLToPath(new URL("..", import.meta.url));

const git = (args: readonly string[]): string => execFileSync("git", args, { cwd: appDirectory, encoding: "utf8" });

/**
 * Collects the input of the suppression scan: the files of the app that `git ls-files` lists, except the known-bad
 * proof samples, each with its repository-relative path, and the exemption rows of the suppression rule from
 * `docs/rule-matrix.md`.
 *
 * @returns The input for {@link checkSuppressions}.
 */
export const collectSuppressionInput = (): SuppressionInput => {
  const repositoryRoot = git(["rev-parse", "--show-toplevel"]).trim();
  const appPath = relative(repositoryRoot, appDirectory).split(sep).join("/");
  const files = git(["ls-files", "-z"])
    .split("\0")
    .filter((path) => path.length > 0 && isScannedPath(path) && existsSync(join(appDirectory, path)))
    .map((path) => ({ path: `${appPath}/${path}`, text: readFileSync(join(appDirectory, path), "utf8") }));
  const matrix = parseRuleMatrix(readFileSync(join(appDirectory, "docs", "rule-matrix.md"), "utf8"));
  const exemptions = matrix.exemptions.filter((row) => row.ruleId === suppressionRuleId);
  return { files, exemptions };
};

const runCheck = (): number => {
  const input = collectSuppressionInput();
  const result = checkSuppressions(input.files, input.exemptions);
  for (const violation of result.violations) {
    console.error(violation);
  }
  if (result.violations.length > 0) {
    console.error(
      `Suppression scan failed with ${String(result.violations.length)} violation(s). Fix the code, or add an ` +
        `exemption row of ${suppressionRuleId} to docs/rule-matrix.md with the path and the exact subject.`,
    );
    return 1;
  }
  console.log(
    `Suppression scan passed: ${String(input.files.length)} files, and every suppression is an exemption row of ` +
      `${suppressionRuleId}:`,
  );
  for (const hit of result.exempted) {
    console.log(`  ${formatHit(hit)}`);
  }
  return 0;
};

const isEntryPoint = process.argv[1] !== undefined && resolve(process.argv[1]) === fileURLToPath(import.meta.url);

if (isEntryPoint) {
  process.exitCode = runCheck();
}
