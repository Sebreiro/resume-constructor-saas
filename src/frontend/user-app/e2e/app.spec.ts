import { expect, test } from "./fixtures.ts";

const statusPath = "/api/service-status";

const screenTitle = "One library, many resumes";

test("the app shell renders into the root element", async ({ page }) => {
  await page.goto("/");

  await expect(page).toHaveTitle("Resume Constructor");
  await expect(page.locator("#root > *").first()).toBeAttached();
});

test("the start screen shows the ready text from the real backend through the app's own origin", async ({ page }) => {
  const statusAnswered = page.waitForResponse((response) => new URL(response.url()).pathname === statusPath);
  await page.goto("/");
  const response = await statusAnswered;

  expect(new URL(response.url()).origin).toBe(new URL(page.url()).origin);
  expect(response.status()).toBe(200);
  expect(response.fromServiceWorker()).toBe(false);
  expect(await response.json()).toEqual({ status: "Ready" });
  await expect(page.getByRole("status")).toHaveText("The service is ready.");
  await expect(page.getByRole("alert")).toHaveCount(0);
});

test("the start screen centres its 1120 px page box and keeps the 24 px gutter below 1168 px", async ({ page }) => {
  await page.goto("/");
  const main = page.getByRole("main");
  const title = page.getByRole("heading", { level: 1, name: screenTitle });
  await expect(title).toBeVisible();

  for (const [width, x, contentWidth] of [
    [1024, 24, 976],
    [1280, 80, 1120],
    [1440, 160, 1120],
  ] as const) {
    await page.setViewportSize({ width, height: 900 });
    const mainBox = await main.boundingBox();
    const titleBox = await title.boundingBox();
    const pageBox = await title.locator("xpath=..").boundingBox();

    expect(pageBox).toMatchObject({ x, width: contentWidth });
    expect(titleBox?.x).toBe(x);
    expect((titleBox?.y ?? Number.NaN) - (mainBox?.y ?? Number.NaN)).toBe(16);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
});
