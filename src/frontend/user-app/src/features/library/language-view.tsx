import { LanguageLevelText } from "@/shared/library-view";
import type { LanguageLevelTextProps } from "@/shared/library-view";
import styles from "./item-text.module.css";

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
