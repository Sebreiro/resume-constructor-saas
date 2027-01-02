import enAccount from "./locales/en/account.json";
import enCommon from "./locales/en/common.json";
import enLegal from "./locales/en/legal.json";
import enLibrary from "./locales/en/library.json";
import enResumes from "./locales/en/resumes.json";
import enStart from "./locales/en/start.json";
import esAccount from "./locales/es/account.json";
import esCommon from "./locales/es/common.json";
import esLegal from "./locales/es/legal.json";
import esLibrary from "./locales/es/library.json";
import esResumes from "./locales/es/resumes.json";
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
  en: { account: enAccount, common: enCommon, legal: enLegal, library: enLibrary, resumes: enResumes, start: enStart },
  es: { account: esAccount, common: esCommon, legal: esLegal, library: esLibrary, resumes: esResumes, start: esStart },
} as const satisfies Record<
  Language,
  {
    account: typeof enAccount;
    common: typeof enCommon;
    legal: typeof enLegal;
    library: typeof enLibrary;
    resumes: typeof enResumes;
    start: typeof enStart;
  }
>;
