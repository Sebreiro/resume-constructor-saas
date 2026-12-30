import { randomUUID } from "node:crypto";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { defineConfig, devices } from "@playwright/test";

const isCi = process.env["CI"] !== undefined;
const backendUrl = "http://localhost:5081";
const appUrl = "http://localhost:5174";
const backendProject = fileURLToPath(
  new URL("../../backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot", import.meta.url),
);
const databasePath = join(tmpdir(), `resume-constructor-e2e-${randomUUID()}.db`);

export default defineConfig({
  testDir: "e2e",
  forbidOnly: isCi,
  retries: 0,
  use: {
    baseURL: appUrl,
  },
  webServer: [
    {
      name: "backend",
      command: `dotnet run --project "${backendProject}" -c Release --no-launch-profile${isCi ? " --no-build" : ""}`,
      url: `${backendUrl}/api/service-status`,
      env: {
        ASPNETCORE_URLS: backendUrl,
        ASPNETCORE_ENVIRONMENT: "Development",
        Database__Path: databasePath,
      },
      reuseExistingServer: false,
      timeout: 180_000,
    },
    {
      name: "app",
      command: "vite --port 5174 --strictPort",
      url: appUrl,
      env: {
        BACKEND_URL: backendUrl,
      },
      reuseExistingServer: false,
    },
  ],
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
