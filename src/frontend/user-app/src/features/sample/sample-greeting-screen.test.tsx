import { QueryClient, QueryClientProvider, onlineManager } from "@tanstack/react-query";
import { expect, onTestFinished, test } from "vitest";
import { render } from "vitest-browser-react";
import { applyMockScenario, sampleGreetingQueryOptions } from "@/api";
import { SampleGreetingScreen } from "./sample-greeting-screen";

const settleTimeout = { timeout: 5_000 };

/**
 * Creates a query client for one test, with query retries off as in the app.
 *
 * @returns The query client.
 */
const createTestQueryClient = () =>
  new QueryClient({ defaultOptions: { queries: { retry: false, retryOnMount: false } } });

/**
 * Renders the sample screen with a query client of its own.
 *
 * @param queryClient - The query client; a new one when absent.
 * @returns The render result with its locators.
 */
const renderScreen = (queryClient = createTestQueryClient()) =>
  render(
    <QueryClientProvider client={queryClient}>
      <SampleGreetingScreen />
    </QueryClientProvider>,
  );

/**
 * Measures the vertical space between two stacked elements.
 *
 * @param upper - The element above.
 * @param lower - The element below.
 * @returns The distance in px from the bottom of `upper` to the top of `lower`.
 */
const gapBetween = (upper: Element, lower: Element): number =>
  lower.getBoundingClientRect().top - upper.getBoundingClientRect().bottom;

test("the result scenario shows the greeting and its mood", async () => {
  const screen = await renderScreen();

  await expect.element(screen.getByRole("heading", { name: "Hello, world!" })).toBeVisible();
  await expect.element(screen.getByText("Mood: Happy", { exact: true })).toBeVisible();
});

test("the mood is one 15 px --text line of weight 400 under the greeting", async () => {
  const screen = await renderScreen();
  const mood = screen.getByText("Mood: Happy", { exact: true });
  await expect.element(mood).toBeVisible();
  const style = getComputedStyle(mood.element());

  expect(mood.element().tagName).toBe("P");
  expect(style.fontSize).toBe("15px");
  expect(style.fontWeight).toBe("400");
  expect(style.color).toBe("rgb(36, 41, 47)");
});

test("the mood line sits 12 px under the greeting", async () => {
  const screen = await renderScreen();
  const mood = screen.getByText("Mood: Happy", { exact: true });
  await expect.element(mood).toBeVisible();
  const title = screen.getByRole("heading", { name: "Hello, world!" }).element();

  expect(gapBetween(title, mood.element())).toBeCloseTo(12, 1);
});

test("the loading scenario shows the page title and the loading line", async () => {
  await applyMockScenario("loading");
  const screen = await renderScreen();

  await expect.element(screen.getByRole("heading", { level: 1, name: "Sample greeting" })).toBeVisible();
  await expect.element(screen.getByRole("status")).toHaveTextContent("Loading the greeting…");
});

test("the failed scenario shows the mapped message, the trace id and Try again", async () => {
  await applyMockScenario("failed");
  const screen = await renderScreen();

  await expect.element(screen.getByRole("alert"), settleTimeout).toBeVisible();
  await expect.element(screen.getByRole("heading", { level: 1, name: "Sample greeting" })).toBeVisible();
  await expect.element(screen.getByText("The greeting service failed.", { exact: true })).toBeVisible();
  await expect.element(screen.getByText("Trace ID: 00-sample-trace-00")).toBeVisible();
  await expect.element(screen.getByRole("button", { name: "Try again" })).toBeEnabled();
  expect(screen.container.textContent).not.toContain("InvalidOperationException");
});

test("the alert holds only the failure message, not the trace line or Try again", async () => {
  await applyMockScenario("failed");
  const screen = await renderScreen();
  const alert = screen.getByRole("alert");
  await expect.element(alert, settleTimeout).toBeVisible();

  expect(alert.element().tagName).toBe("P");
  expect(alert.element().textContent).toBe("The greeting service failed.");
  expect(screen.container.querySelectorAll("[role='alert']")).toHaveLength(1);
});

test("the failure block keeps one 12 px gap between the title, the message, the trace line and Try again", async () => {
  await applyMockScenario("failed");
  const screen = await renderScreen();
  const tryAgain = screen.getByRole("button", { name: "Try again" });
  await expect.element(tryAgain, settleTimeout).toBeVisible();
  const title = screen.getByRole("heading", { level: 1, name: "Sample greeting" }).element();
  const message = screen.getByText("The greeting service failed.", { exact: true }).element();
  const trace = screen.getByText("Trace ID: 00-sample-trace-00").element();

  expect(gapBetween(title, message)).toBeCloseTo(12, 1);
  expect(gapBetween(message, trace)).toBeCloseTo(12, 1);
  expect(gapBetween(trace, tryAgain.element())).toBeCloseTo(12, 1);
});

