import { useMemo } from "react";
import { useNewest } from "@/shared/page-parts";
import type { ItemPlace } from "./use-library-focus";
import type { LibraryPage } from "./library-page";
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
 * What the two move buttons of an item do. A direction the item cannot go to, or not yet, has nothing. All items of a
 * list that can go the same ways get the same object at each drawing, so only an item whose ways change is drawn again.
 */
export interface ItemMoves {
  /** Moves the item it is given one place up in the list as it is at the press. */
  readonly up: ((item: ItemPlace) => void) | undefined;

  /** Moves the item it is given one place down in the same way. */
  readonly down: ((item: ItemPlace) => void) | undefined;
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

const noWay: ItemMoves = { up: undefined, down: undefined };

/**
 * The one way the items of a list are moved, for every kind of item. A press moves the item by one place: the page
 * shows the new order at once and sends it, and the cache keeps the stored one until the library was read again. While
 * the move runs, the move buttons of this list wait. An item that came meanwhile stands at the end.
 *
 * The page keeps the moves and not the list, so a move ends well for the page also when the item that holds the
 * list is gone by then: see `useListMoves` for the ends.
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

  const moveBy = useNewest((place: ItemPlace, step: -1 | 1): void => {
    const from = items.findIndex(({ id }) => id === place.id);
    const [item, to] = [items[from], from + step];
    if (item === undefined || to < 0 || to >= items.length) {
      return;
    }
    const ids = items
      .map(({ id }) => id)
      .toSpliced(from, 1)
      .toSpliced(to, 0, item.id);
    moves.start({
      list,
      item: place,
      button: { ...place, spot: step < 0 ? "moveUp" : "moveDown" },
      ids,
      send,
      announcement: announcementOf(item, to + 1, items.length),
    });
  });
  const ways = useMemo(() => {
    const up = (item: ItemPlace): void => {
      moveBy(item, -1);
    };
    const down = (item: ItemPlace): void => {
      moveBy(item, 1);
    };
    return { both: { up, down }, first: { up: undefined, down }, last: { up, down: undefined } };
  }, [moveBy]);

  return {
    items,
    movesOf: (item) => {
      if (items.length < 2) {
        return undefined;
      }
      if (isRunning) {
        return noWay;
      }
      if (item === items[0]) {
        return ways.first;
      }
      return item === items.at(-1) ? ways.last : ways.both;
    },
  };
};
