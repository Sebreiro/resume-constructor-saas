import { QueryClient, QueryClientProvider, onlineManager } from "@tanstack/react-query";
import { afterEach, expect, onTestFinished, test, vi } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import {
  ApiHttpError,
  ApiNetworkError,
  ApiTimeoutError,
  ApiValidationError,
  applyMockScenario,
  serviceStatusQueryOptions,
} from "@/api";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import { StartScreen } from "./start-screen";

const english = {
  title: "One library, many resumes",
  sentence: "Keep your experience in one library and build a tailored resume for every job in minutes.",
  checking: "Checking the service…",
  ready: "The service is ready.",
  notReady: "The service is not ready yet. Try again in a moment.",
  failed: "The server failed to answer. Try again.",
  offline: "The app cannot reach the server. Check your connection and try again.",
  timedOut: "The server did not answer in time. Try again.",
  invalidResponse: "The server sent an answer the app cannot read. Reload the page and try again.",
  tryAgain: "Try again",
  traceLabel: "Trace ID: ",
};

type Texts = typeof english;

const spanish: Texts = {
  title: "Una biblioteca, muchos currículums",
  sentence: "Guarda tu experiencia en una sola biblioteca y crea en minutos un currículum adaptado a cada puesto.",
  checking: "Verificando el servicio…",
  ready: "El servicio está listo.",
  notReady: "El servicio aún no está listo. Vuelve a intentarlo en un momento.",
  failed: "El servidor no pudo responder. Vuelve a intentarlo.",
  offline: "La aplicación no puede conectarse con el servidor. Revisa tu conexión y vuelve a intentarlo.",
  timedOut: "El servidor no respondió a tiempo. Vuelve a intentarlo.",
  invalidResponse:
    "El servidor envió una respuesta que la aplicación no puede leer. Recarga la página y vuelve a intentarlo.",
  tryAgain: "Volver a intentar",
  traceLabel: "ID de seguimiento: ",
};

const bothLanguages = [
  ["en", english],
  ["es", spanish],
] as const;

/**
 * What the `failed` mock scenario sends: the trace id a screen may show, and the title and the detail it must
 * never show.
 */
const mockProblem = {
  traceId: "00-mock-trace-00",
  serverTexts: ["The status service failed.", "ServiceStatusReader", "InvalidOperationException", "line 42"],
};

const longTraceId = "4bf92f3577b34da6a3ce929d0e0e47364bf92f3577b34da6a3ce929d0e0e4736";

const narrowBoxWidth = 160;

const settleTimeout = { timeout: 5_000 };

const { queryKey } = serviceStatusQueryOptions();

const wait = (ms: number): Promise<void> =>
  new Promise((resolve) => {
    setTimeout(resolve, ms);
  });

/**
 * Counts the requests the status query starts from now on.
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
 * Renders the start screen with a query client of its own, retries off, inside the translation provider.
 *
 * @param options - `error` puts the status query into the error state before the render, as a request that ended
 *   with that error does; `boxWidth` renders the screen inside a box of that width in px.
 * @returns The render result, the query client and the request counter.
 */
const renderStart = async (options: { readonly error?: Error; readonly boxWidth?: number } = {}) => {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, retryOnMount: false } },
  });
  if (options.error !== undefined) {
    const query = queryClient.getQueryCache().build(queryClient, { queryKey });
    query.setState({ ...query.state, status: "error", error: options.error, errorUpdatedAt: Date.now() });
  }
  const requests = countRequests(queryClient);
  const screen = await render(
    <QueryClientProvider client={queryClient}>
      <I18nProvider>
        <div style={{ width: options.boxWidth }}>
          <StartScreen />
        </div>
      </I18nProvider>
    </QueryClientProvider>,
  );
  return { screen, queryClient, requests };
};

type Rendered = Awaited<ReturnType<typeof renderStart>>;

type Screen = Rendered["screen"];

const renderAfterAbort = (): Promise<Rendered> =>
  renderStart({ error: new DOMException("The request was aborted.", "AbortError") });

