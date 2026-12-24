import { expect, test } from "vitest";

test("a component test named like a browser test", () => {
  expect("word".slice(0, 1)).toBe("w");
});
