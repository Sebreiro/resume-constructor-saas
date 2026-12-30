import type { FlatNamespace } from "i18next";
import type { ReactNode } from "react";
import { I18nextProvider, useTranslation as useLibraryTranslation } from "react-i18next";
import { currentLanguage, i18n } from "./instance";

/**
 * The props of {@link I18nProvider}.
 */
export interface I18nProviderProps {
  /** The part of the page that reads translated texts. */
  readonly children: ReactNode;
}

/**
 * Gives its children the app's one translation instance. The app shell wraps the whole page in it, and a
 * component test wraps what it renders. Start the instance with `initI18n` before the first render.
 *
 * @param props - The children.
 * @returns The children inside the translation context.
 */
export const I18nProvider = ({ children }: I18nProviderProps) => (
  <I18nextProvider i18n={i18n}>{children}</I18nextProvider>
);

/**
 * Reads the texts of the active interface language. The component renders again when the language changes. A
 * key that is not in the English files fails the type check at the call.
 *
 * @typeParam Ns - The namespace the keys are read from.
 * @param namespace - The namespace; the shared texts (`common`) when absent.
 * @returns The typed translation function `t`, and the code of the active language.
 */
export const useTranslation = <const Ns extends FlatNamespace | undefined = undefined>(namespace?: Ns) => {
  const { t } = useLibraryTranslation(namespace);
  return { t, language: currentLanguage() };
};
