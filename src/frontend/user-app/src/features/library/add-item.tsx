import type { ReactNode } from "react";
import styles from "./item-card.module.css";
import { PageButton } from "./item-form";
import type { LibraryPage } from "./use-item-save";
import { isSamePlace } from "./use-library-focus";
import type { OpenPart } from "./use-open-part";

/**
 * The props of {@link AddItem}.
 */
export interface AddItemProps {
  /** The library page. */
  readonly page: LibraryPage;

  /** The place of the button: the kind of the new item, and the id of what it belongs to when it belongs to an item. */
  readonly part: OpenPart;

  /** The text of the button. */
  readonly text: string;

  /** The form of the new item. */
  readonly children: ReactNode;

  /**
   * The stored name of the item the list belongs to, which the name of the button ends with; left out for a list of the
   * page.
   */
  readonly ownerName?: string;
}

/**
 * What stands after every list, where the new item will be: the add button, or the form of the new item in its place. A
 * list of the page has a tonal button 16 px under it and the form in a card of its own. The list of an item stands in
 * the card of that item: it has a compact outlined button, named by its text and then by the item, and the card gives
 * the distance. The name of the item is the stored one and is not read from its heading, because the heading leaves
 * while the form of the item is open.
 *
 * @param props - The page, the place, the text of the button and the form.
 * @returns The button or the form.
 */
export const AddItem = ({ page, part, text, children, ownerName }: AddItemProps) => {
  const { openPart } = page;
  const isInCard = ownerName !== undefined;

  if (isSamePlace(openPart.part, part)) {
    return isInCard ? children : <div className={styles["card"]}>{children}</div>;
  }
  const look = isInCard ? ({ variant: "outlined", size: "compact" } as const) : ({ variant: "tonal" } as const);

  return (
    <div className={isInCard ? undefined : styles["add"]}>
      <PageButton
        page={page}
        place={part}
        aria-label={isInCard ? `${text} ${ownerName}` : undefined}
        {...look}
        onPress={() => {
          openPart.open(part);
        }}
      >
        {text}
      </PageButton>
    </div>
  );
};
