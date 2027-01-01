import { useDeleteRole } from "@/api";
import type { RoleResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { BulletsList } from "./bullets-list";
import { DeleteQuestion } from "./delete-question";
import { HeadedItem } from "./headed-item";
import { RoleDetails } from "./role-form";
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
 * The question before the delete of a role, which says how many bullets go with it, when it has one.
 */
const RoleQuestion = ({ page, role, isOnlyRole }: Omit<RoleItemProps, "moves">) => {
  const { t } = useTranslation("library");
  const deleteRole = useDeleteRole();
  const { id, version, title: name, bullets } = role;
  const { length: count } = bullets;

  return (
    <DeleteQuestion
      page={page}
      part={{ spot: "delete", kind: "role", id }}
      version={version}
      remove={(shownVersion) => deleteRole({ roleId: id, params: { version: shownVersion } })}
      question={
        count === 0
          ? t("delete.role", { name })
          : t("delete.roleWithBullets", { name, bullets: t("count.bullets", { count }) })
      }
      confirm={t("delete.confirmRole")}
      isOnlyRole={isOnlyRole}
    />
  );
};

/**
 * One role of a job, a group named by its title: the title, the dates and the location with its actions, or its form in
 * their place, and under them its bullets, which stay while the form is open. The only role of a job has no "Delete",
 * because a job always has a role.
 *
 * @param props - The page, the role, its moves and whether it is the only one.
 * @returns The group.
 */
export const RoleItem = ({ page, role, isOnlyRole, moves }: RoleItemProps) => (
  <div className={styles["section"]} role="group" aria-label={role.title}>
    <HeadedItem
      page={page}
      item={{ kind: "role", id: role.id }}
      level={4}
      name={role.title}
      details={<RoleDetails role={role} />}
      moves={moves}
      canDelete={!isOnlyRole}
      question={<RoleQuestion page={page} role={role} isOnlyRole={isOnlyRole} />}
    />
    <BulletsList page={page} role={role} />
  </div>
);