test("Try again after the result scenario returns shows the greeting", async () => {
  await applyMockScenario("failed");
  const screen = await renderScreen();
  const tryAgain = screen.getByRole("button", { name: "Try again" });
  await expect.element(tryAgain, settleTimeout).toBeVisible();

  await applyMockScenario("result");
  await tryAgain.click();

  await expect.element(screen.getByRole("heading", { name: "Hello, world!" }), settleTimeout).toBeVisible();
  await expect.element(screen.getByText("Mood: Happy", { exact: true })).toBeVisible();
});

const { queryKey: sampleQueryKey } = sampleGreetingQueryOptions({ name: "world" });

/**
 * Counts the requests the sample query starts from now on.
 *
 * @param queryClient - The query client to watch.
 * @returns A holder whose `count` grows by one each time the query starts a request.
 */
const countRequests = (queryClient: QueryClient) => {
  const requests = { count: 0 };
  queryClient.getQueryCache().subscribe((event) => {
    if (event.type === "updated" && event.action.type === "fetch") {
      requests.count += 1;
    }
  });
  return requests;
};

/**
 * Renders the sample screen over a query that an abort left in the error state, as a cancelled request does.
 *
 * @returns The render result, the query client and the request counter.
 */
const renderAfterAbort = async () => {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, retryOnMount: false, refetchOnReconnect: false } },
  });
  const query = queryClient.getQueryCache().build(queryClient, { queryKey: sampleQueryKey });
  query.setState({
    ...query.state,
    status: "error",
    error: new DOMException("The request was aborted.", "AbortError"),
    errorUpdatedAt: Date.now(),
  });
  const requests = countRequests(queryClient);
  const screen = await renderScreen(queryClient);
  return { screen, queryClient, requests };
};

/**
 * Renders the sample screen after an abort and aborts its one re-ask too. The browser is reported offline while the
 * re-ask starts, so the re-ask waits without a request in flight and the abort reaches no mock handler.
 *
 * @returns The render result, the query client and the request counter.
 */
const renderAfterTwoAborts = async () => {
  onlineManager.setOnline(false);
  onTestFinished(() => {
    onlineManager.setOnline(true);
  });
  const rendered = await renderAfterAbort();
  const query = rendered.queryClient.getQueryCache().find({ queryKey: sampleQueryKey });
  await expect.poll(() => query?.state.fetchStatus).toBe("paused");
  await rendered.queryClient.cancelQueries({ queryKey: sampleQueryKey }, { revert: false });
  onlineManager.setOnline(true);
  return rendered;
};

test("an aborted request shows the page title and the loading line, not a failure", async () => {
  await applyMockScenario("loading");
  const { screen } = await renderAfterAbort();

  await expect.element(screen.getByRole("heading", { level: 1, name: "Sample greeting" })).toBeVisible();
  await expect.element(screen.getByRole("status")).toHaveTextContent("Loading the greeting…");
  expect(screen.container.querySelector("[role='alert']")).toBeNull();
});

test("an aborted request asks again once and shows the greeting", async () => {
  const { screen, requests } = await renderAfterAbort();

  await expect.element(screen.getByRole("heading", { name: "Hello, world!" }), settleTimeout).toBeVisible();
  expect(requests.count).toBe(1);
});

test("when the re-ask is aborted too, the screen shows the failed state and asks no more", async () => {
  const { screen, queryClient, requests } = await renderAfterTwoAborts();

  await expect.element(screen.getByRole("alert"), settleTimeout).toHaveTextContent("The server failed to answer.");
  await expect.element(screen.getByRole("heading", { level: 1, name: "Sample greeting" })).toBeVisible();
  await expect.element(screen.getByRole("button", { name: "Try again" })).toBeEnabled();
  expect(screen.container.textContent).not.toContain("Trace ID");
  await new Promise((resolve) => setTimeout(resolve, 300));
  expect(requests.count).toBe(1);
  expect(queryClient.isFetching({ queryKey: sampleQueryKey })).toBe(0);
});

test("Try again after the re-ask was aborted too asks again and shows the greeting", async () => {
  const { screen } = await renderAfterTwoAborts();
  const tryAgain = screen.getByRole("button", { name: "Try again" });
  await expect.element(tryAgain, settleTimeout).toBeEnabled();

  await applyMockScenario("result");
  await tryAgain.click();

  await expect.element(screen.getByRole("heading", { name: "Hello, world!" }), settleTimeout).toBeVisible();
});
