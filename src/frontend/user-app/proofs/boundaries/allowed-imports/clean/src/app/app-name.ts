import { greetingQueryName } from "@/api";
import { searchScreenName } from "@/features/search";
import { buttonName } from "@/shared/ui";

/**
 * The app shell name, built from the feature, shared and api indexes.
 */
export const appName = [searchScreenName, buttonName, greetingQueryName].join(" ");
