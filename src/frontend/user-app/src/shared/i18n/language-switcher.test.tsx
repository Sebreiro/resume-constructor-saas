import { afterEach, beforeEach, expect, onTestFinished, test, vi } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider } from "./i18n-provider";
import { initI18n } from "./instance";
import { LanguageSwitcher } from "./language-switcher";
import type { Language } from "./resources";

const storageKey = "resume-constructor.language";

const bothOptions = [
  { name: "English", lang: "en", value: "en" },
  { name: "Español", lang: "es", value: "es" },
];

/**
 * Renders the language select inside the module's provider.
 *
 * @returns The render result with its locators.
 */
const renderSwitcher = () =>
  render(
    <I18nProvider>
      <LanguageSwitcher />
    </I18nProvider>,
  );

/**
 * Reads the options of the rendered select, in their order.
 *
 * @param container - The element the select is rendered into.
 * @returns The shown name, the `lang` attribute and the value of each option.
 */
const optionsOf = (container: Element) =>
  [...container.querySelectorAll("option")].map((option) => ({
    name: option.text,
    lang: option.lang,
    value: option.value,
  }));

const forgetSavedLanguage = () => {
  window.localStorage.removeItem(storageKey);
};

beforeEach(forgetSavedLanguage);

afterEach(forgetSavedLanguage);

test("the switcher is one label and one native select, with no listbox of its own", async () => {
  const screen = await renderSwitcher();

  expect(screen.container.querySelectorAll("select")).toHaveLength(1);
  expect(screen.container.querySelectorAll("label")).toHaveLength(1);
  expect(screen.container.querySelector('[role="listbox"]')).toBeNull();
});

test("the select has a visible label bound to it, named Language in English and Idioma in Spanish", async () => {
  const screen = await renderSwitcher();

  await expect.element(screen.getByText("Language", { exact: true })).toBeVisible();
  await expect.element(screen.getByLabelText("Language")).toBeVisible();
  await expect.element(screen.getByRole("combobox", { name: "Language" })).toBeVisible();

  await initI18n("es");

  await expect.element(screen.getByText("Idioma", { exact: true })).toBeVisible();
  await expect.element(screen.getByRole("combobox", { name: "Idioma" })).toBeVisible();
});

test("the options are English and Español in that order, each in its own language", async () => {
  const screen = await renderSwitcher();

  expect(optionsOf(screen.container)).toEqual(bothOptions);

  await initI18n("es");
  await expect.element(screen.getByRole("combobox", { name: "Idioma" })).toBeVisible();

  expect(optionsOf(screen.container)).toEqual(bothOptions);
});

test("choosing the other option switches the texts at once, with no reload, and the select shows it", async () => {
  const screen = await renderSwitcher();
  const select = screen.getByRole("combobox");
  const address = window.location.href;
  await expect.element(select).toHaveValue("en");
  const selectElement = select.element();

  await userEvent.selectOptions(select, "es");

  await expect.element(screen.getByRole("combobox", { name: "Idioma" })).toHaveValue("es");
  expect(select.element()).toBe(selectElement);
  expect(window.location.href).toBe(address);
  expect(document.documentElement.lang).toBe("es");
  expect(window.localStorage.getItem(storageKey)).toBe("es");
});

test("the select shows the active language when the page starts in Spanish", async () => {
  await initI18n("es");
  const screen = await renderSwitcher();
  const select = screen.getByRole("combobox", { name: "Idioma" });
  await expect.element(select).toHaveValue("es");

  await userEvent.selectOptions(select, "en");

  await expect.element(screen.getByRole("combobox", { name: "Language" })).toHaveValue("en");
});

test("with storage that throws on write, choosing an option still switches and shows no message", async () => {
  const screen = await renderSwitcher();
  const failingWrite = vi.spyOn(Storage.prototype, "setItem").mockImplementation(() => {
    throw new DOMException("The quota is exceeded.", "QuotaExceededError");
  });
  onTestFinished(() => {
    failingWrite.mockRestore();
  });

  await userEvent.selectOptions(screen.getByRole("combobox"), "es");

  await expect.element(screen.getByRole("combobox", { name: "Idioma" })).toHaveValue("es");
  expect(document.documentElement.lang).toBe("es");
  expect(window.localStorage.getItem(storageKey)).toBeNull();
  expect(screen.container.textContent).toBe("IdiomaEnglishEspañol");
  expect(screen.container.querySelector('[role="alert"], [role="status"]')).toBeNull();
});

test("the select calls onChoose with the chosen language after applying it", async () => {
  const calls: { readonly chosen: Language; readonly pageLanguage: string; readonly saved: string | null }[] = [];
  const screen = await render(
    <I18nProvider>
      <LanguageSwitcher
        onChoose={(chosen) => {
          calls.push({
            chosen,
            pageLanguage: document.documentElement.lang,
            saved: window.localStorage.getItem(storageKey),
          });
        }}
      />
    </I18nProvider>,
  );

  await userEvent.selectOptions(screen.getByRole("combobox"), "es");

  await expect.poll(() => calls).toEqual([{ chosen: "es", pageLanguage: "es", saved: "es" }]);
  await expect.element(screen.getByRole("combobox", { name: "Idioma" })).toHaveValue("es");
});
