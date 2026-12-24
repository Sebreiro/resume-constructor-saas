import { expect, test } from "@playwright/test";

test("a browser test named like a component test", () => {
  expect("page".length).toBe(4);
});
