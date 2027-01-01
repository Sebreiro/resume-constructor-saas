import { fileURLToPath } from "node:url";
import { resolveConfig } from "vite";
import { expect, test } from "vitest";
import config from "../vite.config.ts";

/**
 * The address of the backend the dev server forwards to, read as `vite.config.ts` reads it: the environment
 * variable `BACKEND_URL`, or the address of the backend's launch profile.
 */
const backendUrl = process.env["BACKEND_URL"] ?? "http://localhost:5080";

/**
 * The paths the dev server forwards to the backend: the routes of the product, and the page of the local stand-in
 * for Google sign-in, which the backend serves in development only.
 */
const forwardedPaths = ["/api/", "/dev/google-stand-in/"];

test("the dev server forwards exactly the product's routes and the stand-in's path", () => {
  expect(Object.keys(config.server?.proxy ?? {})).toEqual(forwardedPaths);
});

test("each forwarded path goes to the backend as it came: one target, no changed origin and no rewrite", () => {
  const proxy = config.server?.proxy ?? {};

  for (const path of forwardedPaths) {
    expect(proxy[path]).toStrictEqual({ target: backendUrl });
  }
});

test("the server of the built app, which the browser tests open, forwards the same paths", async () => {
  const configFile = fileURLToPath(new URL("../vite.config.ts", import.meta.url));

  const { preview } = await resolveConfig(
    { configFile, logLevel: "silent" },
    "serve",
    "production",
    "production",
    true,
  );

  expect(preview.proxy).toStrictEqual(config.server?.proxy);
});
