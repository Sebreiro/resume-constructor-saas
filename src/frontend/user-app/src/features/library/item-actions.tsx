import { useTranslation } from "@/shared/i18n";
import { PageButton } from "./item-form";
import styles from "./item-actions.module.css";
import type { ItemMoves } from "./use-item-order";
import type { LibraryPage } from "./library-page";
import type { ItemPlace } from "./use-library-focus";

/**
 * The props of {@link ItemActions}.
 */
export interface ItemActionsProps {
  /** The library page. */
  readonly page: LibraryPage;

  /** The item the buttons act on. */
  readonly item: ItemPlace;

  /** The id of the element with the name of the item, which each button adds to its own text. */
  readonly nameId: string;

  /** What the move buttons do, from `useItemOrder`; left out for an item that has none. */
  readonly moves?: ItemMoves | undefined;

  /** Whether the item has a "Delete", which opens its question; left out for an item that has none. */
  readonly canDelete?: boolean;
}

/**
 * The action row of an item of the library, the same one for every kind. It is always visible, because a touch screen
 * has no pointer to show it. Each button is named by its text and then by the item, such as "Edit Acme Corp". A move
 * the item cannot make keeps its button, which is unavailable, so no button of the row changes its place.
 *
 * "Delete" opens the question before a delete and gives it focus, also when it is open already.
 *
 * @param props - The page, the item, its name, its moves, and whether it can be deleted.
 * @returns The row of buttons.
 */
export const ItemActions = ({ page, item, nameId, moves, canDelete = false }: ItemActionsProps) => {
  const { t } = useTranslation("library");
  const edit = { ...item, spot: "edit" } as const;
  const remove = { ...item, spot: "delete" } as const;
  const shared = { page, itemNameId: nameId, variant: "outlined", size: "compact" } as const;
  const pressOf = (move: ItemMoves["up"]) =>
    move &&
    (() => {
      move(item);
    });

  return (
    <div className={styles["actions"]}>
      <PageButton
        {...shared}
        place={edit}
        onPress={() => {
          page.openPart.open(edit);
        }}
      >
        {t("action.edit")}
      </PageButton>
      {moves === undefined ? null : (
        <>
          <PageButton {...shared} place={{ ...item, spot: "moveUp" }} onPress={pressOf(moves.up)}>
            {t("action.moveUp")}
          </PageButton>
          <PageButton {...shared} place={{ ...item, spot: "moveDown" }} onPress={pressOf(moves.down)}>
            {t("action.moveDown")}
          </PageButton>
        </>
      )}
      {canDelete ? (
        <PageButton
          {...shared}
          place={remove}
          onPress={() => {
            page.openPart.open(remove);
            page.focus.moveTo({ ...item, spot: "question" });
          }}
        >
          {t("action.delete")}
        </PageButton>
      ) : null}
    </div>
  );
};
