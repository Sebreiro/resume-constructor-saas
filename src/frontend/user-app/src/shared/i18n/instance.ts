import type { Language } from "./resources";

/**
 * Starts the one translation instance. This is the signature only: the tests beside this file fail until the
 * function is written.
 */
export const initI18n: (language?: Language) => Promise<void> = () => Promise.resolve();

/**
 * Switches the interface language. This is the signature only: the tests beside this file fail until the
 * function is written.
 */
export const setLanguage: (language: Language) => Promise<void> = () => Promise.resolve();
