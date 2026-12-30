import { spawnSync } from "node:child_process";
import { existsSync, mkdirSync, mkdtempSync, readdirSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { basename, dirname, join } from "node:path";
import { afterEach, expect, test } from "vitest";
import { databaseFolderVariable } from "../e2e/database-folder.ts";

const helperAddress = new URL("../e2e/database-folder.ts", import.meta.url).href;

const databaseFiles = ["resume-constructor.db", "resume-constructor.db-wal", "resume-constructor.db-shm"];

/**
 * What the child process does: it asks for the database folder of the run twice, writes the files a SQLite database
 * leaves into it, and prints what it saw as one JSON line. Its arguments are the address of the helper module and the
 * names of the files.
 */
const childScript = `
  import { existsSync, writeFileSync } from "node:fs";
  import { join } from "node:path";
  const [helperAddress, ...fileNames] = process.argv.slice(1);
  const { runDatabaseFolder } = await import(helperAddress);
  const folder = runDatabaseFolder();
  for (const fileName of fileNames) {
    writeFileSync(join(folder, fileName), "data");
  }
  console.log(JSON.stringify({ folder, askedAgain: runDatabaseFolder(), existed: existsSync(folder) }));
`;

/**
 * What the child process printed.
 */
interface ChildReport {
  readonly folder: string;
  readonly askedAgain: string;
  readonly existed: boolean;
}

const temporaryFolders: string[] = [];

const newTempFolder = (): string => {
  const folder = mkdtempSync(join(tmpdir(), "e2e-database-folder-"));
  temporaryFolders.push(folder);
  return folder;
};

/**
 * Runs the child script in a Node process of its own, whose temp folder is the given folder.
 *
 * @param tempFolder - The folder the child process takes as the temp folder of the machine.
 * @param inheritedFolder - The database folder a parent process made, or `undefined` for the first process of a run.
 * @returns What the child printed; the child has ended when the call returns.
 */
const runChild = (tempFolder: string, inheritedFolder?: string): ChildReport => {
  const environment = Object.fromEntries(
    Object.entries(process.env).filter(([name]) => name !== databaseFolderVariable),
  );
  const result = spawnSync(
    process.execPath,
    ["--input-type=module", "--eval", childScript, helperAddress, ...databaseFiles],
    {
      encoding: "utf8",
      env: {
        ...environment,
        TMPDIR: tempFolder,
        TEMP: tempFolder,
        TMP: tempFolder,
        ...(inheritedFolder === undefined ? {} : { [databaseFolderVariable]: inheritedFolder }),
      },
    },
  );
  expect(result.stderr).toBe("");
  expect(result.status).toBe(0);
  return JSON.parse(result.stdout) as ChildReport;
};

afterEach(() => {
  for (const folder of temporaryFolders.splice(0)) {
    rmSync(folder, { recursive: true, force: true });
  }
});

test("a run makes one database folder in the temp folder and removes it with its files when it ends", () => {
  const tempFolder = newTempFolder();

  const report = runChild(tempFolder);

  expect(dirname(report.folder)).toBe(tempFolder);
  expect(basename(report.folder)).toMatch(/^resume-constructor-e2e-/);
  expect(report).toMatchObject({ askedAgain: report.folder, existed: true });
  expect(readdirSync(tempFolder)).toEqual([]);
});

test("a process that inherits the database folder of a run uses it and leaves it in place", () => {
  const tempFolder = newTempFolder();
  const runFolder = join(tempFolder, "resume-constructor-e2e-parent");
  mkdirSync(runFolder);

  const report = runChild(tempFolder, runFolder);

  expect(report).toEqual({ folder: runFolder, askedAgain: runFolder, existed: true });
  expect(readdirSync(tempFolder)).toEqual([basename(runFolder)]);
  expect(readdirSync(runFolder).sort()).toEqual([...databaseFiles].sort());
  expect(existsSync(runFolder)).toBe(true);
});
