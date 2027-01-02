import type { LanguageLevel } from "@/api";
import { useTranslation } from "@/shared/i18n";

/**
 * The levels of a language in the order of the select, from the first step to a language the person grew up with. The
 * order is the one of the app: the contract gives its values no order.
 */
export const languageLevels: readonly LanguageLevel[] = ["A1", "A2", "B1", "B2", "C1", "C2", "Native"];

/**
 * The words of each level, by the last part of their key `level` in the `library` texts. Every level of the contract
 * has an entry, so a new one fails the type check until it has its words.
 */
const levelNames = {
  A1: "a1",
  A2: "a2",
  B1: "b1",
  B2: "b2",
  C1: "c1",
  C2: "c2",
  Native: "native",
} as const satisfies Readonly<Record<LanguageLevel, string>>;

/**
 * Finds a level of the app by its name in the contract.
 *
 * @param level - The name, which may be newer than the app.
 * @returns The level, or nothing for a name that the app does not know.
 */
export const levelOf = (level: string): LanguageLevel | undefined => languageLevels.find((known) => known === level);

/**
 * Gives the words of a level in the active language, such as "Advanced (C1)".
 *
 * @returns A function from a level to its words.
 */
export const useLevelText = (): ((level: LanguageLevel) => string) => {
  const { t } = useTranslation("library");

  return (level) => t(`level.${levelNames[level]}`);
};
