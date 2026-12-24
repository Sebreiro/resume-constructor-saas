import { existsSync, readdirSync, readFileSync, statSync } from "node:fs";
import { join, relative, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";

const appDirectory = fileURLToPath(new URL("..", import.meta.url));

/**
 * The strings that mark mock code: the MSW worker script, the MSW browser setup, faker and the MSW console prefix.
 */
export const mockMarkers: readonly string[] = ["mockServiceWorker", "setupWorker", "@faker-js", "faker.", "[MSW]"];

/**
 * Scans every file of a folder's `dist/` for mock code.
 *
 * @param root - The app folder whose `dist/` is checked.
 * @returns One message per problem; empty when `dist/` exists, holds files and has no mock marker.
 */
export const checkDist = (root: string): readonly string[] => {
  const dist = join(root, "dist");
  if (!existsSync(dist) || !statSync(dist).isDirectory()) {
    return [`dist/ is missing in ${root}; run pnpm run build first`];
  }
  const files = readdirSync(dist, { recursive: true, withFileTypes: true })
    .filter((entry) => entry.isFile())
    .map((entry) => join(entry.parentPath, entry.name));
  if (files.length === 0) {
    return [`dist/ holds no files in ${root}; run pnpm run build first`];
  }
  return files.flatMap((file) => {
    const text = readFileSync(file, "utf8");
    const path = relative(root, file).split(sep).join("/");
    return mockMarkers
      .filter((marker) => text.includes(marker))
      .map((marker) => `${path} holds the mock marker ${JSON.stringify(marker)}`);
  });
};

const runCheck = (root: string): number => {
  const problems = checkDist(root);
  for (const problem of problems) {
    console.error(problem);
  }
  if (problems.length > 0) {
    console.error(`Production bundle check failed with ${String(problems.length)} problem(s).`);
    return 1;
  }
  console.log("Production bundle check passed: dist/ holds no mock code.");
  return 0;
};

const isEntryPoint = process.argv[1] !== undefined && resolve(process.argv[1]) === fileURLToPath(import.meta.url);

if (isEntryPoint) {
  process.exitCode = runCheck(resolve(process.argv[2] ?? appDirectory));
}
