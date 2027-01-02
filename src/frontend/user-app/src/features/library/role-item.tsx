import { useDeleteRole, useOrderRoles } from "@/api";
import type { RoleResponseDto } from "@/api";
import { isolatedName, useTranslation } from "@/shared/i18n";
import { RoleDetails } from "@/shared/library-view";
import { bulletList } from "./bullets-list";
import { ItemSection } from "./item-section";
import type { ListKind } from "./list-kind";

/**
 * The roles of a job. Each one is a group named by its title: the title, the dates and the location, and under them its
 * bullets. The only role of a job has no "Delete", because a job always has a role. The question before the delete of
 * another one says how many bullets go with it, when it has one.
 */
export const roleList: ListKind<RoleResponseDto> = {
  kind: "role",
  look: "group",
  textOf: (role) => <RoleDetails role={role} />,
  listOf: (page, { id, title: name, bullets }) => (
    <ItemSection page={page} kind={bulletList} items={bullets} owner={{ id, name }} />
  ),
  canDelete: (count) => count > 1,
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("role.add"),
      nameOf: ({ title }) => title,
      questionOf: ({ title, bullets: { length: count } }) => {
        const name = isolatedName(title);
        return count === 0
          ? t("delete.role", { name })
          : t("delete.roleWithBullets", { name, bullets: t("count.bullets", { count }) });
      },
      confirmText: t("delete.confirmRole"),
    };
  },
  useListCalls: () => {
    const [deleteRole, orderRoles] = [useDeleteRole(), useOrderRoles()];
    return {
      remove: (roleId, params) => deleteRole({ roleId, params }),
      order: (data, jobId) => orderRoles({ jobId, data }),
    };
  },
};
