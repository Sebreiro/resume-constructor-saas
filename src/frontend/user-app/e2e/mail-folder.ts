import { join } from "node:path";
import { runDatabaseFolder } from "./database-folder.ts";

/**
 * Gives the folder that holds the e-mails the backend of one e2e run catches: the folder `mail` inside the database
 * folder of the run. The backend makes it when it writes its first e-mail, and it goes with the database folder when
 * the run ends, so no e-mail and no link of a run stays on the disk. A worker process gets the same folder, because
 * it inherits the database folder of the run.
 *
 * @returns The absolute path of the folder, which may not exist yet.
 */
export const runMailFolder = (): string => join(runDatabaseFolder(), "mail");
