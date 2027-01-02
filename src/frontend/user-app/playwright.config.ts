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
 * without a wait, and no limit by client address is reached: every test of every engine calls from one address. No
 * test reaches the limit of library changes of one account either. These weak values are fit only for a test, so they
 * exist only here, as environment variables of the backend this run starts, and in no settings file of the backend.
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
  RateLimits__LibraryChange__PermitLimit: "100000",
};

/**
 * The Google settings of the backend of a run. The backend serves the stand-in of Google itself and asks it at its
 * own listening address of the run, so the authority names that address and not the one of a local run. The page
 * of the stand-in that a browser sees opens under `App__PublicAddress`, which is the address of the app under test,
 * so the guard of the tests against requests to a foreign origin sees no foreign request. The run also names the
 * stand-in as the provider and gives its two fixed client values, which are no secrets and are the values of the
 * Development settings file of the backend. They are repeated here because a backend in Development reads the user
 * secrets of the machine too, where a developer may keep the values of a real Google client: an environment
 * variable wins over a user secret, so the backend of a run never reads a developer's own values and no test
 * reaches Google. No limit of the Google sign-in by client address is reached: every test of every engine calls from
 * one address. The high limits are fit only for a test, as the weak account settings above are: they exist only
 * here, as environment variables of the backend this run starts, and in no settings file of the backend.
 */
const googleSettings = {
  Google__Provider: "StandIn",
  Google__Authority: `${backendUrl}/dev/google-stand-in`,
  Google__ClientId: "resume-constructor-local",
  Google__ClientSecret: "local-stand-in-not-a-secret",
  RateLimits__GoogleStart__PermitLimit: "100000",
  RateLimits__GoogleCallback__PermitLimit: "100000",
  RateLimits__GoogleSignUp__PermitLimit: "100000",
};

/**
 * The session setting of the backend of a run. The backend asks at most once a second whether the password of an
 * account was reset, or a way into it changed, since the cookie of a session was written; a real host asks every five
 * minutes. It is the run's own value, as the weak account settings above are: it exists only here, as an environment
 * variable of the backend this run starts, and in no settings file of the backend. The one second exists for two
 * tests, "a reset ends the session of another browser" of `e2e/password-reset.spec.ts` and "the other browser is
 * signed out after a change" of `e2e/google-ways-in.spec.ts`, which would else wait five minutes for the other browser
 * to be signed out. Every other spec holds with any value, also the sign-out of the browser that did the reset, which
 * the answer of the reset does.
 */
const sessionSettings = {
  Session__StampCheckInterval: "00:00:01",
};

/**
 * The settings of the Firefox the browser tests start. Firefox remembers what a form was sent with. When a test fills a
 * field with a remembered value and presses a button right after it, Firefox now and then keeps the press for itself:
 * the page gets the release of the mouse button and no press, so nothing happens. That was 20 of 880 presses with the
 * memory on and 0 of 880 with it off. The memory is a feature of the browser and no part of the app, so it is off here.
 */
const firefoxSettings = {
  "browser.formfill.enable": false,
};

export default defineConfig({
  testDir: "e2e",
  forbidOnly: isCi,
  retries: 0,
  use: {
    baseURL: appUrl,
    // A failed test leaves the record of every step, page and request beside its result, which CI keeps.
    trace: "retain-on-failure",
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
        ...googleSettings,
        ...sessionSettings,
      },
      reuseExistingServer: false,
      timeout: 180_000,
    },
    {
      name: "app",
      command: "vite build && vite preview --port 5174 --strictPort",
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
      use: { ...devices["Desktop Firefox"], launchOptions: { firefoxUserPrefs: firefoxSettings } },
    },
    {
      name: "webkit",
      use: { ...devices["Desktop Safari"] },
    },
  ],
});
