import { useId } from "react";
import type { ChangeEvent } from "react";
import { useTranslation } from "./i18n-provider";
import { setLanguage } from "./instance";
import styles from "./language-switcher.module.css";
import { languages, resources } from "./resources";
import type { Language } from "./resources";

/**
 * The props of {@link LanguageSwitcher}.
 */
export interface LanguageSwitcherProps {
  /** Called with the language the user chose, after the page has switched to it and the choice is saved. */
  readonly onChoose?: (language: Language) => void;
}

/**
 * The language select of the page header: a native `select` with a visible label bound to it. It lists every
 * interface language in the fixed order of the languages list. Each option shows the name that the language's
 * own texts give it and carries that language's code in its `lang` attribute, whatever the interface language
 * is, so the names are data and not translated texts. The select shows the active language, and a choice
 * switches the page at once, with no reload and no message. After the switch it tells the caller which language
 * was chosen.
 *
 * @param props - The callback for a choice.
 * @returns The label and the select.
 */
export const LanguageSwitcher = ({ onChoose }: LanguageSwitcherProps) => {
  const { t, language } = useTranslation();
  const selectId = useId();

  const choose = async (chosen: Language): Promise<void> => {
    await setLanguage(chosen);
    onChoose?.(chosen);
  };

  const switchLanguage = (event: ChangeEvent<HTMLSelectElement>) => {
    const chosen = languages.find((code) => code === event.target.value);
    if (chosen !== undefined) {
      void choose(chosen);
    }
  };

  return (
    <div className={styles["switcher"]}>
      <label className={styles["label"]} htmlFor={selectId}>
        {t("language.label")}
      </label>
      <select id={selectId} className={styles["select"]} value={language} onChange={switchLanguage}>
        {languages.map((code) => (
          <option key={code} value={code} lang={code}>
            {resources[code].common.language.name}
          </option>
        ))}
      </select>
    </div>
  );
};
