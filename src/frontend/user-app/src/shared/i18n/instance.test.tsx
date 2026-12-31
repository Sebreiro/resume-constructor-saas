import { afterEach, beforeEach, expect, test, vi } from "vitest";
import { render } from "vitest-browser-react";
import { I18nProvider, useTranslation } from "./i18n-provider";
import { adoptLanguage, hasSavedLanguage, initI18n, setLanguage } from "./instance";

const storageKey = "resume-constructor.language";

const TraceLine = ({ traceId }: { readonly traceId: string }) => {
  const { t } = useTranslation();
  return <p>{t("request.traceId", { traceId })}</p>;
};

/**
 * Renders the trace id text inside the module's provider.
 *
 * @param traceId - The trace id to show.
 * @returns The render result with its locators.
 */
const renderTraceLine = (traceId: string) =>
  render(
    <I18nProvider>
      <TraceLine traceId={traceId} />
    </I18nProvider>,
  );

/**
 * Makes one storage method throw, as a browser does when storage is blocked.
 *
 * @param method - The storage method that throws.
 * @returns The spy on that method.
 */
const failStorage = (method: "getItem" | "setItem") =>
  vi.spyOn(Storage.prototype, method).mockImplementation(() => {
    throw new DOMException("The storage is not available.", "SecurityError");
  });

/**
 * Sets the browser's language list for one test.
 *
 * @param tags - The language tags, the most wanted first.
 * @returns The spy on the list.
 */
const setBrowserLanguages = (tags: readonly string[]) =>
  vi.spyOn(window.navigator, "languages", "get").mockReturnValue(tags);

/**
 * Starts the module again, as a new visit does, with no language passed.
 *
 * @returns The `lang` attribute of the page after the start.
 */
const startAgain = async (): Promise<string> => {
  await initI18n();
  return document.documentElement.lang;
};

beforeEach(async () => {
  window.localStorage.removeItem(storageKey);
  await initI18n("en");
});

afterEach(() => {
  vi.restoreAllMocks();
  window.localStorage.removeItem(storageKey);
});

test("the start shows the saved choice, whatever the browser list says", async () => {
  window.localStorage.setItem(storageKey, "es");
  setBrowserLanguages(["en-GB", "en"]);

  await initI18n();
  const screen = await renderTraceLine("00-trace-01");

  await expect.element(screen.getByText("ID de seguimiento: 00-trace-01")).toBeVisible();
  expect(document.documentElement.lang).toBe("es");
});

test("a saved value that is not an interface language falls back to the browser list", async () => {
  window.localStorage.setItem(storageKey, "fr");
  setBrowserLanguages(["es-MX", "en"]);

  expect(await startAgain()).toBe("es");
});

test("a storage read that throws counts as no saved choice", async () => {
  failStorage("getItem");
  setBrowserLanguages(["es-MX", "en"]);

  await expect(initI18n()).resolves.toBeUndefined();

  expect(document.documentElement.lang).toBe("es");
});

test("setLanguage switches a rendered text at once, saves the choice and sets the lang attribute", async () => {
  const screen = await renderTraceLine("00-trace-02");
  const address = window.location.href;
  await expect.element(screen.getByText("Trace ID: 00-trace-02")).toBeVisible();

  await setLanguage("es");

  await expect.element(screen.getByText("ID de seguimiento: 00-trace-02")).toBeVisible();
  expect(window.localStorage.getItem(storageKey)).toBe("es");
  expect(document.documentElement.lang).toBe("es");
  expect(window.location.href).toBe(address);
});

test("a storage write that throws leaves the new language active and raises nothing", async () => {
  const screen = await renderTraceLine("00-trace-03");
  failStorage("setItem");

  await expect(setLanguage("es")).resolves.toBeUndefined();

  await expect.element(screen.getByText("ID de seguimiento: 00-trace-03")).toBeVisible();
  expect(document.documentElement.lang).toBe("es");
});

test("the document title is the product name of the texts, after a start and after a language change", async () => {
  const titles: string[] = [];
  setBrowserLanguages(["es-MX", "en"]);

  document.title = "";
  await initI18n();
  titles.push(document.title);
  document.title = "";
  await setLanguage("en");
  titles.push(document.title);

  expect(titles).toEqual(["Resume Constructor", "Resume Constructor"]);
  expect(document.documentElement.lang).toBe("en");
});

test("the saved choice is still there after a new start", async () => {
  setBrowserLanguages(["en"]);
  await setLanguage("es");
  await initI18n("en");
  expect(document.documentElement.lang).toBe("en");

  expect(await startAgain()).toBe("es");
});

test("the trace id text shows the id in both languages", async () => {
  const screen = await renderTraceLine("4bf92f3577b34da6");
  await expect.element(screen.getByText("Trace ID: 4bf92f3577b34da6")).toBeVisible();

  await initI18n("es");

  await expect.element(screen.getByText("ID de seguimiento: 4bf92f3577b34da6")).toBeVisible();
});

test("a value put into a text is shown as text, never as markup", async () => {
  const screen = await renderTraceLine("<b>bold</b>");

  await expect.element(screen.getByText("Trace ID: <b>bold</b>")).toBeVisible();
  expect(screen.container.querySelector("b")).toBeNull();
});

test("hasSavedLanguage is false in a browser with no choice and true after a choice", async () => {
  const before = hasSavedLanguage();

  await setLanguage("es");

  expect([before, hasSavedLanguage()]).toEqual([false, true]);
});

test("hasSavedLanguage is false for a saved value that is not an interface language", () => {
  window.localStorage.setItem(storageKey, "fr");

  expect(hasSavedLanguage()).toBe(false);
});

test("hasSavedLanguage is false when the storage cannot be read", async () => {
  await setLanguage("es");
  failStorage("getItem");

  expect(hasSavedLanguage()).toBe(false);
});

test("adoptLanguage applies and saves a language when nothing is saved", async () => {
  const screen = await renderTraceLine("00-trace-04");

  const adopted = await adoptLanguage("es");

  await expect.element(screen.getByText("ID de seguimiento: 00-trace-04")).toBeVisible();
  expect(adopted).toBe(true);
  expect(document.documentElement.lang).toBe("es");
  expect(window.localStorage.getItem(storageKey)).toBe("es");
  expect(hasSavedLanguage()).toBe(true);
});

test("adoptLanguage keeps a saved choice", async () => {
  await setLanguage("en");

  const adopted = await adoptLanguage("es");

  expect(adopted).toBe(false);
  expect(document.documentElement.lang).toBe("en");
  expect(window.localStorage.getItem(storageKey)).toBe("en");
});

test("adoptLanguage ignores a code that is not a language of the app", async () => {
  const answers = [await adoptLanguage("de"), await adoptLanguage("")];

  expect(answers).toEqual([false, false]);
  expect(document.documentElement.lang).toBe("en");
  expect(hasSavedLanguage()).toBe(false);
});
