import { expect, test } from "vitest";
import { jobLine } from "./own-folder";

test("a test of the module may take the test runner", () => {
  expect(performance.now()).toBeGreaterThan(0);
  expect(jobLine({ company: "Example Works", location: "Lisbon" })).toBe("Example Works, Lisbon");
});
