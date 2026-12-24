import { existsSync, readdirSync, readFileSync } from "node:fs";
import { join, relative, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";
import { runCommand } from "./proof-runner.ts";

const appDirectory = fileURLToPath(new URL("..", import.meta.url));

/**
 * The folders that hold generated output: the orval client and mocks, and the MSW worker script.
 */
export const generatedPaths: readonly string[] = ["src/api/generated", "public-dev"];

const snapshot = (root: string): ReadonlyMap<string, string> =>
  new Map(
    generatedPaths
      .map((folder) => join(root, folder))
      .filter((folder) => existsSync(folder))
      .flatMap((folder) => readdirSync(folder, { recursive: true, withFileTypes: true }))
      .filter((entry) => entry.isFile())
      .map((entry) => join(entry.parentPath, entry.name))
      .map((file) => [relative(root, file).split(sep).join("/"), readFileSync(file, "utf8")] as const),
  );

const changedFiles = (before: ReadonlyMap<string, string>, after: ReadonlyMap<string, string>): readonly string[] =>
  [...new Set([...before.keys(), ...after.keys()])].filter((path) => before.get(path) !== after.get(path)).sort();

/**
 * Regenerates the client and the worker in a folder with `pnpm run generate`, then lists every generated file that
 * the generation changed (a hand edit, committed or not, or output that no longer matches the fixture) and every file
 * under the generated folders that then differs from git or is untracked (fresh output that is not committed).
 *
 * @param root - The app folder to check, inside a git work tree.
 * @returns One message per problem; empty when the committed output is current.
 */
export const checkGenerated = (root: string): readonly string[] => {
  const before = snapshot(root);
  const generate = runCommand("pnpm", ["run", "generate"], root);
  if (generate.exitCode !== 0) {
    return [
      `pnpm run generate failed with exit code ${String(generate.exitCode)}:\n${generate.stdout}${generate.stderr}`,
    ];
  }
  const regenerated = changedFiles(before, snapshot(root)).map(
    (path) => `${path} differs from a fresh generation (a hand edit or stale output)`,
  );
  const status = runCommand(
    "git",
    ["status", "--porcelain=v1", "--untracked-files=all", "--", ...generatedPaths],
    root,
  );
  if (status.exitCode !== 0) {
    return [...regenerated, `git status failed in ${root}:\n${status.stderr}`];
  }
  const uncommitted = status.stdout
    .split("\n")
    .filter((line) => line.trim().length > 0)
    .map(
      (line) => `${line.slice(3)} differs from git after a fresh generation (git status ${line.slice(0, 2).trim()})`,
    );
  return [...regenerated, ...uncommitted];
};

const runCheck = (root: string): number => {
  const problems = checkGenerated(root);
  for (const problem of problems) {
    console.error(problem);
  }
  if (problems.length > 0) {
    console.error("Generated-code check failed: run pnpm run generate and commit the result.");
    return 1;
  }
  console.log("Generated-code check passed: the committed client and worker match a fresh generation.");
  return 0;
};

const isEntryPoint = process.argv[1] !== undefined && resolve(process.argv[1]) === fileURLToPath(import.meta.url);

if (isEntryPoint) {
  process.exitCode = runCheck(resolve(process.argv[2] ?? appDirectory));
}
