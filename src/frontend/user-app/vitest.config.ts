import { playwright } from "@vitest/browser-playwright";
import { defineConfig } from "vitest/config";

const componentBrowsers = ["chromium", "firefox", "webkit"] as const;

type ComponentBrowser = (typeof componentBrowsers)[number];

/**
 * Reads the browser the component tests run in from the variable `COMPONENT_BROWSER`. CI does not set it.
 *
 * In WebKit the tests of the library hold. About fifty of the account pages and of the sign-up, and the two of the tab
 * order of the header, fail there, and neither is a fault of the app:
 * - A test presses a button or a box with the pointer and then expects focus on it. Safari gives it none. A test that
 *   has to hold in WebKit too presses with `pressByKey` of `src/shared/testing`.
 * - A test expects the Tab key to stop at links. Safari skips them, unless the user turned that on.
 *
 * @returns The browser of the variable, and Chromium when it is not set.
 */
const readComponentBrowser = (): ComponentBrowser => {
  const name = process.env["COMPONENT_BROWSER"] ?? "chromium";
  const browser = componentBrowsers.find((known) => known === name);
  if (browser === undefined) {
    throw new Error(`COMPONENT_BROWSER is "${name}"; it takes one of ${componentBrowsers.join(", ")}.`);
  }
  return browser;
};

/**
 * Reads the port the component tests are served on from the variable `COMPONENT_PORT`, so two checkouts on one machine
 * can run them at the same time. CI does not set it.
 *
 * @returns The port of the variable, and nothing when it is not set: then the one port of Vitest is used.
 */
const readComponentPort = (): number | undefined => {
  const text = process.env["COMPONENT_PORT"];
  if (text !== undefined && !/^[1-9]\d{3,4}$/.test(text)) {
    throw new Error(`COMPONENT_PORT is "${text}"; it takes a port number from 1000.`);
  }
  return text === undefined ? undefined : Number(text);
};

const componentPort = readComponentPort();

/**
 * How long `expect.poll` of a component test waits, in milliseconds. The limit of Vitest is 1,000, and a request that
 * fails takes 900 of them by itself: the api module sends it again after 300 and after 600 milliseconds. A poll ends as
 * soon as its value is there, so the longer limit costs time only when a test fails.
 */
const pollTimeout = 5000;

export default defineConfig({
  test: {
    coverage: {
      provider: "v8",
      include: ["src/**/*.{ts,tsx}"],
      exclude: [
        "src/api/generated/**",
        "src/**/*.test.{ts,tsx}",
        "src/app/app-harness.tsx",
        "src/features/library/item-form-cases.tsx",
        "src/features/library/library-test-page.tsx",
        "src/features/library/section-cases.tsx",
        "src/features/resumes/composer-test-page.tsx",
        "src/features/resumes/resumes-test-page.tsx",
        "src/shared/testing/**",
        "src/app/main.tsx",
      ],
      thresholds: {
        lines: 90,
        branches: 80,
      },
    },
    projects: [
      {
        test: {
          name: "tooling",
          environment: "node",
          include: ["tooling/**/*.test.ts"],
        },
      },
      {
        extends: "./vite.config.ts",
        publicDir: "public-dev",
        optimizeDeps: {
          include: [
            "@faker-js/faker",
            "@tanstack/react-query",
            "@tanstack/react-router",
            "@tiptap/core",
            "@tiptap/extension-bold",
            "@tiptap/extension-document",
            "@tiptap/extension-paragraph",
            "@tiptap/extension-text",
            "@tiptap/extensions/undo-redo",
            "@tiptap/pm/model",
            "@tiptap/react",
            "i18next",
            "ky",
            "msw",
            "msw/browser",
            "react",
            "react-dom/client",
            "react-i18next",
            "react/jsx-dev-runtime",
            "vitest-browser-react",
            "zod/mini",
          ],
        },
        test: {
          name: "component",
          include: ["src/**/*.test.{ts,tsx}"],
          setupFiles: ["tooling/vitest-browser-setup.ts"],
          expect: { poll: { timeout: pollTimeout } },
          ...(componentPort === undefined ? {} : { api: { port: componentPort, strictPort: true } }),
          browser: {
            enabled: true,
            provider: playwright(),
            headless: true,
            instances: [{ browser: readComponentBrowser() }],
          },
        },
      },
    ],
  },
});
