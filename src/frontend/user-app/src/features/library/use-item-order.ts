import { useMemo } from "react";
import type { ItemPlace } from "./use-library-focus";
import type { LibraryPage, PagePartProps } from "./use-item-save";
import type { MovableList } from "./use-list-moves";

/**
 * What a list gives {@link useItemOrder}.
 *
 * @typeParam Item - A stored item.
 */
export interface ItemOrderOptions<Item> extends MovableList {
  /** The library page. */
  readonly page: LibraryPage;

  /** The items in the stored order. */
  readonly items: readonly Item[];

  /** Gives the finished text of the new place of an item, which is counted from one. */
  readonly announcementOf: (item: Item, position: number, total: number) => string;
}

/**
 * What the two move buttons of an item do. A direction the item cannot go to, or not yet, has nothing.
 */
export interface ItemMoves {
  /** Moves the item one place up. */
  readonly up: (() => void) | undefined;

  /** Moves the item one place down. */
  readonly down: (() => void) | undefined;
}

/**
 * What every item of a list is given beside its stored values.
 */
export interface ListedItemProps extends PagePartProps {
  /** What its move buttons do; nothing for the only item of a list, which has none. */
  readonly moves: ItemMoves | undefined;
}

/**
 * What {@link useItemOrder} gives a list.
 *
 * @typeParam Item - A stored item.
 */
export interface ItemOrder<Item> {
  /** The items in the order to show. */
  readonly items: readonly Item[];

  /** Gives the moves of an item of the list; nothing for a list of one, which has no move buttons. */
  readonly movesOf: (item: Item) => ItemMoves | undefined;
}

const inOrder = <Item extends { readonly id: string }>(
  items: readonly Item[],
  ids: readonly string[] | undefined,
): readonly Item[] => {
  const placeOf = ({ id }: Item): number => {
    const index = ids?.indexOf(id) ?? -1;
    return index === -1 ? items.length : index;
  };
  return ids === undefined ? items : items.toSorted((one, other) => placeOf(one) - placeOf(other));
};

/**
 * The one way the items of a list are moved, for every kind of item. A press moves the item by one place: the page
 * shows the new order at once and sends it, and the cache keeps the stored one until the library was read again. While
 * the move runs, the move buttons of this list wait. An item that came meanwhile stands at the end.
 *
 * The page keeps the moves and not the list, so a move ends well for the page also when the job or the role of the list
 * is gone by then: see `useListMoves` for the ends.
 *
 * @typeParam Item - A stored item.
 * @param options - The page, the list and what its kind gives.
 * @returns The items in the order to show, and the moves of each.
 */
export const useItemOrder = <Item extends { readonly id: string }>({
  page,
  list,
  items: stored,
  send,
  announcementOf,
}: ItemOrderOptions<Item>): ItemOrder<Item> => {
  const { moves } = page;
  const held = moves.heldOrder(list);
  const items = useMemo(() => inOrder(stored, held), [stored, held]);
  const isRunning = moves.isRunning(list);

  const moveTo = (item: Item, from: number, to: number): (() => void) | undefined => {
    if (isRunning || to < 0 || to >= items.length) {
      return undefined;
    }
    return () => {
      const place: ItemPlace = { kind: list.kind, id: item.id };
      const ids = items
        .map(({ id }) => id)
        .toSpliced(from, 1)
        .toSpliced(to, 0, item.id);
      moves.start({
        list,
        item: place,
        button: { ...place, spot: to < from ? "moveUp" : "moveDown" },
        ids,
        send,
        announcement: announcementOf(item, to + 1, items.length),
      });
    };
  };

  return {
    items,
    movesOf: (item) => {
      const from = items.indexOf(item);
      return items.length < 2 ? undefined : { up: moveTo(item, from, from - 1), down: moveTo(item, from, from + 1) };
    },
  };
};
