import { fallbackLanguage, languages } from "./resources";
import type { Language } from "./resources";

const toLanguage = (code: string | null | undefined): Language | undefined =>
  languages.find((language) => language === code);

const toPrimaryCode = (tag: string): string | undefined => tag.split("-")[0]?.toLowerCase();

/**
 * Resolves the interface language of a visit: the saved choice when it is the code of an interface language;
 * else the first entry of the browser's language list whose part before the hyphen, in lower case, is such a
 * code, so a region tag such as `es-MX` counts as its language; else English. It reads no storage and no
 * browser object itself: the caller passes both values.
 *
 * @param savedLanguage - The value read from storage, or `null` when there is none or storage cannot be read.
 * @param browserLanguages - The browser's language tags, the most wanted first.
 * @returns The code of the language to show.
 */
export const detectLanguage = (savedLanguage: string | null, browserLanguages: readonly string[]): Language => {
  const saved = toLanguage(savedLanguage);
  if (saved !== undefined) {
    return saved;
  }
  for (const tag of browserLanguages) {
    const language = toLanguage(toPrimaryCode(tag));
    if (language !== undefined) {
      return language;
    }
  }
  return fallbackLanguage;
};
