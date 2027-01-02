import { useDeleteEducation, useOrderEducation } from "@/api";
import type { EducationResponseDto } from "@/api";
import { isolatedName, useTranslation } from "@/shared/i18n";
import { EducationDetails } from "@/shared/library-view";
import { ItemSection } from "./item-section";
import type { PagePartProps } from "./library-page";
import type { ListKind } from "./list-kind";

const educationList: ListKind<EducationResponseDto> = {
  kind: "education",
  look: "headed",
  textOf: (education) => <EducationDetails education={education} />,
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("education.add"),
      nameOf: ({ qualification }) => qualification,
      questionOf: ({ qualification }) => t("delete.item", { name: isolatedName(qualification) }),
      confirmText: t("delete.confirmEducation"),
    };
  },
  useListCalls: () => {
    const [deleteEducation, orderEducation] = [useDeleteEducation(), useOrderEducation()];
    return {
      remove: (educationId, params) => deleteEducation({ educationId, params }),
      order: (data) => orderEducation({ data }),
    };
  },
};

/**
 * What stands under the heading "Education": one card with every entry in the order of the user, and after it "Add an
 * education entry", where the new one will be.
 *
 * @param props - The page.
 * @returns The list, and the button or the form.
 */
export const EducationSection = ({ page }: PagePartProps) => (
  <ItemSection page={page} kind={educationList} items={page.library.education} />
);
