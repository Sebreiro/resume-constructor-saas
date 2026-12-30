import type { RequestHandler } from "msw";

/**
 * The names of the mock scenarios of the status operation: `ready` answers that the service is ready, `not-ready`
 * that it is not, `loading` never answers, and `failed` answers with a 500 problem-details body.
 */
export const mockScenarioNames = ["ready", "not-ready", "loading", "failed"] as const;

/**
 * For the dev server and tests only. The name of one mock scenario.
 */
export type MockScenarioName = (typeof mockScenarioNames)[number];

/**
 * The fixed body of the `ready` scenario, so the dev server and the tests see the same data on every run.
 */
export const readyServiceStatus = { status: "Ready" } as const;

/**
 * The fixed body of the `not-ready` scenario.
 */
export const notReadyServiceStatus = { status: "NotReady" } as const;

/**
 * The problem-details body of the `failed` scenario. Its `title` and its `detail` stand for server text a screen
 * must never show; its `traceId` is the one value of the body a screen may show.
 */
export const failedProblem = {
  type: "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  title: "The status service failed.",
  status: 500,
  detail: "ServiceStatusReader.Read threw InvalidOperationException at line 42.",
  traceId: "00-mock-trace-00",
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
 * @returns The handler for the `getServiceStatus` operation.
 */
export const createMockScenarioHandler = async (name: MockScenarioName): Promise<RequestHandler> => {
  const [{ HttpResponse, delay, http }, { getGetServiceStatusMockHandler }] = await Promise.all([
    import("msw"),
    import("./generated/mocks/service-status/service-status.msw"),
  ]);
  if (name === "loading") {
    return getGetServiceStatusMockHandler(async () => {
      await delay("infinite");
      return readyServiceStatus;
    });
  }
  if (name === "failed") {
    const { path } = getGetServiceStatusMockHandler().info;
    return http.get(path, () =>
      HttpResponse.json(failedProblem, {
        status: failedProblem.status,
        headers: { "Content-Type": "application/problem+json" },
      }),
    );
  }
  return getGetServiceStatusMockHandler(name === "not-ready" ? notReadyServiceStatus : readyServiceStatus);
};
