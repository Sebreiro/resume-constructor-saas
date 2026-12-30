import { createInstance } from "i18next";
import { initReactI18next } from "react-i18next/initReactI18next";

/**
 * A title translated by an instance the shared i18n module builds: the one module that may import the translation
 * library, by its name and by a sub-path of it.
 */
export const translatedTitle = createInstance().use(initReactI18next).t("title");

/**
 * Loads the translation library on demand, which the shared i18n module may do as well.
 *
 * @returns The library.
 */
export const loadTranslationLibrary = async (): Promise<unknown> => await import("i18next");
