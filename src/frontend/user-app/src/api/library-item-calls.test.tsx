import { QueryClient, QueryClientProvider, QueryObserver } from "@tanstack/react-query";
import type { PropsWithChildren } from "react";
import { expect, onTestFinished, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import {
  useAddSpokenLanguage,
  useDeleteSpokenLanguage,
  useEditSpokenLanguage,
  useOrderSpokenLanguages,
} from "./library-flat-calls";
import { libraryReads, mockFilledLibrary, sentLibraryRequests } from "./library-mock-scenarios";
import type { LibraryOperationName } from "./library-mock-scenarios";
import type { LibraryChange } from "./library-call";
import { libraryQueryOptions } from "./library-query";
import type { LibraryResponseDto } from "./library-query";
import { applyAccountMock, applyLibraryMock } from "./mock-worker";

const { queryKey: libraryKey } = libraryQueryOptions();

const { libraryId } = mockFilledLibrary;

/**
 * A stored item, as far as every kind has the same members.
 */
interface StoredItem {
  readonly id: string;
  readonly version: number;
  readonly createdAt: string;
}

/**
 * The four calls of a kind with the values of the test. Each one gets only what the test learns while it runs.
 */
interface TestedCalls {
  readonly add: () => Promise<LibraryChange<StoredItem>>;
  readonly edit: (id: string, version: number) => Promise<LibraryChange<StoredItem>>;
  readonly order: (ids: string[]) => Promise<unknown>;
  readonly remove: (id: string, version: number) => Promise<LibraryChange>;
}

/**
 * One kind in the table of the test.
 */
interface KindRow {
  /** The operations in the order add, edit, order, delete. */
  readonly operations: readonly [
    LibraryOperationName,
    LibraryOperationName,
    LibraryOperationName,
    LibraryOperationName,
  ];

  /** The id in the path of the add and of the order; left out for a kind with a list of its own. */
  readonly parentId?: string;

  /** Finds the list of the kind in a library; the one under the parent for a kind that has one. */
  readonly listIn: (library: LibraryResponseDto) => readonly StoredItem[];

  /** The values of the add. */
  readonly added: object;

  /** The values of the edit, which leave out every value that may be missing. */
  readonly edited: object;

  /** What the server answers for a value the edit leaves out. */
  readonly removed: object;

  /** The hooks of the kind. */
  readonly useCalls: () => TestedCalls;
}

const language = { name: "Esperanto", level: "C1" } as const;

const editedLanguage = { name: "Esperanto", level: "Native" } as const;

const rows: readonly KindRow[] = [
  {
    operations: ["addSpokenLanguage", "editSpokenLanguage", "orderSpokenLanguages", "deleteSpokenLanguage"],
    listIn: ({ spokenLanguages }) => spokenLanguages,
    added: language,
    edited: editedLanguage,
    removed: {},
    useCalls: () => {
      const [add, edit] = [useAddSpokenLanguage(), useEditSpokenLanguage()];
      const [order, remove] = [useOrderSpokenLanguages(), useDeleteSpokenLanguage()];
      return {
        add: () => add({ data: { libraryId, ...language } }),
        edit: (spokenLanguageId, version) => edit({ spokenLanguageId, data: { version, ...editedLanguage } }),
        order: (ids) => order({ data: { ids } }),
        remove: (spokenLanguageId, version) => remove({ spokenLanguageId, params: { version } }),
      };
    },
  },
];

const cases = rows.map((row) => ({ name: row.operations[0].slice("add".length), ...row }));

/**
 * Renders the calls of a kind for a signed-in user, with a page that shows the filled library.
 *
 * @param row - The kind.
 * @returns The calls, the list of the kind on the page, and how many requests for the library came after its first one.
 */
const renderCalls = async ({ useCalls, listIn }: KindRow) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary });
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  onTestFinished(new QueryObserver(client, libraryQueryOptions()).subscribe(() => undefined));
  await expect.poll(() => client.getQueryData(libraryKey)).toBeDefined();
  const readsBefore = libraryReads();
  const wrapper = (props: PropsWithChildren) => <QueryClientProvider client={client} {...props} />;
  const { result } = await renderHook(useCalls, { wrapper });

  return {
    calls: result.current,
    listNow: () => listIn(client.getQueryData(libraryKey) ?? mockFilledLibrary),
    readsAgain: () => libraryReads() - readsBefore,
  };
};

test.for(cases)("$name: adds one at the end, edits it, sends the order and deletes one", async (row) => {
  const { calls, listNow, readsAgain } = await renderCalls(row);
  const stored = row.listIn(mockFilledLibrary);
  const [first] = stored;
  const inPath = row.parentId === undefined ? {} : { id: row.parentId };

  const { item: added } = await calls.add();
  const afterAdd = listNow();
  const { item: edited } = await calls.edit(added.id, 1);
  const ids = [added.id, ...stored.map(({ id }) => id)];
  await calls.order(ids);
  const readsAfterOrder = readsAgain();
  await calls.remove(first?.id ?? "", 1);

  const rowOfAdded = { id: added.id, createdAt: added.createdAt };
  expect(added).toMatchObject({ version: 1, ...row.added });
  expect(afterAdd).toEqual([...stored, added]);
  expect(edited).toEqual({ ...rowOfAdded, version: 2, ...row.removed, ...row.edited });
  expect(listNow()).toEqual([edited, ...stored.slice(1)]);
  const [add, edit, order, remove] = row.operations;
  expect(sentLibraryRequests()).toEqual([
    { operation: add, ...inPath, body: { ...(row.parentId === undefined ? { libraryId } : {}), ...row.added } },
    { operation: edit, id: added.id, body: { version: 1, ...row.edited } },
    { operation: order, ...inPath, body: { ids } },
    { operation: remove, id: first?.id, version: 1 },
  ]);
  expect([readsAfterOrder, readsAgain()]).toEqual([2, 3]);
});

test.for(cases)("$name: an older version is refused, sent once, and the stored item stays", async (row) => {
  const { calls, listNow, readsAgain } = await renderCalls(row);
  const [first] = row.listIn(mockFilledLibrary);
  const refusal = { status: 409, code: "ItemChanged" };

  await expect(calls.edit(first?.id ?? "", 7)).rejects.toMatchObject(refusal);
  await expect(calls.remove(first?.id ?? "", 7)).rejects.toMatchObject(refusal);

  expect(listNow()).toEqual(row.listIn(mockFilledLibrary));
  expect(sentLibraryRequests().map(({ operation }) => operation)).toEqual([row.operations[1], row.operations[3]]);
  expect(readsAgain()).toBe(0);
});
