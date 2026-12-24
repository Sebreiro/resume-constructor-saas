import { expect, test } from "vitest";

test("the first letter of a word is its first character", () => {
  const letters = ["w", "o", "r", "d"];

  expect(letters[0]!.toUpperCase()).toBe("W");
});
