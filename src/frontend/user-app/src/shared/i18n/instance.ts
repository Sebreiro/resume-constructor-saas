import { createInstance } from "i18next";
import { initReactI18next } from "react-i18next";
import { detectLanguage } from "./detect-language";
import { defaultNamespace, fallbackLanguage, languages, resources } from "./resources";
import type { Language } from "./resources";
import { richTextMarks } from "./rich-text";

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

/**
 * Makes the page follow the active language: the `lang` attribute of the page, and the document title, which is
 * the product name of the translation files, so the title has one source. The `title` element of `index.html` only
 * names the page until the texts start.
 *
 * @param language - The code of the active language.
 */
const applyLanguageToDocument = (language: string): void => {
  document.documentElement.lang = language;
  document.title = i18n.t("productName", { lng: language });
};

const start = async (language: Language): Promise<void> => {
  i18n.on("languageChanged", applyLanguageToDocument);
  await i18n
    .use(initReactI18next)
    .use(richTextMarks)
    .init({
      resources,
      lng: language,
      fallbackLng: fallbackLanguage,
      supportedLngs: languages,
      ns: Object.keys(resources[fallbackLanguage]),
      defaultNS: defaultNamespace,
      interpolation: { escapeValue: false },
      react: { transSupportBasicHtmlNodes: false, transKeepBasicHtmlNodesFor: [] },
    });
  applyLanguageToDocument(i18n.language);
};

/**
 * The active interface language.
 *
 * @returns The code of the language the instance shows; English before the instance is started.
 */
export const currentLanguage = (): Language =>
  languages.find((language) => language === i18n.language) ?? fallbackLanguage;

/**
 * Starts the one translation instance with the bundled texts and sets the `lang` attribute of the page and the
 * document title, which is the product name of the texts. The language is the saved choice, else the first
 * language of the browser's list that the app has, else English; storage that cannot be read counts as no saved
 * choice. The address is never read. The app calls it once, before the first render. A later call resolves the
 * language again and switches to it without saving it.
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
 * Switches the interface language: every rendered text changes at once, the `lang` attribute of the page and
 * the document title follow, and the choice is saved for the next visit. Storage that cannot be written is
 * ignored: the switch still applies to the open page and nothing is raised. The address does not change.
 *
 * @param language - The code of the language to show.
 * @returns A promise that settles when the texts of the language are active.
 */
export const setLanguage = async (language: Language): Promise<void> => {
  await i18n.changeLanguage(language);
  saveLanguage(language);
};

/**
 * Tells whether this browser has a saved language choice: the code of an interface language, saved by
 * {@link setLanguage}. A saved value that is not such a code counts as no choice, and so does storage that cannot
 * be read.
 *
 * @returns `true` when an interface language is saved.
 */
export const hasSavedLanguage = (): boolean => {
  const saved = readSavedLanguage();
  return languages.some((language) => language === saved);
};

/**
 * Takes a language over as this browser's choice when the browser has none: it switches and saves it, as a choice
 * in the language select does. The app shell calls it with the language of the account after sign-in. It does
 * nothing when a choice is saved, or when the code is not the code of an interface language, so a code that came
 * from the server is applied only when the app has that language.
 *
 * @param code - The code of the language to take over.
 * @returns A promise of `true` when the language was switched to, and of `false` when nothing was done.
 */
export const adoptLanguage = async (code: string): Promise<boolean> => {
  const language = languages.find((candidate) => candidate === code);
  if (language === undefined || hasSavedLanguage()) {
    return false;
  }
  await setLanguage(language);
  return true;
};
