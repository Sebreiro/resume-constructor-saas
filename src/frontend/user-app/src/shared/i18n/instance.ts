import { createInstance } from "i18next";
import { initReactI18next } from "react-i18next";
import { detectLanguage } from "./detect-language";
import { defaultNamespace, fallbackLanguage, languages, resources } from "./resources";
import type { Language } from "./resources";

const storageKey = "resume-constructor.language";

/**
 * The one translation instance of the app. Only the files of this module use it: every other module reads its
 * texts through the module's hook and switches the language through {@link setLanguage}.
 */
export const i18n = createInstance();

let started: Promise<void> | undefined;

const withStorage = <T>(action: (storage: Storage) => T, whenStorageFails: T): T => {
  try {
    return action(window.localStorage);
  } catch {
    return whenStorageFails;
  }
};

const readSavedLanguage = (): string | null => withStorage((storage) => storage.getItem(storageKey), null);

const saveLanguage = (language: Language): void => {
  withStorage((storage) => {
    storage.setItem(storageKey, language);
  }, undefined);
};

const applyDocumentLanguage = (language: string): void => {
  document.documentElement.lang = language;
};

const start = async (language: Language): Promise<void> => {
  i18n.on("languageChanged", applyDocumentLanguage);
  await i18n.use(initReactI18next).init({
    resources,
    lng: language,
    fallbackLng: fallbackLanguage,
    supportedLngs: languages,
    ns: Object.keys(resources[fallbackLanguage]),
    defaultNS: defaultNamespace,
    interpolation: { escapeValue: false },
  });
  applyDocumentLanguage(i18n.language);
};

/**
 * The active interface language.
 *
 * @returns The code of the language the instance shows; English before the instance is started.
 */
export const currentLanguage = (): Language =>
  languages.find((language) => language === i18n.language) ?? fallbackLanguage;

/**
 * Starts the one translation instance with the bundled texts and sets the `lang` attribute of the page. The
 * language is the saved choice, else the first language of the browser's list that the app has, else English;
 * storage that cannot be read counts as no saved choice. The address is never read. The app calls it once,
 * before the first render. A later call resolves the language again and switches to it without saving it.
 *
 * @param language - A language to start in, for tests; it skips the saved choice and the browser's list.
 * @returns A promise that settles when the texts of the resolved language are active.
 */
export const initI18n = async (language?: Language): Promise<void> => {
  const resolved = language ?? detectLanguage(readSavedLanguage(), window.navigator.languages);
  if (started === undefined) {
    started = start(resolved);
    await started;
    return;
  }
  await started;
  await i18n.changeLanguage(resolved);
};

/**
 * Switches the interface language: every rendered text changes at once, the `lang` attribute of the page
 * follows, and the choice is saved for the next visit. Storage that cannot be written is ignored: the switch
 * still applies to the open page and nothing is raised. The address does not change.
 *
 * @param language - The code of the language to show.
 * @returns A promise that settles when the texts of the language are active.
 */
export const setLanguage = async (language: Language): Promise<void> => {
  await i18n.changeLanguage(language);
  saveLanguage(language);
};
