import { testName } from "../shared/testing";

export type { testName as TestName } from "../shared/testing";

/**
 * Shows a value of a helper that is for the tests only, so the app would ship code no production check looks at.
 *
 * @returns The value.
 */
export const shownName = (): string => testName();

/**
 * Loads the helpers on demand, which ships them as well.
 *
 * @returns The helpers.
 */
export const loadHelpers = async (): Promise<unknown> => await import("../shared/testing");
