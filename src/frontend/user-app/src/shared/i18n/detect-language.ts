/**
 * Resolves the first interface language from the saved choice and the browser's language list. This is the
 * signature only: the tests beside this file fail until the function is written.
 */
export const detectLanguage: (savedLanguage: string | null, browserLanguages: readonly string[]) => string = () => "";