/**
 * Renders the start screen after an abort and aborts its one re-ask too. The browser is reported offline while the
 * re-ask starts, so the re-ask waits without a request in flight and the abort reaches no mock handler.
 *
 * @returns The render result, the query client and the request counter.
 */
const renderAfterTwoAborts = async (): Promise<Rendered> => {
  onlineManager.setOnline(false);
  onTestFinished(() => {
    onlineManager.setOnline(true);
  });
  const rendered = await renderAfterAbort();
  const query = rendered.queryClient.getQueryCache().find({ queryKey });
  await expect.poll(() => query?.state.fetchStatus).toBe("paused");
  await rendered.queryClient.cancelQueries({ queryKey }, { revert: false });
  onlineManager.setOnline(true);
  return rendered;
};

/**
 * Asserts a calm state of the status line: one `status` region that holds exactly the message, no alert and no
 * button.
 *
 * @param screen - The rendered screen.
 * @param message - The text of the state.
 */
const expectCalm = async (screen: Screen, message: string): Promise<void> => {
  const status = screen.getByRole("status");
  await expect.element(status, settleTimeout).toHaveTextContent(message);
  expect(status.element().textContent).toBe(message);
  expect(screen.container.querySelector("[role='alert'], button")).toBeNull();
};

const statusRegionsOf = (screen: Screen): Element[] => [...screen.container.querySelectorAll("[role='status']")];

const busyOf = (screen: Screen): string | null | undefined =>
  screen.container.querySelector("[aria-busy]")?.getAttribute("aria-busy");

const dotOf = (screen: Screen): Element => screen.container.querySelector("[aria-hidden='true']") ?? document.body;

/**
 * Asserts a failure state of the status line: one `alert` that holds exactly the message, the one `status` region
 * still mounted and empty, and the "Try again" button.
 *
 * @param screen - The rendered screen.
 * @param texts - The texts of the active language.
 * @param message - The text of the state.
 */
const expectProblem = async (screen: Screen, texts: Texts, message: string): Promise<void> => {
  const alert = screen.getByRole("alert");
  await expect.element(alert, settleTimeout).toHaveTextContent(message);
  expect(alert.element().textContent).toBe(message);
  expect(screen.container.querySelectorAll("[role='alert']")).toHaveLength(1);
  expect(statusRegionsOf(screen).map((region) => region.textContent)).toEqual([""]);
  await expect.element(screen.getByRole("button", { name: texts.tryAgain, exact: true })).toBeVisible();
};

const tryAgainOf = (screen: Screen, texts: Texts = english) =>
  screen.getByRole("button", { name: texts.tryAgain, exact: true });

const traceLineOf = (screen: Screen, texts: Texts, traceId: string) =>
  screen.getByText(`${texts.traceLabel}${traceId}`, { exact: true });

/**
 * Measures the vertical space between two stacked elements.
 *
 * @param upper - The element above.
 * @param lower - The element below.
 * @returns The distance in px from the bottom of `upper` to the top of `lower`.
 */
const gapBetween = (upper: Element, lower: Element): number =>
  lower.getBoundingClientRect().top - upper.getBoundingClientRect().bottom;

const lineHeightOf = (element: Element): number => Number.parseFloat(getComputedStyle(element).lineHeight);

const linesOf = (element: Element): number => element.getBoundingClientRect().height / lineHeightOf(element);

const fitsItsBox = (element: Element): boolean => element.scrollWidth <= element.clientWidth;

const pageScrollsSideways = (): boolean => document.documentElement.scrollWidth > document.documentElement.clientWidth;

afterEach(() => {
  vi.restoreAllMocks();
  window.localStorage.clear();
});

test.for([
  ["checking", "loading"],
  ["ready", "ready"],
] as const)(
  "the %s state shows its text in a status region, with no button and no alert",
  async ([state, scenario]) => {
    await applyMockScenario(scenario);
    const { screen } = await renderStart();

    await expectCalm(screen, english[state]);
    await wait(300);
    await expectCalm(screen, english[state]);
    await setLanguage("es");
    await expectCalm(screen, spanish[state]);
  },
);

