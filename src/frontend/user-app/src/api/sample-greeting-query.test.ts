import { QueryClient } from "@tanstack/react-query";
import { afterEach, expect, expectTypeOf, test, vi } from "vitest";
import type { GreetingMood as MockGreetingMood } from "./generated/mocks/model/greeting-mood";
import type { GreetingMood } from "./generated/model/greeting-mood.zod";
import type { SampleGreetingResponse } from "./generated/model/sample-greeting-response.zod";
import { sampleGreeting } from "./mock-scenarios";
import { sampleGreetingQueryOptions } from "./sample-greeting-query";

/**
 * Reads the URL of the request a fetch call sent, whether the caller passed a `Request` or a URL.
 *
 * @param input - The first argument of the fetch call.
 * @returns The absolute request URL.
 */
const urlOf = (input: unknown): URL =>
  new URL(input instanceof Request ? input.url : String(input), globalThis.location.href);

afterEach(() => {
  vi.restoreAllMocks();
});

test("a name with a slash, a question mark and a hash reaches the mock as one encoded path segment", async () => {
  const fetchSpy = vi.spyOn(globalThis, "fetch");
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  const options = sampleGreetingQueryOptions({ name: "a/b?c#d" });

  const data = await queryClient.query(options);
  const paths = fetchSpy.mock.calls.map(([input]) => urlOf(input).pathname);

  expect(data).toEqual(sampleGreeting);
  expect(paths).toEqual(["/api/sample-greetings/a%2Fb%3Fc%23d"]);
  expect(options.queryKey).toEqual(["/api/sample-greetings/a%2Fb%3Fc%23d"]);
});

test("a name that the URL parser would resolve as a dot segment is rejected before any request", () => {
  const fetchSpy = vi.spyOn(globalThis, "fetch");

  for (const name of ["", ".", ".."]) {
    expect(() => sampleGreetingQueryOptions({ name }), JSON.stringify(name)).toThrow(RangeError);
  }
  expect(fetchSpy).not.toHaveBeenCalled();
  expect(sampleGreetingQueryOptions({ name: "a.." }).queryKey).toEqual(["/api/sample-greetings/a.."]);
});

test("the .NET-style mood enum is the string-literal union", () => {
  expectTypeOf<GreetingMood>().toEqualTypeOf<"Neutral" | "Happy" | "Formal">();
  expectTypeOf<MockGreetingMood>().toEqualTypeOf<"Neutral" | "Happy" | "Formal">();
  expectTypeOf<SampleGreetingResponse["mood"]>().toEqualTypeOf<"Neutral" | "Happy" | "Formal">();
});
