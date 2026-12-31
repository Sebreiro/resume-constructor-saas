import { QueryClientProvider } from "@tanstack/react-query";
import {
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
  RouterProvider,
} from "@tanstack/react-router";
import { afterEach, expect, test } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import { App } from "./app";
import { ErrorScreen, NotFoundScreen } from "./fallback-screens";
import { queryClient } from "./query-client";
import { RootLayout } from "./root-layout";
import { router } from "./router";

const english = {
  language: "en",
  selectName: "Language",
  notFoundTitle: "Page not found",
  notFoundText: "This address has no page. Check the address and try again.",
  errorTitle: "Something went wrong",
  errorText: "The page failed to open. Try again.",
  tryAgain: "Try again",
} as const;

const spanish = {
  language: "es",
  selectName: "Idioma",
  notFoundTitle: "Página no encontrada",
  notFoundText: "Esta dirección no tiene ninguna página. Revisa la dirección y vuelve a intentarlo.",
  errorTitle: "Algo salió mal",
  errorText: "No se pudo abrir la página. Vuelve a intentarlo.",
  tryAgain: "Volver a intentar",
} as const;

const bothLanguages = [english, spanish] as const;

const brokenScreenError = "The screen broke on purpose.";

const repairedText = "The screen renders again.";

/**
 * Whether {@link BrokenScreen} throws when it renders; a test turns it off to see "Try again" render the screen.
 */
const brokenScreen = { fails: true };

const BrokenScreen = () => {
  if (brokenScreen.fails) {
    throw new Error(brokenScreenError);
  }
  return <p>{repairedText}</p>;
};

/**
 * Renders a router with the app's root layout whose one screen, at `/`, fails to render, and with the error screen
 * the app's router uses. The header of the root layout reads the session, so the router is inside the app's query
 * client.
 *
 * @returns The locator of the `main` landmark.
 */
const renderBrokenScreen = async () => {
  const rootRoute = createRootRoute({ component: RootLayout });
  const brokenRoute = createRoute({ getParentRoute: () => rootRoute, path: "/", component: BrokenScreen });
  const brokenRouter = createRouter({
    routeTree: rootRoute.addChildren([brokenRoute]),
    history: createMemoryHistory({ initialEntries: ["/"] }),
    defaultErrorComponent: ErrorScreen,
  });
  const screen = await render(
    <QueryClientProvider client={queryClient}>
      <I18nProvider>
        <RouterProvider router={brokenRouter} />
      </I18nProvider>
    </QueryClientProvider>,
  );
  return screen.getByRole("main");
};

afterEach(() => {
  brokenScreen.fails = true;
  window.localStorage.clear();
});

test("the app's router uses the translated screens for an unknown address and for a render error", () => {
  expect(router.options.defaultNotFoundComponent).toBe(NotFoundScreen);
  expect(router.options.defaultErrorComponent).toBe(ErrorScreen);
});

test("an address with no route shows the not-found screen under the header, in both languages", async () => {
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: ["/no-such-page"] }) });
  const screen = await render(<App />);
  const main = screen.getByRole("main");

  for (const texts of bothLanguages) {
    await setLanguage(texts.language);

    await expect.element(main.getByRole("heading", { level: 1, name: texts.notFoundTitle })).toBeVisible();
    await expect.element(main.getByText(texts.notFoundText, { exact: true })).toBeVisible();
    await expect.element(page.getByRole("banner").getByRole("combobox", { name: texts.selectName })).toBeVisible();
    expect(main.element().textContent).toBe(`${texts.notFoundTitle}${texts.notFoundText}`);
    expect(page.getByRole("heading").elements()).toHaveLength(1);
    expect(main.element().querySelector("[role='alert'], [role='status'], button, a")).toBeNull();
  }
});

test("a screen that fails to render shows the error screen under the header, without the error's text", async () => {
  const main = await renderBrokenScreen();

  for (const texts of bothLanguages) {
    await setLanguage(texts.language);

    await expect.element(main.getByRole("heading", { level: 1, name: texts.errorTitle })).toBeVisible();
    await expect.element(main.getByRole("alert")).toHaveTextContent(texts.errorText);
    await expect.element(main.getByRole("button", { name: texts.tryAgain, exact: true })).toBeEnabled();
    await expect.element(page.getByRole("banner").getByRole("combobox", { name: texts.selectName })).toBeVisible();
    expect(main.element().textContent).toBe(`${texts.errorTitle}${texts.errorText}${texts.tryAgain}`);
    expect(main.getByRole("alert").element().textContent).toBe(texts.errorText);
    expect(document.body.textContent).not.toContain(brokenScreenError);
  }
});

test("Try again on the error screen renders the screen again", async () => {
  const main = await renderBrokenScreen();
  const tryAgain = main.getByRole("button", { name: english.tryAgain, exact: true });
  await expect.element(tryAgain).toBeVisible();

  await tryAgain.click();

  await expect.element(main.getByRole("heading", { level: 1, name: english.errorTitle })).toBeVisible();
  expect(main.element().textContent).not.toContain(repairedText);

  brokenScreen.fails = false;
  await tryAgain.click();

  await expect.element(main.getByText(repairedText, { exact: true })).toBeVisible();
  expect(main.element().querySelector("h1, [role='alert'], button")).toBeNull();
});
