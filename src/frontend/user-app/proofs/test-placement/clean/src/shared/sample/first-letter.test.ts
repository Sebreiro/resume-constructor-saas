import { expect, test } from "vitest";

test("a colocated component test", () => {
  const letters = ["w", "o", "r", "d"];

  expect(letters[0]?.toUpperCase()).toBe("W");
});
