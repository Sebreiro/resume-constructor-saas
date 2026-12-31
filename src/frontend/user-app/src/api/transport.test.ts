import { afterEach, expect, test, vi } from "vitest";
import { createTransport } from "./transport";

afterEach(() => {
  vi.unstubAllGlobals();
});

/**
 * What the network received for one request: the request itself, and its body as the network read it.
 */
interface Sent {
  /** The request the network received. */
  readonly request: Request;

  /** The body of that request as text; empty when it has none. */
  readonly body: string;
}

/**
 * Sends one request through a transport without retries, over a fetch stand-in that answers 204, and returns what
 * the stand-in received: what the transport puts on the network. The stand-in reads the body when the request
 * arrives, as the network does.
 *
 * @param request - The request to send.
 * @returns The request the network received, and its body.
 */
const sentThroughTransport = async (request: Request): Promise<Sent> => {
  const sent: Sent[] = [];
  vi.stubGlobal("fetch", async (input: Request): Promise<Response> => {
    sent.push({ request: input, body: await input.text() });
    return new Response(null, { status: 204 });
  });

  await createTransport({ retryLimit: 0 })(request);

  const [only, ...others] = sent;
  if (only === undefined || others.length > 0) {
    throw new Error(`The network received ${String(sent.length)} requests, but the test expected one.`);
  }
  return only;
};

test("a GET through the transport carries the request header", async () => {
  const { request } = await sentThroughTransport(new Request("/api/service-status"));

  expect(request.method).toBe("GET");
  expect(request.headers.get("X-RC-Request")).toBe("1");
});

test("a POST through the transport carries the request header and its JSON content type", async () => {
  const { request, body } = await sentThroughTransport(
    new Request("/api/account/sign-up", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ email: "ada@example.test" }),
    }),
  );

  expect(request.method).toBe("POST");
  expect(request.headers.get("X-RC-Request")).toBe("1");
  expect(request.headers.get("Content-Type")).toBe("application/json");
  expect(JSON.parse(body)).toEqual({ email: "ada@example.test" });
});

test("a request keeps same-origin credentials", async () => {
  const { request } = await sentThroughTransport(new Request("/api/service-status"));

  expect(request.credentials).toBe("same-origin");
});
