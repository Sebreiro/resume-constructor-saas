import { mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";

/**
 * The environment variable that carries the database folder of a run from the process that made it to the processes
 * it starts. Playwright loads its config again in every worker process, and a worker must use the folder of the run
 * and neither make one of its own nor remove it.
 */
export const databaseFolderVariable = "RESUME_CONSTRUCTOR_E2E_DATABASE_FOLDER";

const removeFolder = (folder: string): void => {
  try {
    rmSync(folder, { recursive: true, force: true, maxRetries: 20, retryDelay: 100 });
  } catch (error) {
    console.error(`The e2e database folder ${folder} was not removed: ${String(error)}`);
  }
};

/**
 * Gives the folder that holds the SQLite database of one e2e run. The first process that asks makes a new folder in
 * the temp folder of the machine, passes it on in {@link databaseFolderVariable}, and removes it when the process
 * ends, with the database file and the `-wal` and `-shm` files SQLite leaves beside it. A process that inherits the
 * variable gets the same folder and leaves it in place.
 *
 * The folder is removed when the process ends, not in a Playwright global teardown: Playwright runs a global
 * teardown before it stops its web servers, so the backend would still hold the database file open, and Windows does
 * not delete an open file. The removal is tried again for two seconds, the time in which a stopped backend lets go
 * of the file; a folder that still cannot be removed is named in one line on the error output.
 *
 * @returns The absolute path of the folder.
 */
export const runDatabaseFolder = (): string => {
  const inherited = process.env[databaseFolderVariable];
  if (inherited !== undefined && inherited !== "") {
    return inherited;
  }
  const folder = mkdtempSync(join(tmpdir(), "resume-constructor-e2e-"));
  process.env[databaseFolderVariable] = folder;
  process.once("exit", () => {
    removeFolder(folder);
  });
  return folder;
};
