import { createInstance } from "i18next";
import { initReactI18next } from "react-i18next/initReactI18next";

/**
 * A title translated in the shared formatted text module, which may import the editor and not the translation
 * library.
 */
export const translatedTitle = createInstance().use(initReactI18next).t("title");

/**
 * Loads the translation library on demand.
 *
 * @returns The library.
 */
export const loadTranslationLibrary = async (): Promise<unknown> => await import("i18next");
