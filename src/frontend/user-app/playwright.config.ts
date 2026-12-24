import { defineConfig, devices } from "@playwright/test";

const isCi = process.env["CI"] !== undefined;
const appUrl = "http://localhost:5173";

export default defineConfig({
  testDir: "e2e",
  forbidOnly: isCi,
  retries: 0,
  use: {
    baseURL: appUrl,
  },
  webServer: {
    command: "pnpm dev",
    url: appUrl,
    reuseExistingServer: !isCi,
  },
  projects: [
    {
      name: "chromium",
      use: { ...devices["Desktop Chrome"] },
    },
    {
      name: "firefox",
      use: { ...devices["Desktop Firefox"] },
    },
    {
      name: "webkit",
      use: { ...devices["Desktop Safari"] },
    },
  ],
});
