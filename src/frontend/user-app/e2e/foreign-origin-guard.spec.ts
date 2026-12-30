import { createServer } from "node:http";
import type { Server } from "node:http";
import { expect, test } from "./fixtures.ts";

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

test.use({ serviceWorkers: "block" });

test("the guard records and aborts a request to a foreign origin", async ({ context, foreignRequests }) => {
  const { server, url } = await startForeignServer();
  try {
    const page = await context.newPage();
    await page.route(appEntry, (route) => route.fulfill({ contentType: "text/javascript", body: "" }));
    await page.goto("/");
    await expect(page).toHaveTitle("Resume Constructor");

    const outcome = await page.evaluate(
      async (target) =>
        fetch(target, { mode: "no-cors" }).then(
          () => "answered",
          () => "failed",
        ),
      url,
    );

    expect(outcome).toBe("failed");
    await expect.poll(() => foreignRequests).toEqual([url]);
  } finally {
    server.close();
  }
});
