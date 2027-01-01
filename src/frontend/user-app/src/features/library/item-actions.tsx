import { useTranslation } from "@/shared/i18n";
import { PageButton } from "./item-form";
import styles from "./item-actions.module.css";
import type { LibraryPage } from "./use-item-save";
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
}

/**
 * The action row of an item of the library, the same one for every kind. It is always visible, because a touch screen
 * has no pointer to show it. Each button is named by its text and then by the item, such as "Edit Acme Corp".
 *
 * @param props - The page, the item and its name.
 * @returns The row of buttons.
 */
export const ItemActions = ({ page, item, nameId }: ItemActionsProps) => {
  const { t } = useTranslation("library");
  const edit = { ...item, spot: "edit" } as const;
  const shared = { page, itemNameId: nameId, variant: "outlined", size: "compact" } as const;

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
    </div>
  );
};
