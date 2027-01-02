import type { RefusingAnswer } from "./account-mock-scenarios";
import type { ApiFieldError } from "./errors";
import type { LibraryResponseDto } from "./generated/model/library-response-dto.zod";
import { OrderRequestDto } from "./generated/model/order-request-dto.zod";
import { mockCreatedAt } from "./library-mock-fixtures";
import { mockLimits, readItem } from "./library-mock-values";
import type { ValueReader } from "./library-mock-values";

/**
 * What a call of the library API sends.
 */
export interface LibraryRequest {
  /** The JSON body; left out for a call that has none, such as a deletion. */
  readonly body?: unknown;

  /** The id in the path; left out for a call that names no item there. */
  readonly id?: string;

  /** The version in the query, which a deletion sends. */
  readonly version?: number;
}

/**
 * How a call ends: with the refusal of the server, or with the library after it and the stored item. A deletion and an
 * order answer no item. Without a library before the call there is none after it.
 */
export type LibraryCallEnd =
  { readonly refusal: RefusingAnswer } | { readonly library?: LibraryResponseDto | undefined; readonly item?: object };

/**
 * What a call does to a library. While the mock has no library to change, a call is accepted and stores nothing.
 */
export type LibraryCall = (library: LibraryResponseDto | undefined, sent: LibraryRequest) => LibraryCallEnd;

/**
 * What the server gives every item beside its values.
 */
export interface StoredRow {
  readonly id: string;
  readonly version: number;
  readonly createdAt: string;
}

/**
 * Changes one list of a kind. It also gets the id of the item the list stands under, when it stands under one.
 */
export type ListChange<Item> = (items: readonly Item[], parentId?: string) => Item[];

/**
 * What one kind of item is to the mock. Its four calls are made from it.
 *
 * @typeParam Item - A stored item.
 * @typeParam Add - The request that adds one.
 * @typeParam Edit - The request that edits one.
 */
interface MockedKind<Item extends StoredRow, Add extends object, Edit extends { readonly version: number }> {
  /** Changes every list of the kind in a library. */
  readonly change: (library: LibraryResponseDto, change: ListChange<Item>) => LibraryResponseDto;

  /** The schema of the request that adds an item. */
  readonly add: { readonly parse: (body: unknown) => Add };

  /** The schema of the request that edits an item. */
  readonly edit: { readonly parse: (body: unknown) => Edit };

  /** Makes the item from a request. An edit hands in the stored item, whose own lists stay as they are. */
  readonly itemOf: (row: StoredRow, read: ValueReader, request: Add | Edit, stored?: Item) => Item;
}

/**
 * The four calls of a kind.
 */
export interface KindCalls {
  /** Counts the items of the kind in a library. */
  readonly countIn: (library: LibraryResponseDto) => number;
  readonly add: LibraryCall;
  readonly edit: LibraryCall;
  readonly remove: LibraryCall;
  readonly order: LibraryCall;
}

/**
 * What the server gives a new item: an id, the first version and the moment it is made.
 */
export const newRow = (): StoredRow => ({ id: crypto.randomUUID(), version: 1, createdAt: new Date().toISOString() });

/**
 * Writes an item down to compare it. A value that is `null` and one that is left out are the same.
 */
export const textOf = (item: object): string => JSON.stringify(item, (_, value: unknown) => value ?? undefined);

/**
 * Tells why the server takes no list of ids as the new order of a list.
 *
 * @param ids - The ids of the request.
 * @returns The errors of the field; nothing for a list it compares with the stored one.
 */
const orderErrorsOf = (ids: readonly string[]): readonly ApiFieldError[] | undefined => {
  const limit = mockLimits.itemsInList;
  if (ids.length > limit) {
    return [{ field: "ids", code: "TooLong", limit }];
  }
  return ids.length === 0 || new Set(ids).size < ids.length ? [{ field: "ids", code: "Invalid" }] : undefined;
};

/**
 * One list of a kind, with the id of the item it stands under, when it stands under one.
 */
interface StoredList<Item> {
  readonly parentId: string | undefined;
  readonly items: readonly Item[];
}

/**
 * What of a kind finds its items.
 */
interface KindPlace<Item> {
  readonly change: (library: LibraryResponseDto, change: ListChange<Item>) => LibraryResponseDto;
}

/**
 * Lists every list of a kind, read on the way the kind changes them, so the two never differ.
 */
const listsOf = <Item>({ change }: KindPlace<Item>, library: LibraryResponseDto): readonly StoredList<Item>[] => {
  const lists: StoredList<Item>[] = [];
  change(library, (items, parentId) => {
    lists.push({ parentId, items });
    return [...items];
  });
  return lists;
};

