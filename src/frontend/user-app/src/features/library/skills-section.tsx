import { useDeleteSkill, useDeleteSkillGroup, useOrderSkillGroups, useOrderSkills } from "@/api";
import type { SkillGroupResponseDto, SkillResponseDto } from "@/api";
import { isolatedName, useTranslation } from "@/shared/i18n";
import pointStyles from "./bullets-list.module.css";
import { ItemSection } from "./item-section";
import type { PagePartProps } from "./library-page";
import type { ListKind } from "./list-kind";
import { SkillView } from "./skill-view";
import styles from "./skills-section.module.css";

/**
 * The skills of a group, each one a point with its name. They look like bullets, but stand closer on a wide page.
 */
const skillList: ListKind<SkillResponseDto> = {
  kind: "skill",
  look: "plain",
  listStyles: { list: `${pointStyles["list"] ?? ""} ${styles["list"] ?? ""}`, item: pointStyles["item"] },
  textOf: ({ name }) => <SkillView name={name} />,
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("skill.add"),
      emptyText: t("skill.empty"),
      nameOf: (skill) => skill.name,
      questionOf: (skill) => t("delete.item", { name: isolatedName(skill.name) }),
      confirmText: t("delete.confirmSkill"),
    };
  },
  useListCalls: () => {
    const [deleteSkill, orderSkills] = [useDeleteSkill(), useOrderSkills()];
    return {
      remove: (skillId, params) => deleteSkill({ skillId, params }),
      order: (data, skillGroupId) => orderSkills({ skillGroupId, data }),
    };
  },
};

/**
 * The groups of skills. Each one is a card named by its name, with its skills under it. The question before the delete
 * of a group says how many skills go with it, as the page shows them, when it has one.
 */
const skillGroupList: ListKind<SkillGroupResponseDto> = {
  kind: "skillGroup",
  look: "group",
  textOf: () => null,
  listOf: (page, { id, name, skills }) => (
    <ItemSection page={page} kind={skillList} items={skills} owner={{ id, name }} />
  ),
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("skillGroups.add"),
      nameOf: (group) => group.name,
      questionOf: ({ name: typed, skills: { length: count } }) => {
        const name = isolatedName(typed);
        return count === 0
          ? t("delete.item", { name })
          : t("delete.itemWithParts", { name, parts: t("count.skills", { count }) });
      },
      confirmText: t("delete.confirmSkillGroup"),
    };
  },
  useListCalls: () => {
    const [deleteGroup, orderGroups] = [useDeleteSkillGroup(), useOrderSkillGroups()];
    return {
      remove: (skillGroupId, params) => deleteGroup({ skillGroupId, params }),
      order: (data) => orderGroups({ data }),
    };
  },
};

/**
 * What stands under the heading "Skills": one card for each group in the order of the user, with its skills as points,
 * and after them "Add a skill group", or the form of a new group in the place of that button.
 *
 * @param props - The page.
 * @returns The cards, and the button or the form.
 */
export const SkillsSection = ({ page }: PagePartProps) => (
  <ItemSection page={page} kind={skillGroupList} items={page.library.skillGroups} />
);
