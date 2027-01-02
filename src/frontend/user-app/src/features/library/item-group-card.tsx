import type { ReactNode } from "react";
import { HeadedItem } from "./headed-item";
import type { HeadedItemProps } from "./headed-item";
import cardStyles from "./item-card.module.css";
import styles from "./item-section.module.css";

/**
 * The props of {@link ItemGroupCard}: those of the item, whose level follows from where the group stands.
 */
export interface ItemGroupCardProps extends Omit<HeadedItemProps, "level"> {
  /** Whether the group stands in the card of another item. */
  readonly isInCard: boolean;

  /** What stands under the item: its own list, or nothing. */
  readonly children: ReactNode;
}

/**
 * A stored item that is a group of its own, named by the name of the item: the item itself with its actions, and under
 * it its own list, which stays while the form of the item is open. In a list of the page the group is a card with a
 * heading of level 3. In the card of another item it is a part of that card with a line above it, and its heading has
 * level 4.
 *
 * @param props - The page, the item, its name, its details, its actions, its question, its place and its list.
 * @returns The group.
 */
export const ItemGroupCard = ({ isInCard, children, ...item }: ItemGroupCardProps) => (
  <div className={isInCard ? styles["section"] : cardStyles["card"]} role="group" aria-label={item.name}>
    <HeadedItem {...item} level={isInCard ? 4 : 3} />
    {children}
  </div>
);
