import { QueryClient } from "@tanstack/react-query";
import { afterEach, expect, expectTypeOf, test, vi } from "vitest";
import { ApiValidationError } from "./errors";
import type { ServiceReadiness as MockServiceReadiness } from "./generated/mocks/model/service-readiness";
import type { ServiceReadiness } from "./generated/model/service-readiness.zod";
import type { ServiceStatusResponseDto } from "./generated/model/service-status-response-dto.zod";
import { applyMockScenario } from "./mock-worker";
import { serviceStatusQueryOptions } from "./service-status-query";

/**
 * Reads the URL of the request a fetch call sent, whether the caller passed a `Request` or a URL.
 *
 * @param input - The first argument of the fetch call.
 * @returns The absolute request URL.
 */
const urlOf = (input: unknown): URL =>
  new URL(input instanceof Request ? input.url : String(input), globalThis.location.href);

const newQueryClient = (): QueryClient => new QueryClient({ defaultOptions: { queries: { retry: false } } });

afterEach(() => {
  vi.restoreAllMocks();
});

test("the ready scenario gives the status Ready, asked at the status address", async () => {
  const fetchSpy = vi.spyOn(globalThis, "fetch");
  const options = serviceStatusQueryOptions();

  const data = await newQueryClient().query(options);
  const paths = fetchSpy.mock.calls.map(([input]) => urlOf(input).pathname);

  expect(data).toEqual({ status: "Ready" });
  expect(paths).toEqual(["/api/service-status"]);
  expect(options.queryKey).toEqual(["/api/service-status"]);
});

test("the not-ready scenario gives the status NotReady", async () => {
  await applyMockScenario("not-ready");

  const data = await newQueryClient().query(serviceStatusQueryOptions());

  expect(data).toEqual({ status: "NotReady" });
});

test("a 2xx body with a status outside the contract rejects with ApiValidationError", async () => {
  vi.spyOn(globalThis, "fetch").mockResolvedValue(
    new Response(JSON.stringify({ status: "Starting" }), {
      status: 200,
      headers: { "Content-Type": "application/json" },
    }),
  );

  await expect(newQueryClient().query(serviceStatusQueryOptions())).rejects.toBeInstanceOf(ApiValidationError);
});

test("the status is asked once: the options turn off the refetch on window focus and on reconnect", () => {
  expect(serviceStatusQueryOptions()).toMatchObject({ refetchOnWindowFocus: false, refetchOnReconnect: false });
});

test("the .NET-style readiness enum is the string-literal union", () => {
  expectTypeOf<ServiceReadiness>().toEqualTypeOf<"Ready" | "NotReady">();
  expectTypeOf<MockServiceReadiness>().toEqualTypeOf<"Ready" | "NotReady">();
  expectTypeOf<ServiceStatusResponseDto["status"]>().toEqualTypeOf<"Ready" | "NotReady">();
});
