import { readFileSync } from "node:fs";
import { join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { runCommand } from "./proof-runner.ts";

const appDirectory = fileURLToPath(new URL("..", import.meta.url));

/**
 * The backend monitoring route, built from parts so this file never holds it as a literal.
 */
export const monitoringRoute = ["", "health"].join("/");

const searchedFolders = ["src/", "e2e/", "contract/"];

const isSearched = (path: string): boolean =>
  searchedFolders.some((folder) => path.startsWith(folder)) ||
  path === "index.html" ||
  /^[^/]+\.config\.ts$/.test(path);

/**
 * Searches the tracked source files of a folder for the backend monitoring route: every file `git ls-files` lists
 * under `src/`, `e2e/` and `contract/`, `index.html`, and the `*.config.ts` files at the folder's top level.
 *
 * @param root - The app folder to search, inside a git work tree.
 * @returns One message per file that names the route, or one message when no tracked source file is found.
 */
export const checkNoBackendCalls = (root: string): readonly string[] => {
  const listing = runCommand("git", ["ls-files", "-z"], root);
  if (listing.exitCode !== 0) {
    return [`git ls-files failed in ${root}:\n${listing.stderr}`];
  }
  const files = listing.stdout.split("\0").filter((path) => path.length > 0 && isSearched(path));
  if (files.length === 0) {
    return [`no tracked source file found under ${root}`];
  }
  return files
    .filter((path) => readFileSync(join(root, path), "utf8").includes(monitoringRoute))
    .map((path) => `${path} names the backend monitoring route ${monitoringRoute}; frontend code never calls it`);
};

const runCheck = (root: string): number => {
  const problems = checkNoBackendCalls(root);
  for (const problem of problems) {
    console.error(problem);
  }
  if (problems.length > 0) {
    console.error(`Backend-call check failed with ${String(problems.length)} problem(s).`);
    return 1;
  }
  console.log("Backend-call check passed: no tracked source file names the backend monitoring route.");
  return 0;
};

const isEntryPoint = process.argv[1] !== undefined && resolve(process.argv[1]) === fileURLToPath(import.meta.url);

if (isEntryPoint) {
  process.exitCode = runCheck(resolve(process.argv[2] ?? appDirectory));
}
