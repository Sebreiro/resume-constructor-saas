import { useDeleteBullet, useOrderBullets } from "@/api";
import type { BulletResponseDto } from "@/api";
import { FormattedText } from "@/shared/formatted-text";
import { useTranslation } from "@/shared/i18n";
import { toTextRuns } from "@/shared/library-view";
import styles from "./bullets-list.module.css";
import type { ListKind } from "./list-kind";

/**
 * The bullets of a role, each one its text with bold words and links beside a disc. A bullet has no name, so its
 * buttons are named by its number, which is not shown, and its move is announced by its place alone.
 */
export const bulletList: ListKind<BulletResponseDto> = {
  kind: "bullet",
  look: "hiddenName",
  listStyles: { list: styles["list"], item: styles["item"] },
  textOf: ({ runs }) => <FormattedText runs={toTextRuns(runs)} />,
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("bullet.add"),
      emptyText: t("bullet.empty"),
      nameOf: (_bullet, number) => t("bullet.name", { number }),
      movedText: (_bullet, position, total) => t("announce.movedBullet", { position, total }),
      questionOf: () => t("delete.bullet"),
      confirmText: t("delete.confirmBullet"),
    };
  },
  useListCalls: () => {
    const [deleteBullet, orderBullets] = [useDeleteBullet(), useOrderBullets()];
    return {
      remove: (bulletId, params) => deleteBullet({ bulletId, params }),
      order: (data, roleId) => orderBullets({ roleId, data }),
    };
  },
};
