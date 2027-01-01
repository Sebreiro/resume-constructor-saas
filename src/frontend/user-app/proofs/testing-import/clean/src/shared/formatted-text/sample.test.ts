import { expect, test } from "vitest";
import { testName } from "@/shared/testing";

test("a test may take a helper of the tests", async () => {
  expect(testName()).toBe("Ada Lovelace");
  await expect(import("@/shared/testing")).resolves.toBeDefined();
});
