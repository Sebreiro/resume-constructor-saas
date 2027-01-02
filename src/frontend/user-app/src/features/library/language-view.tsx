import { levelOf, useLevelText } from "@/shared/library-view";
import styles from "./item-text.module.css";

/**
 * The props of {@link LanguageLevelText}.
 */
export interface LanguageLevelTextProps {
  /** The level, by its name in the contract. */
  readonly level: string;
}

/**
 * The level of a language in the words of the select. A level the app does not know would be left out, and its name not
 * shown, but the page never gets one: the schema of the answer refuses it first, and then the library does not load.
 *
 * @param props - The level.
 * @returns The line, or nothing.
 */
export const LanguageLevelText = ({ level }: LanguageLevelTextProps) => {
  const textOf = useLevelText();
  const known = levelOf(level);

  return known === undefined ? null : <p className={styles["line"]}>{textOf(known)}</p>;
};

/**
 * The props of {@link LanguageText}.
 */
export interface LanguageTextProps extends LanguageLevelTextProps {
  /** The name of the language. */
  readonly name: string;
}

/**
 * A language as it is read: its name, and its level under it.
 *
 * @param props - The name and the level.
 * @returns The lines.
 */
export const LanguageText = ({ name, level }: LanguageTextProps) => (
  <div>
    <p className={styles["name"]} dir="auto">
      {name}
    </p>
    <LanguageLevelText level={level} />
  </div>
);
