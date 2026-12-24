import { greetingQueryName } from "@/api";
import { buttonName } from "@/shared/ui";
import { searchName } from "./search-name";

/**
 * The search screen name, built from the api and shared indexes and a sibling file.
 */
export const searchScreenName = [greetingQueryName, buttonName, searchName].join(" ");

/**
 * Loads the shared button name lazily through the shared module's index.
 *
 * @returns The button name.
 */
export const loadButtonName = async (): Promise<string> => (await import("../../shared/ui")).buttonName;
