import type { ReactNode } from "react";
import cardStyles from "./item-card.module.css";
import styles from "./item-section.module.css";

/**
 * The props of {@link ItemGroupCard}.
 */
export interface ItemGroupCardProps {
  /** The name of the item, which names the group. */
  readonly name: string;

  /** Whether the group stands in the card of another item. */
  readonly isInCard: boolean;

  /** The item itself, and under it its own list when it has one. */
  readonly children: ReactNode;
}

/**
 * A stored item that is a group of its own, named by the name of the item: the item itself with its actions, and under
 * it its own list, which stays while the form of the item is open. In a list of the page the group is a card with a
 * heading of level 3. In the card of another item it is a part of that card with a line above it, and its heading has
 * level 4.
 *
 * @param props - The name of the item, the place of the group, and what stands in it.
 * @returns The group.
 */
export const ItemGroupCard = ({ name, isInCard, children }: ItemGroupCardProps) => (
  <div className={isInCard ? styles["section"] : cardStyles["card"]} role="group" aria-label={name}>
    {children}
  </div>
);
