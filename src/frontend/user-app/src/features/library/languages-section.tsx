import { useDeleteSpokenLanguage, useOrderSpokenLanguages } from "@/api";
import type { SpokenLanguageResponseDto } from "@/api";
import { isolatedName, useTranslation } from "@/shared/i18n";
import { LanguageLevelText } from "@/shared/library-view";
import { ItemSection } from "./item-section";
import type { PagePartProps } from "./library-page";
import type { ListKind } from "./list-kind";

const languageList: ListKind<SpokenLanguageResponseDto> = {
  kind: "language",
  look: "headed",
  textOf: ({ level }) => <LanguageLevelText level={level} />,
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("languages.add"),
      nameOf: ({ name }) => name,
      questionOf: ({ name }) => t("delete.item", { name: isolatedName(name) }),
      confirmText: t("delete.confirmLanguage"),
    };
  },
  useListCalls: () => {
    const [deleteLanguage, orderLanguages] = [useDeleteSpokenLanguage(), useOrderSpokenLanguages()];
    return {
      remove: (spokenLanguageId, params) => deleteLanguage({ spokenLanguageId, params }),
      order: (data) => orderLanguages({ data }),
    };
  },
};

/**
 * What stands under the heading "Languages": one card with every language in the order of the user, its name as a
 * heading with its level under it, and after the card "Add a language", where the new one will be.
 *
 * @param props - The page.
 * @returns The list, and the button or the form.
 */
export const LanguagesSection = ({ page }: PagePartProps) => (
  <ItemSection page={page} kind={languageList} items={page.library.spokenLanguages} />
);
