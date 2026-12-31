import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { defineConfig, devices } from "@playwright/test";
import { runDatabaseFolder } from "./e2e/database-folder.ts";
import { runMailFolder } from "./e2e/mail-folder.ts";

const isCi = process.env["CI"] !== undefined;
const backendUrl = "http://localhost:5081";
const appUrl = "http://localhost:5174";
const backendProject = fileURLToPath(
  new URL("../../backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot", import.meta.url),
);
const databasePath = join(runDatabaseFolder(), "resume-constructor.db");

/**
 * The account settings of the backend of a run. The e-mails go into the mail folder of the run and their links point
 * at the app under test. The worker looks for an e-mail to send every 200 ms, so a test that waits for a caught
 * e-mail gets it at once. The password hash has few iterations, the same kind of e-mail may go to one account again
 * without a wait, and no limit by client address is reached: every test of every engine calls from one address. These
 * weak values are fit only for a test, so they exist only here, as environment variables of the backend this run
 * starts, and in no settings file of the backend.
 */
const accountSettings = {
  App__PublicAddress: appUrl,
  MailCatcher__Folder: runMailFolder(),
  Mail__PollInterval: "00:00:00.200",
  Account__PasswordHashIterations: "1000",
  Account__MailInterval: "00:00:00",
  RateLimits__SignUp__PermitLimit: "100000",
  RateLimits__SignIn__PermitLimit: "100000",
  RateLimits__ResendVerification__PermitLimit: "100000",
  RateLimits__ForgotPassword__PermitLimit: "100000",
};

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
        ...accountSettings,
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
