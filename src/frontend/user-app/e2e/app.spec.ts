import { expect, test } from "./fixtures.ts";

test("the app shell renders into the root element", async ({ page }) => {
  await page.goto("/");

  await expect(page).toHaveTitle("Resume Constructor");
  await expect(page.locator("#root > *").first()).toBeAttached();
});

test("the sample screen shows the mocked greeting", async ({ page }) => {
  await page.goto("/");

  await expect(page.getByRole("heading", { level: 1, name: "Hello, world!" })).toBeVisible();
  await expect(page.getByText("Mood: Happy", { exact: true })).toBeVisible();
});

test("the sample screen centres its 1120 px page box and keeps the 24 px gutter below 1168 px", async ({ page }) => {
  await page.goto("/");
  const title = page.getByRole("heading", { level: 1, name: "Hello, world!" });
  await expect(title).toBeVisible();

  for (const [width, x, contentWidth] of [
    [1024, 24, 976],
    [1280, 80, 1120],
    [1440, 160, 1120],
  ] as const) {
    await page.setViewportSize({ width, height: 900 });
    expect(await title.boundingBox()).toMatchObject({ x, y: 16, width: contentWidth });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
});

test("the sample screen shows the loading line while the greeting has not arrived", async ({ page }) => {
  await page.goto("/?mock=loading");

  await expect(page.getByRole("heading", { level: 1 })).toHaveText("Sample greeting");
  await expect(page.getByRole("status")).toHaveText("Loading the greeting…");
  await expect(page.getByRole("button", { name: "Try again" })).toHaveCount(0);
});

test("the sample screen shows the mapped failure with its trace id and Try again", async ({ page }) => {
  await page.goto("/?mock=failed");

  await expect(page.getByRole("heading", { level: 1 })).toHaveText("Sample greeting");
  await expect(page.getByRole("alert")).toHaveText("The greeting service failed.");
  await expect(page.getByText("Trace ID: 00-sample-trace-00", { exact: true })).toBeVisible();
  await expect(page.getByRole("button", { name: "Try again" })).toBeVisible();
  await expect(page.getByRole("alert").getByRole("button")).toHaveCount(0);
  await expect(page.locator("body")).not.toContainText("InvalidOperationException");
  await expect(page.locator("body")).not.toContainText("traceId");
});
