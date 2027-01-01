import { playwright } from "@vitest/browser-playwright";
import { defineConfig } from "vitest/config";

const componentBrowsers = ["chromium", "firefox", "webkit"] as const;

type ComponentBrowser = (typeof componentBrowsers)[number];

/**
 * Reads the browser the component tests run in from the variable `COMPONENT_BROWSER`. CI does not set it.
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

export default defineConfig({
  test: {
    coverage: {
      provider: "v8",
      include: ["src/**/*.{ts,tsx}"],
      exclude: ["src/api/generated/**", "src/**/*.test.{ts,tsx}", "src/app/main.tsx"],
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
