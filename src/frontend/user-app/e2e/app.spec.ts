import { expect, test } from "./fixtures.ts";

test("the app shell renders into the root element", async ({ page }) => {
  await page.goto("/");

  await expect(page).toHaveTitle("Resume Constructor");
  await expect(page.locator("#root > *").first()).toBeAttached();
});