test("the not-ready state shows its text in an alert, with Try again and no trace id", async () => {
  await applyMockScenario("not-ready");
  const { screen } = await renderStart();

  await expectProblem(screen, english, english.notReady);
  await expect.element(tryAgainOf(screen)).toBeEnabled();
  expect(gapBetween(screen.getByRole("alert").element(), tryAgainOf(screen).element())).toBeCloseTo(16, 1);
  await setLanguage("es");
  await expectProblem(screen, spanish, spanish.notReady);
  expect(screen.container.textContent).not.toContain(spanish.traceLabel);
});

/**
 * The proof that a screen shows only the app's own texts for a failed request: the translated text of the kind, the
 * trace id and the button, in both languages, and nothing of the title or the detail of the problem body.
 */
const failedStateShowsOnlyTheTextsOfTheApp = async (): Promise<void> => {
  await applyMockScenario("failed");
  const { screen } = await renderStart();

  await expectProblem(screen, english, english.failed);
  await expect.element(traceLineOf(screen, english, mockProblem.traceId)).toBeVisible();
  await expect.element(tryAgainOf(screen)).toBeEnabled();
  await setLanguage("es");
  await expectProblem(screen, spanish, spanish.failed);
  await expect.element(traceLineOf(screen, spanish, mockProblem.traceId)).toBeVisible();
  const pageText = document.body.textContent;
  expect(mockProblem.serverTexts.filter((serverText) => pageText.includes(serverText))).toEqual([]);
};

test(
  "the failed state shows its translated text, the trace id and Try again, and no text of the problem body",
  failedStateShowsOnlyTheTextsOfTheApp,
);

test.for([
  ["offline", new ApiNetworkError()],
  ["timedOut", new ApiTimeoutError()],
  ["invalidResponse", new ApiValidationError([])],
] as const)("the %s kind shows its own text and Try again, with no trace id", async ([kind, error]) => {
  const { screen, requests } = await renderStart({ error });

  await expectProblem(screen, english, english[kind]);
  await setLanguage("es");
  await expectProblem(screen, spanish, spanish[kind]);
  expect(screen.container.textContent).not.toContain(spanish.traceLabel);
  expect(requests.count).toBe(0);
});

test("a status value outside the contract shows the invalid-response text", async () => {
  vi.spyOn(globalThis, "fetch").mockResolvedValue(
    new Response(JSON.stringify({ status: "Starting" }), {
      status: 200,
      headers: { "Content-Type": "application/json" },
    }),
  );
  const { screen } = await renderStart();

  await expectProblem(screen, english, english.invalidResponse);
  expect(screen.container.textContent).not.toContain("Starting");
});

test.for([
  ["failed", "failed"],
  ["not-ready", "notReady"],
] as const)("while Try again runs after the %s answer the button is disabled and the message stays", async (row) => {
  const [scenario, state] = row;
  await applyMockScenario(scenario);
  const { screen } = await renderStart();
  await expectProblem(screen, english, english[state]);
  const alert = screen.getByRole("alert").element();
  expect(busyOf(screen)).toBe("false");
  await applyMockScenario("loading");

  await tryAgainOf(screen).click();

  await expect.element(tryAgainOf(screen)).toBeDisabled();
  await wait(300);
  await expect.element(tryAgainOf(screen)).toBeDisabled();
  await expectProblem(screen, english, english[state]);
  expect(screen.container.textContent).not.toContain(english.checking);
  expect(busyOf(screen)).toBe("true");
  expect(screen.getByRole("alert").element()).toBe(alert);
});

test("when Try again fails the failure stays, in a new alert, and the button is enabled again", async () => {
  await applyMockScenario("failed");
  const { screen, queryClient, requests } = await renderStart();
  await expectProblem(screen, english, english.failed);
  const firstAlert = screen.getByRole("alert").element();

  await tryAgainOf(screen).click();
  await expect.poll(() => queryClient.isFetching({ queryKey }), settleTimeout).toBe(0);

  expect(requests.count).toBe(2);
  await expectProblem(screen, english, english.failed);
  await expect.element(traceLineOf(screen, english, mockProblem.traceId)).toBeVisible();
  await expect.element(tryAgainOf(screen)).toBeEnabled();
  expect(busyOf(screen)).toBe("false");
  expect([firstAlert.isConnected, screen.getByRole("alert").element() === firstAlert]).toEqual([false, false]);
});

