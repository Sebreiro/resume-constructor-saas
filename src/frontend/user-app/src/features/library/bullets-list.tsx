import { useOrderBullets } from "@/api";
import type { RoleResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { AddItem } from "./add-item";
import { BulletForm } from "./bullet-form";
import { BulletItem } from "./bullet-item";
import styles from "./bullets-list.module.css";
import { useItemOrder } from "./use-item-order";
import type { PagePartProps } from "./use-item-save";

/**
 * The props of {@link BulletsList}.
 */
export interface BulletsListProps extends PagePartProps {
  /** The stored role. */
  readonly role: RoleResponseDto;
}

/**
 * The bullets of a role in the order of the user, or the text that says there is none, and after them "Add a bullet" or
 * the form of a new one. The move of a bullet is announced by its place alone, because a bullet has no name.
 *
 * @param props - The page and the role.
 * @returns The list, and the button or the form.
 */
export const BulletsList = ({ page, role }: BulletsListProps) => {
  const { t } = useTranslation("library");
  const orderBullets = useOrderBullets();
  const addBullet = { spot: "add", kind: "bullet", id: role.id } as const;
  const { items: bullets, movesOf } = useItemOrder({
    page,
    list: addBullet,
    items: role.bullets,
    send: (ids) => orderBullets({ roleId: role.id, data: { ids: [...ids] } }),
    announcementOf: (_bullet, position, total) => t("announce.movedBullet", { position, total }),
  });

  return (
    <div className={styles["part"]}>
      {bullets.length === 0 ? (
        <p className={styles["empty"]}>{t("bullet.empty")}</p>
      ) : (
        <ul className={styles["list"]}>
          {bullets.map((bullet, index) => (
            <BulletItem key={bullet.id} page={page} bullet={bullet} number={index + 1} moves={movesOf(bullet)} />
          ))}
        </ul>
      )}
      <AddItem
        text={t("bullet.add")}
        page={page}
        part={addBullet}
        ownerNameId={page.focus.idOf({ spot: "heading", kind: "role", id: role.id })}
      >
        <BulletForm page={page} part={addBullet} />
      </AddItem>
    </div>
  );
};
