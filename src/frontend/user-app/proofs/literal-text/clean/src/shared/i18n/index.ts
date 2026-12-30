import { useCallback } from "react";

/**
 * A stand-in for the translation hook of the shared i18n module, so the sample's import resolves: it gives a
 * component the function that reads a text by its key.
 *
 * @returns The translation function.
 */
export const useTranslation = (): { readonly t: (key: string) => string } => {
  const t = useCallback((key: string) => key, []);

  return { t };
};
