import { greetingName } from "../../api/generated/model/greeting-name";
import { greetingTitle } from "@/api/generated/model/greeting-name";
import type { GreetingName } from "@/api/generated/model/greeting-name";

export { greetingName as greetingNameAgain } from "../../api/generated/model/greeting-name";

/**
 * The greeting names this file reads, through imports the layer rule forbids.
 */
export const greetingNames: readonly GreetingName[] = [greetingName, greetingTitle];

/**
 * Loads the greeting name lazily, which the layer rule forbids too.
 *
 * @returns The greeting name.
 */
export const loadGreetingName = async (): Promise<GreetingName> =>
  (await import("@/api/generated/model/greeting-name")).greetingName;
