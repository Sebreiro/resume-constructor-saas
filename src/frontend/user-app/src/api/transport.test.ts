import { afterEach, expect, test, vi } from "vitest";
import { createTransport } from "./transport";

/**
 * Sends one request through a transport without retries, over a fetch stand-in that answers 204, and returns the
 * request the stand-in received: what the transport puts on the network.
 *
 * @param request - The request to send.
 * @returns The request the network received.
 */
const sentThroughTransport = async (request: Request): Promise<Request> => {
  const network = vi.fn<(input: Request) => Promise<Response>>(() =>
    Promise.resolve(new Response(null, { status: 204 })),
  );
  vi.stubGlobal("fetch", network);

  await createTransport({ retryLimit: 0 })(request);

  expect(network).toHaveBeenCalledOnce();
  const [received] = network.mock.calls[0] ?? [];
  if (received === undefined) {
    throw new Error("The network received no request.");
  }
  return received;
};

afterEach(() => {
  vi.unstubAllGlobals();
});

test("a GET through the transport carries the request header", async () => {
  const received = await sentThroughTransport(new Request("/api/service-status"));

  expect(received.method).toBe("GET");
  expect(received.headers.get("X-RC-Request")).toBe("1");
});

test("a POST through the transport carries the request header and its JSON content type", async () => {
  const request = new Request("/api/account/sign-up", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ email: "ada@example.test" }),
  });

  const received = await sentThroughTransport(request);

  expect(received.method).toBe("POST");
  expect(received.headers.get("X-RC-Request")).toBe("1");
  expect(received.headers.get("Content-Type")).toBe("application/json");
  await expect(received.json()).resolves.toEqual({ email: "ada@example.test" });
});

test("a request keeps same-origin credentials", async () => {
  const received = await sentThroughTransport(new Request("/api/service-status"));

  expect(received.credentials).toBe("same-origin");
});
