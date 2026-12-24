import { copyFileSync, existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { afterEach, expect, test } from "vitest";
import { type CommandResult, runCommand } from "../proof-runner.ts";

const appDirectory = fileURLToPath(new URL("../..", import.meta.url));
const copiedFiles = ["package.json", "pnpm-lock.yaml", "pnpm-workspace.yaml", ".node-version"];
const installTimeout = 180_000;
const temporaryFolders: string[] = [];

const copyOfApp = (): string => {
  const folder = mkdtempSync(join(tmpdir(), "user-app-lockfile-"));
  temporaryFolders.push(folder);
  for (const name of copiedFiles) {
    copyFileSync(join(appDirectory, name), join(folder, name));
  }
  return folder;
};

const frozenInstall = (folder: string): CommandResult =>
  runCommand("pnpm", ["install", "--frozen-lockfile", "--offline", "--ignore-scripts"], folder);

afterEach(() => {
  for (const folder of temporaryFolders.splice(0)) {
    rmSync(folder, { recursive: true, force: true });
  }
});

test(
  "a frozen install fails with ERR_PNPM_OUTDATED_LOCKFILE when package.json no longer matches the lockfile",
  () => {
    const folder = copyOfApp();
    const packageJsonPath = join(folder, "package.json");
    const packageJson = JSON.parse(readFileSync(packageJsonPath, "utf8")) as {
      dependencies: Record<string, string>;
    };
    packageJson.dependencies["left-pad"] = "1.3.0";
    writeFileSync(packageJsonPath, JSON.stringify(packageJson, null, 2));

    const result = frozenInstall(folder);

    expect(result.exitCode).not.toBe(0);
    expect(`${result.stdout}\n${result.stderr}`).toContain("ERR_PNPM_OUTDATED_LOCKFILE");
    expect(readFileSync(join(folder, "pnpm-lock.yaml"), "utf8")).toBe(
      readFileSync(join(appDirectory, "pnpm-lock.yaml"), "utf8"),
    );
  },
  installTimeout,
);

test(
  "a frozen install fails with ERR_PNPM_FROZEN_LOCKFILE_WITH_OUTDATED_LOCKFILE when the lockfile is missing",
  () => {
    const folder = copyOfApp();
    const lockfilePath = join(folder, "pnpm-lock.yaml");
    rmSync(lockfilePath);

    const result = frozenInstall(folder);

    expect(result.exitCode).not.toBe(0);
    expect(`${result.stdout}\n${result.stderr}`).toContain("ERR_PNPM_FROZEN_LOCKFILE_WITH_OUTDATED_LOCKFILE");
    expect(existsSync(lockfilePath)).toBe(false);
  },
  installTimeout,
);

test(
  "a frozen install of the unchanged files succeeds offline with scripts off",
  () => {
    const folder = copyOfApp();

    const result = frozenInstall(folder);

    expect(`${result.stdout}\n${result.stderr}`).not.toContain("ERR_PNPM");
    expect(result.exitCode).toBe(0);
    expect(existsSync(join(folder, "node_modules", ".modules.yaml"))).toBe(true);
  },
  installTimeout,
);
