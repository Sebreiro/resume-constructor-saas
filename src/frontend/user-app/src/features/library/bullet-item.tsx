import { useId } from "react";
import { useDeleteBullet } from "@/api";
import type { BulletResponseDto } from "@/api";
import { FormattedText } from "@/shared/formatted-text";
import { useTranslation } from "@/shared/i18n";
import { BulletForm } from "./bullet-form";
import styles from "./bullets-list.module.css";
import { DeleteQuestion } from "./delete-question";
import { ItemView } from "./item-view";
import { toTextRuns } from "./library-runs";
import type { ListedItemProps } from "./use-item-order";

/**
 * The props of {@link BulletItem}.
 */
export interface BulletItemProps extends ListedItemProps {
  /** The stored bullet. */
  readonly bullet: BulletResponseDto;

  /** Its place in the list, counted from one, which names its buttons. */
  readonly number: number;
}

/**
 * The question before the delete of a bullet.
 */
const BulletQuestion = ({ page, bullet: { id, version } }: Pick<BulletItemProps, "page" | "bullet">) => {
  const { t } = useTranslation("library");
  const deleteBullet = useDeleteBullet();

  return (
    <DeleteQuestion
      page={page}
      part={{ spot: "delete", kind: "bullet", id }}
      version={version}
      question={t("delete.bullet")}
      confirm={t("delete.confirmBullet")}
      remove={(shownVersion) => deleteBullet({ bulletId: id, params: { version: shownVersion } })}
    />
  );
};

/**
 * One bullet of a role: its text with bold words and links and its actions, or its form in their place. Its buttons are
 * named by its number, which is not shown. A role can have many bullets, so what only an open form or question needs is
 * in the parts that are on the page while it is open.
 *
 * @param props - The page, the bullet, its number and its moves.
 * @returns The list item.
 */
export const BulletItem = ({ page, bullet, number, moves }: BulletItemProps) => {
  const { t } = useTranslation("library");
  const nameId = useId();
  const item = { kind: "bullet", id: bullet.id } as const;

  return (
    <li className={styles["item"]}>
      <ItemView
        text={
          <div className={styles["text"]}>
            <FormattedText runs={toTextRuns(bullet.runs)} />
            <span id={nameId} hidden>
              {t("bullet.name", { number })}
            </span>
          </div>
        }
        page={page}
        item={item}
        nameId={nameId}
        moves={moves}
        form={<BulletForm page={page} part={{ ...item, spot: "edit" }} />}
        question={<BulletQuestion page={page} bullet={bullet} />}
        canDelete
      />
    </li>
  );
};