const listUnder = <Item>(
  kind: KindPlace<Item>,
  library: LibraryResponseDto,
  parentId: string | undefined,
): readonly Item[] | undefined => listsOf(kind, library).find((list) => list.parentId === parentId)?.items;

const storedIn = <Item extends StoredRow>(
  kind: KindPlace<Item>,
  library: LibraryResponseDto | undefined,
  id: string | undefined,
): Item | undefined =>
  (library === undefined ? [] : listsOf(kind, library)).flatMap(({ items }) => items).find((item) => item.id === id);

const changeUnder = <Item>(
  kind: KindPlace<Item>,
  library: LibraryResponseDto,
  parentId: string | undefined,
  change: ListChange<Item>,
): LibraryResponseDto => kind.change(library, (items, id) => (id === parentId ? change(items) : [...items]));

/**
 * Makes the calls that change an item which stands in the library already.
 *
 * @param kind - The kind.
 * @returns The edit and the deletion. Both compare the version the user saw with the one of the stored item.
 */
const callsOfStoredItem = <Item extends StoredRow, Add extends object, Edit extends { readonly version: number }>(
  kind: MockedKind<Item, Add, Edit>,
): Pick<KindCalls, "edit" | "remove"> => ({
  edit: (library, { id = "", body }) => {
    const request = kind.edit.parse(body);
    const stored = storedIn(kind, library, id);
    const row = { id, version: request.version, createdAt: stored?.createdAt ?? mockCreatedAt };
    const checked = readItem((read) => kind.itemOf(row, read, request, stored));
    if ("refusal" in checked) {
      return checked;
    }
    const { item } = checked;
    const changed = { ...item, version: request.version + 1 };
    if (library === undefined) {
      return { item: changed };
    }
    if (stored === undefined) {
      return { refusal: "NotFound" };
    }
    if (stored.version !== request.version) {
      return { refusal: "ItemChanged" };
    }
    const isSame = textOf({ ...stored, ...item }) === textOf(stored);
    const answer = isSame ? stored : changed;
    return {
      item: answer,
      library: kind.change(library, (items) => items.map((one) => (one.id === id ? answer : one))),
    };
  },
  remove: (library, { id, version }) => {
    if (library === undefined) {
      return {};
    }
    const stored = storedIn(kind, library, id);
    if (stored === undefined) {
      return { refusal: "NotFound" };
    }
    if (stored.version !== version) {
      return { refusal: "ItemChanged" };
    }
    return { library: kind.change(library, (items) => items.filter((item) => item.id !== id)) };
  },
});

/**
 * Makes the four calls of a kind. They refuse what the server refuses, in its order: first the values, then an item
 * that is not there, then what does not fit the stored library.
 *
 * @param kind - The kind.
 * @returns The calls.
 */
export const callsOf = <Item extends StoredRow, Add extends object, Edit extends { readonly version: number }>(
  kind: MockedKind<Item, Add, Edit>,
): KindCalls => {
  return {
    countIn: (library) => listsOf(kind, library).reduce((count, { items }) => count + items.length, 0),
    ...callsOfStoredItem(kind),
    add: (library, { id, body }) => {
      const request = kind.add.parse(body);
      const checked = readItem((read) => kind.itemOf(newRow(), read, request));
      if ("refusal" in checked || library === undefined) {
        return checked;
      }
      const { item } = checked;
      const list = listUnder(kind, library, id);
      if (list === undefined || ("libraryId" in request && request.libraryId !== library.libraryId)) {
        return { refusal: "NotFound" };
      }
      return list.length >= mockLimits.itemsInList
        ? { refusal: "ListFull" }
        : { item, library: changeUnder(kind, library, id, (items) => [...items, item]) };
    },
    order: (library, { id, body }) => {
      const { ids } = OrderRequestDto.parse(body);
      const errors = orderErrorsOf(ids);
      if (errors !== undefined) {
        return { refusal: errors };
      }
      if (library === undefined) {
        return {};
      }
      const list = listUnder(kind, library, id);
      if (list === undefined || !ids.every((one) => list.some((item) => item.id === one))) {
        return { refusal: "NotFound" };
      }
      const places = new Map(ids.map((one, place) => [one, place]));
      const placeOf = (item: Item): number => places.get(item.id) ?? 0;
      return ids.length < list.length
        ? { refusal: "OrderChanged" }
        : {
            library: changeUnder(kind, library, id, (items) =>
              items.toSorted((one, other) => placeOf(one) - placeOf(other)),
            ),
          };
    },
  };
};
