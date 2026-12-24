import { expect, test } from "@playwright/test";

test("a browser test in e2e", () => {
  expect("page".length).toBe(4);
});