test("when Try again succeeds the ready text shows in the first status region, with no trace id", async () => {
  await applyMockScenario("failed");
  const { screen } = await renderStart();
  const [region, ...others] = statusRegionsOf(screen);
  await expectProblem(screen, english, english.failed);
  const regionInFailure = statusRegionsOf(screen)[0];
  await applyMockScenario("ready");

  await tryAgainOf(screen).click();

  await expectCalm(screen, english.ready);
  expect(screen.container.textContent).not.toContain(mockProblem.traceId);
  expect(others).toEqual([]);
  expect([regionInFailure === region, statusRegionsOf(screen)[0] === region]).toEqual([true, true]);
  expect([region?.tagName, region?.textContent, region?.isConnected]).toEqual(["P", english.ready, true]);
});

test.for([
  ["loading", "true"],
  ["ready", "false"],
  ["not-ready", "false"],
  ["failed", "false"],
] as const)("the status block of the %s scenario is marked with aria-busy %s", async ([scenario, busy]) => {
  await applyMockScenario(scenario);
  const { screen } = await renderStart();

  await expect.poll(() => busyOf(screen), settleTimeout).toBe(busy);
  await wait(300);

  const block = screen.container.querySelector("[aria-busy]");
  expect(busyOf(screen)).toBe(busy);
  expect(screen.container.querySelectorAll("[aria-busy]")).toHaveLength(1);
  expect(block?.contains(statusRegionsOf(screen)[0] ?? null)).toBe(true);
  expect(screen.container.querySelector("[role='alert'], button")?.closest("[aria-busy]") ?? block).toBe(block);
});

test.for([
  ["ready", "ready"],
  ["failed", "failed"],
] as const)("a return to the tab or a reconnect after the %s answer sends no request", async (row) => {
  const [scenario, state] = row;
  await applyMockScenario(scenario);
  const { screen, requests } = await renderStart();
  await expect.element(screen.getByText(english[state], { exact: true }), settleTimeout).toBeVisible();
  onTestFinished(() => {
    onlineManager.setOnline(true);
  });

  window.dispatchEvent(new Event("visibilitychange"));
  onlineManager.setOnline(false);
  onlineManager.setOnline(true);
  await wait(300);

  expect(document.visibilityState).toBe("visible");
  expect(requests.count).toBe(1);
  await expect.element(screen.getByText(english[state], { exact: true })).toBeVisible();
});

test("an aborted request shows the checking line, not a failure", async () => {
  await applyMockScenario("loading");
  const { screen } = await renderAfterAbort();

  await expectCalm(screen, english.checking);
  await wait(300);
  await expectCalm(screen, english.checking);
});

test("an aborted request is asked again once and shows the answer", async () => {
  const { screen, requests } = await renderAfterAbort();

  await expectCalm(screen, english.ready);
  expect(requests.count).toBe(1);
});

test("when the re-ask is aborted too, the screen shows the failed kind and asks no more", async () => {
  const { screen, queryClient, requests } = await renderAfterTwoAborts();

  await expectProblem(screen, english, english.failed);
  await expect.element(tryAgainOf(screen)).toBeEnabled();
  await setLanguage("es");
  await expectProblem(screen, spanish, spanish.failed);
  expect(screen.container.textContent).not.toContain(spanish.traceLabel);
  await wait(300);
  expect(requests.count).toBe(1);
  expect(queryClient.isFetching({ queryKey })).toBe(0);
});

test("Try again after the re-ask was aborted too asks again and shows the ready text", async () => {
  const { screen } = await renderAfterTwoAborts();
  await expectProblem(screen, english, english.failed);

  await tryAgainOf(screen).click();

  await expectCalm(screen, english.ready);
});

