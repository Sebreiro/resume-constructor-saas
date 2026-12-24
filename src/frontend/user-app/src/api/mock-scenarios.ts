import type { RequestHandler } from "msw";

/**
 * The names of the mock scenarios: `result` answers with the fixed greeting, `loading` never answers, and `failed`
 * answers with a 500 problem-details body.
 */
export const mockScenarioNames = ["result", "loading", "failed"] as const;

/**
 * For the dev server and tests only. The name of one mock scenario.
 */
export type MockScenarioName = (typeof mockScenarioNames)[number];

/**
 * The fixed sample greeting of the `result` scenario, so the dev server and the tests see the same data on every run.
 */
export const sampleGreeting = { greeting: "Hello, world!", mood: "Happy" } as const;

/**
 * The problem-details body of the `failed` scenario. Its `detail` stands for server text the screen must never show.
 */
export const sampleProblem = {
  type: "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  title: "The greeting service failed.",
  status: 500,
  detail: "GreetingStore.Read threw InvalidOperationException at line 42.",
  traceId: "00-sample-trace-00",
} as const;

/**
 * Tells whether a text names a mock scenario.
 *
 * @param name - The text to check, for example the page's `mock` search parameter.
 * @returns `true` when the text is one of {@link mockScenarioNames}.
 */
export const isMockScenarioName = (name: string): name is MockScenarioName =>
  mockScenarioNames.some((scenario) => scenario === name);

/**
 * Builds the MSW handler of one scenario from the generated handler factory, with an override response. The generated
 * handler always answers 200, so the `failed` scenario answers on the generated handler's path with its own handler.
 * MSW and the generated mocks are loaded with dynamic imports, so the production bundle carries no mock code.
 *
 * @param name - The scenario.
 * @returns The handler for the fake `getSampleGreeting` operation.
 */
export const createMockScenarioHandler = async (name: MockScenarioName): Promise<RequestHandler> => {
  const [{ HttpResponse, delay, http }, { getGetSampleGreetingMockHandler }] = await Promise.all([
    import("msw"),
    import("./generated/mocks/sample/sample.msw"),
  ]);
  if (name === "loading") {
    return getGetSampleGreetingMockHandler(async () => {
      await delay("infinite");
      return sampleGreeting;
    });
  }
  if (name === "failed") {
    const { path } = getGetSampleGreetingMockHandler().info;
    return http.get(path, () =>
      HttpResponse.json(sampleProblem, {
        status: sampleProblem.status,
        headers: { "Content-Type": "application/problem+json" },
      }),
    );
  }
  return getGetSampleGreetingMockHandler(sampleGreeting);
};
