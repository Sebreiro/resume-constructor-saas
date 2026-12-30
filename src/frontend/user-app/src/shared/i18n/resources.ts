import enCommon from "./locales/en/common.json";
import enStart from "./locales/en/start.json";
import esCommon from "./locales/es/common.json";
import esStart from "./locales/es/start.json";

/**
 * The interface languages, in the fixed order in which the language select lists them.
 */
export const languages = ["en", "es"] as const;

/**
 * The code of an interface language.
 */
export type Language = (typeof languages)[number];

/**
 * The source language of the texts: every key is typed from its files, and it is the language of a visit with
 * no saved choice and no browser language the app has.
 */
export const fallbackLanguage = "en" satisfies Language;

/**
 * The namespace a translation call reads when it names none: the texts every screen shares.
 */
export const defaultNamespace = "common";

/**
 * The bundled texts of every language. Each language must hold every key of the English files: a key that is
 * missing in another language fails the type check here.
 */
export const resources = {
  en: { common: enCommon, start: enStart },
  es: { common: esCommon, start: esStart },
} as const satisfies Record<Language, { common: typeof enCommon; start: typeof enStart }>;