test("setLanguage changes every text of a rendered screen at once, with no new request", async () => {
  await applyMockScenario("failed");
  const { screen, requests } = await renderStart();
  await expectProblem(screen, english, english.failed);
  const section = screen.container.querySelector("section");
  const alert = screen.getByRole("alert").element();
  const asked = requests.count;
  const textsOf = (texts: Texts): string =>
    [texts.title, texts.sentence, texts.failed, `${texts.traceLabel}${mockProblem.traceId}`, texts.tryAgain].join("");
  expect(section?.textContent).toBe(textsOf(english));

  await setLanguage("es");

  await expect.element(screen.getByRole("heading", { level: 1, name: spanish.title })).toBeVisible();
  expect(section?.textContent).toBe(textsOf(spanish));
  expect(screen.container.querySelector("section")).toBe(section);
  expect(screen.getByRole("alert").element()).toBe(alert);
  expect(requests.count).toBe(asked);
});

test("the screen has one h1 with the title, the sentence 8 px under it and the status 24 px lower", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1280, 900);
  const { screen } = await renderStart();
  const title = screen.getByRole("heading", { level: 1, name: english.title });
  await expectCalm(screen, english.ready);
  const sentence = screen.getByText(english.sentence, { exact: true }).element();

  expect(screen.container.querySelectorAll("h1, h2, h3, h4, h5, h6")).toHaveLength(1);
  expect(sentence.tagName).toBe("P");
  expect(sentence.getBoundingClientRect().width).toBe(560);
  expect(gapBetween(title.element(), sentence)).toBeCloseTo(8, 1);
  expect(gapBetween(sentence, screen.getByRole("status").element())).toBeCloseTo(24, 1);
  expect(getComputedStyle(screen.container.querySelector("section") ?? sentence).padding).toBe("0px");
});

test("the title and the sentence wrap in a 320 px window, with no horizontal scroll", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(320, 700);
  const { screen } = await renderStart();

  for (const [language, texts] of bothLanguages) {
    await setLanguage(language);
    const title = screen.getByRole("heading", { level: 1, name: texts.title });
    await expect.element(title).toBeVisible();
    const wrapped = [title.element(), screen.getByText(texts.sentence, { exact: true }).element()];

    expect(wrapped.map((element) => linesOf(element) > 1.5)).toEqual([true, true]);
    expect(wrapped.map(fitsItsBox)).toEqual([true, true]);
    expect(pageScrollsSideways()).toBe(false);
  }
});

test("the status block keeps the trace id 4 px under the message and Try again 16 px under the trace id", async () => {
  await applyMockScenario("failed");
  const { screen } = await renderStart();
  await expectProblem(screen, english, english.failed);
  const message = screen.getByRole("alert").element();
  const trace = traceLineOf(screen, english, mockProblem.traceId).element();
  const leftEdges = [dotOf(screen), trace, tryAgainOf(screen).element()].map(
    (element) => element.getBoundingClientRect().left,
  );

  expect(gapBetween(message, trace)).toBeCloseTo(4, 1);
  expect(gapBetween(trace, tryAgainOf(screen).element())).toBeCloseTo(16, 1);
  expect(leftEdges).toEqual(leftEdges.map(() => screen.getByRole("heading").element().getBoundingClientRect().left));
  expect(getComputedStyle(trace).fontSize).toBe("13px");
  expect(getComputedStyle(trace).color).toBe("rgb(85, 93, 104)");
});

test.for([
  ["loading", "rgb(85, 93, 104)"],
  ["ready", "rgb(24, 118, 58)"],
  ["not-ready", "rgb(192, 48, 61)"],
  ["failed", "rgb(192, 48, 61)"],
] as const)("the %s scenario draws its 8 px dot, hidden from assistive technology", async ([scenario, color]) => {
  await applyMockScenario(scenario);
  const { screen } = await renderStart();

  await expect.poll(() => getComputedStyle(dotOf(screen)).backgroundColor, settleTimeout).toBe(color);
  const dot = dotOf(screen);
  const box = dot.getBoundingClientRect();

  expect(screen.container.querySelectorAll("[aria-hidden='true']")).toHaveLength(1);
  expect([box.width, box.height, dot.textContent]).toEqual([8, 8, ""]);
  expect(getComputedStyle(dot).borderRadius).toBe("50%");
  expect(dot.nextElementSibling?.querySelectorAll("[role='status']")).toHaveLength(1);
  expect(dot.nextElementSibling?.textContent).not.toBe("");
});

