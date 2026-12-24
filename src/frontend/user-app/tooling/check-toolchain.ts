import { execFileSync } from "node:child_process";
import { readFileSync } from "node:fs";
import { join, relative, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";
import { allowBuildsExemptionsOf, checkToolchain, type ToolchainInput } from "./toolchain.ts";

const appDirectory = fileURLToPath(new URL("..", import.meta.url));

const runningPnpmVersion = (): string | undefined =>
  /\bpnpm\/(\S+)/.exec(process.env["npm_config_user_agent"] ?? "")?.[1];

/**
 * Collects the input of the toolchain check: the running Node and pnpm versions (pnpm from the user agent a package
 * script runs under), `.node-version`, `package.json`, `pnpm-workspace.yaml`, and the `allowBuilds` exemptions of
 * the rule matrix.
 *
 * @returns The input for {@link checkToolchain}.
 */
export const collectToolchainInput = (): ToolchainInput => {
  const read = (name: string): string => readFileSync(join(appDirectory, name), "utf8");
  const repositoryRoot = execFileSync("git", ["rev-parse", "--show-toplevel"], {
    cwd: appDirectory,
    encoding: "utf8",
  }).trim();
  const appPath = relative(repositoryRoot, appDirectory).split(sep).join("/");
  return {
    nodeVersion: process.versions.node,
    pnpmVersion: runningPnpmVersion(),
    nodeVersionFile: read(".node-version"),
    packageJson: JSON.parse(read("package.json")) as unknown,
    workspaceYaml: read("pnpm-workspace.yaml"),
    allowBuildsExemptions: allowBuildsExemptionsOf(read("docs/rule-matrix.md"), appPath),
  };
};

const runCheck = (): number => {
  const problems = checkToolchain(collectToolchainInput());
  for (const problem of problems) {
    console.error(problem);
  }
  if (problems.length > 0) {
    console.error(`Toolchain check failed with ${String(problems.length)} problem(s).`);
    return 1;
  }
  console.log("Toolchain check passed: Node and pnpm match their pins, and every dependency setting holds.");
  return 0;
};

const isEntryPoint = process.argv[1] !== undefined && resolve(process.argv[1]) === fileURLToPath(import.meta.url);

if (isEntryPoint) {
  process.exitCode = runCheck();
}
