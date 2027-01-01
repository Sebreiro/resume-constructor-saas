import { useDeleteRole } from "@/api";
import type { RoleResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { BulletsList } from "./bullets-list";
import { DeleteQuestion } from "./delete-question";
import { HeadedItem } from "./headed-item";
import { RoleDetails, RoleForm } from "./role-form";
import type { ListedItemProps } from "./use-item-order";
import styles from "./work-part.module.css";

/**
 * The props of {@link RoleItem}.
 */
export interface RoleItemProps extends ListedItemProps {
  /** The stored role. */
  readonly role: RoleResponseDto;

  /** Whether it is the only role of its job, which cannot be deleted. */
  readonly isOnlyRole: boolean;
}

/**
 * Gives the question before the delete of a role, which says how many bullets go with it, when it has one.
 */
const useRoleQuestion = ({ title: name, bullets: { length: count } }: RoleResponseDto): string => {
  const { t } = useTranslation("library");
  return count === 0
    ? t("delete.role", { name })
    : t("delete.roleWithBullets", { name, bullets: t("count.bullets", { count }) });
};

/**
 * One role of a job, a group named by its title: the title, the dates and the location with its actions, or its form in
 * their place, and under them its bullets, which stay while the form is open. The only role of a job has no "Delete",
 * because a job always has a role.
 *
 * @param props - The page, the role, its moves and whether it is the only one.
 * @returns The group.
 */
export const RoleItem = ({ page, role, isOnlyRole, moves }: RoleItemProps) => {
  const { t } = useTranslation("library");
  const deleteRole = useDeleteRole();
  const question = useRoleQuestion(role);
  const { id, title, version } = role;
  const item = { kind: "role", id } as const;

  return (
    <div className={styles["section"]} role="group" aria-label={title}>
      <HeadedItem
        page={page}
        item={item}
        level={4}
        name={title}
        details={<RoleDetails role={role} />}
        moves={moves}
        canDelete={!isOnlyRole}
        form={<RoleForm page={page} part={{ ...item, spot: "edit" }} />}
        question={
          <DeleteQuestion
            page={page}
            part={{ ...item, spot: "delete" }}
            version={version}
            question={question}
            confirm={t("delete.confirmRole")}
            isOnlyRole={isOnlyRole}
            remove={(shownVersion) => deleteRole({ roleId: id, params: { version: shownVersion } })}
          />
        }
      />
      <BulletsList page={page} role={role} />
    </div>
  );
};