test("a long message wraps and the dot stays beside its first line", async () => {
  const { screen } = await renderStart({ error: new ApiNetworkError(), boxWidth: narrowBoxWidth });

  for (const [language, texts] of bothLanguages) {
    await setLanguage(language);
    await expectProblem(screen, texts, texts.offline);
    const message = screen.getByRole("alert").element();
    const messageBox = message.getBoundingClientRect();
    const dotBox = dotOf(screen).getBoundingClientRect();

    expect(linesOf(message)).toBeGreaterThan(1.5);
    expect(dotBox.top).toBeGreaterThanOrEqual(messageBox.top);
    expect(dotBox.bottom).toBeLessThanOrEqual(messageBox.top + lineHeightOf(message));
    expect(messageBox.left - dotBox.right).toBeCloseTo(8, 1);
    expect([fitsItsBox(message), messageBox.right <= dotBox.left + narrowBoxWidth]).toEqual([true, true]);
  }
});

test("the status block is capped at the 560 px of the sentence, so a long message wraps under it", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1280, 900);
  const { screen } = await renderStart({ error: new ApiValidationError([]) });

  for (const [language, texts] of bothLanguages) {
    await setLanguage(language);
    await expectProblem(screen, texts, texts.invalidResponse);
    const sentenceBox = screen.getByText(texts.sentence, { exact: true }).element().getBoundingClientRect();
    const message = screen.getByRole("alert").element();

    expect(sentenceBox.width).toBe(560);
    expect(dotOf(screen).getBoundingClientRect().left).toBe(sentenceBox.left);
    expect(message.getBoundingClientRect().right).toBeLessThanOrEqual(sentenceBox.right);
  }

  expect(linesOf(screen.getByRole("alert").element())).toBeGreaterThan(1.5);
});

test("a long trace id breaks inside the id and never widens its box", async () => {
  const error = new ApiHttpError(500, { traceId: longTraceId });
  const { screen } = await renderStart({ error, boxWidth: narrowBoxWidth });

  for (const [language, texts] of bothLanguages) {
    await setLanguage(language);
    const trace = traceLineOf(screen, texts, longTraceId);
    await expect.element(trace).toBeVisible();
    const element = trace.element();

    expect(linesOf(element)).toBeGreaterThan(2.5);
    expect(fitsItsBox(element)).toBe(true);
    expect(element.getBoundingClientRect().width).toBeLessThanOrEqual(narrowBoxWidth);
    expect(pageScrollsSideways()).toBe(false);
  }
});

test("a trace id with markup is shown as text", async () => {
  const traceId = '<img src="x" alt="injected">';
  const { screen } = await renderStart({ error: new ApiHttpError(500, { traceId }) });

  await expect.element(traceLineOf(screen, english, traceId)).toBeVisible();
  expect(screen.container.querySelector("img")).toBeNull();
});

test("the Try again button grows with its label and keeps it on one line", async () => {
  const { screen } = await renderStart({ error: new ApiNetworkError(), boxWidth: narrowBoxWidth });
  const boxes: DOMRect[] = [];

  for (const [language, texts] of bothLanguages) {
    await setLanguage(language);
    await expectProblem(screen, texts, texts.offline);
    const button = tryAgainOf(screen, texts).element();
    boxes.push(button.getBoundingClientRect());

    expect(getComputedStyle(button).whiteSpace).toBe("nowrap");
    expect(fitsItsBox(button)).toBe(true);
  }

  const [inEnglish, inSpanish] = boxes;
  expect(inSpanish?.width).toBeGreaterThan(inEnglish?.width ?? Number.POSITIVE_INFINITY);
  expect([inEnglish?.height, inSpanish?.height]).toEqual([40, 40]);
});
