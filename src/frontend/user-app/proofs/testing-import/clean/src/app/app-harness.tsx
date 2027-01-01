import { testName } from "@/shared/testing";

/**
 * A harness of the tests, which is no test file itself.
 *
 * @returns The name in it.
 */
export const harnessName = (): string => testName();
