import { createServer } from "node:http";
import type { Server } from "node:http";
import type { Page } from "@playwright/test";
import { expect, openGuardedContext, test } from "./fixtures.ts";

/**
 * Starts an HTTP server on `127.0.0.1`, an origin other than the app's `localhost`, that answers every request, so a
 * request to it fails only when the guard aborts it.
 *
 * @returns The running server and its root URL.
 */
const startForeignServer = async (): Promise<{ server: Server; url: string }> => {
  const server = createServer((_request, response) => {
    response.end("foreign");
  });
  await new Promise<void>((resolve) => {
    server.listen(0, "127.0.0.1", resolve);
  });
  const address = server.address();
  if (address === null || typeof address === "string") {
    throw new Error("The foreign server has no TCP address.");
  }
  return { server, url: `http://127.0.0.1:${String(address.port)}/` };
};

/**
 * The app's entry module, answered with an empty module in the proof, so the page is the app's own document served by
 * the dev server but no app script runs in it and it calls no backend. Service workers are blocked as well, so only
 * the guard can stop the request to the foreign server.
 */
const appEntry = "/src/app/main.tsx";

/**
 * The entry of the browser's local storage that the proof of the saved storage state writes and reads.
 */
const savedEntry = { key: "resume-constructor.e2e.second-context", value: "kept" } as const;

/**
 * Opens the app's own document in a page, with an empty module in place of the app's entry module.
 *
 * @param page - A page of a context of the test.
 */
const openAppDocument = async (page: Page): Promise<void> => {
  await page.route(appEntry, (route) => route.fulfill({ contentType: "text/javascript", body: "" }));
  await page.goto("/");
  await expect(page).toHaveTitle("Resume Constructor");
};

/**
 * Asks the foreign server for its root from inside a page.
 *
 * @param page - A page that shows the app's document.
 * @param url - The root URL of the foreign server.
 * @returns `answered` when the request reached the server, `failed` when it did not.
 */
const askForeignServer = (page: Page, url: string): Promise<string> =>
  page.evaluate(
    async (target) =>
      fetch(target, { mode: "no-cors" }).then(
        () => "answered",
        () => "failed",
      ),
    url,
  );

test.use({ serviceWorkers: "block" });

test("the guard records and aborts a request to a foreign origin", async ({ context, foreignRequests }) => {
  const { server, url } = await startForeignServer();
  try {
    const page = await context.newPage();
    await openAppDocument(page);

    const outcome = await askForeignServer(page, url);

    expect(outcome).toBe("failed");
    await expect.poll(() => foreignRequests).toEqual([url]);
  } finally {
    server.close();
  }
});

test("a second context is guarded too", async ({ browser, foreignRequests }) => {
  const { server, url } = await startForeignServer();
  const second = await openGuardedContext(browser, { serviceWorkers: "block" });
  try {
    const page = await second.newPage();
    await openAppDocument(page);

    const outcome = await askForeignServer(page, url);

    expect(outcome).toBe("failed");
    await expect.poll(() => foreignRequests).toEqual([url]);
  } finally {
    await second.close();
    server.close();
  }
});

test("a second context starts from a saved storage state", async ({ context, browser, foreignRequests }) => {
  const first = await context.newPage();
  await openAppDocument(first);
  await first.evaluate(({ key, value }) => {
    window.localStorage.setItem(key, value);
  }, savedEntry);
  const storageState = await context.storageState();
  await context.close();

  const second = await openGuardedContext(browser, { storageState, serviceWorkers: "block" });
  try {
    const page = await second.newPage();
    await openAppDocument(page);

    expect(await page.evaluate((key) => window.localStorage.getItem(key), savedEntry.key)).toBe(savedEntry.value);
  } finally {
    await second.close();
  }
  expect(foreignRequests).toEqual([]);
});

test("a foreign request of a second context fails a test that uses the guarded page", async ({ page, browser }) => {
  test.fail();
  const { server, url } = await startForeignServer();
  await openAppDocument(page);
  const second = await openGuardedContext(browser, { serviceWorkers: "block" });
  try {
    const secondPage = await second.newPage();
    await openAppDocument(secondPage);
    await askForeignServer(secondPage, url);
  } finally {
    await second.close();
    server.close();
  }
});

test("a second context cannot be opened by a test that has no guard", async ({ browser }) => {
  await expect(openGuardedContext(browser)).rejects.toThrow("openGuardedContext needs the guard of the test");
});
