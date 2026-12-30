import type { ReactNode } from "react";

/**
 * The props of {@link I18nProvider}.
 */
export interface I18nProviderProps {
  /** The part of the page that reads translated texts. */
  readonly children: ReactNode;
}

const translate: (key: string, values?: Record<string, string>) => string = (key) => key;

/**
 * Gives its children the translation instance. This is the signature only: the tests of the instance fail until
 * the provider is written.
 *
 * @param props - The children.
 * @returns The children.
 */
export const I18nProvider = ({ children }: I18nProviderProps) => <>{children}</>;

/**
 * Reads the typed translation function. This is the signature only: the tests of the instance fail until the
 * hook is written.
 *
 * @returns The translation function.
 */
export const useTranslation = () => ({ t: translate });
