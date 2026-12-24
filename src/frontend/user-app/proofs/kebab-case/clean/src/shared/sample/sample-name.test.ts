import { expect, test } from "vitest";

test("a kebab-case test file name keeps its middle extension", () => {
  expect("sample-name.test.ts".split(".")).toHaveLength(3);
});
