import { createInstance } from "i18next";
import { initReactI18next } from "react-i18next/initReactI18next";

/**
 * A title translated by an instance the feature builds itself, so it bypasses the shared i18n module: one import
 * names the translation library and one names a sub-path of it.
 */
export const translatedTitle = createInstance().use(initReactI18next).t("title");

/**
 * Loads the translation library on demand, which bypasses the shared i18n module as well.
 *
 * @returns The library.
 */
export const loadTranslationLibrary = async (): Promise<unknown> => await import("i18next");
