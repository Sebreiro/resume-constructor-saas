import { expect, test } from "vitest";

test("a colocated test with a non-null assertion", () => {
  const letters = ["w", "o", "r", "d"];

  expect(letters[0]!.toUpperCase()).toBe("W");
});
