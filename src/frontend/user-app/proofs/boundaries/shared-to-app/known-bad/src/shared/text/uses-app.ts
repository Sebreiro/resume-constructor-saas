import { appName } from "../../app/app-name";
import { appTitle } from "@/app/app-name";
import type { AppName } from "@/app/app-name";

export { appName as appNameAgain } from "../../app/app-name";

/**
 * The app shell names this file reads, through imports the layer rule forbids.
 */
export const appNames: readonly AppName[] = [appName, appTitle];

/**
 * Loads the app shell name lazily, which the layer rule forbids too.
 *
 * @returns The app shell name.
 */
export const loadAppName = async (): Promise<AppName> =>
  (await import("@/app/app-name")).appName;
