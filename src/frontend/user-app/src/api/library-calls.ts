import { useMutation, useQueryClient } from "@tanstack/react-query";
import type { QueryClient, UseMutationOptions } from "@tanstack/react-query";
import {
  getAddContactMutationOptions,
  getEditContactMutationOptions,
  getLibrary,
  getSaveProfileMutationOptions,
} from "./generated/endpoints/library/library";
import { isSessionLostError, sessionQueryOptions } from "./session-query";
import { libraryQueryOptions } from "./library-query";
import type { LibraryResponseDto } from "./library-query";
import { sentOnce } from "./sent-once";
import { userDataKey } from "./user-data";

export type { ContactResponseDto } from "./generated/model/contact-response-dto.zod";
export { ContactType } from "./generated/model/contact-type.zod";
export type { ProfileResponseDto } from "./generated/model/profile-response-dto.zod";
export type { SaveProfileRequestDto } from "./generated/model/save-profile-request-dto.zod";

/**
 * How a change of the library ended that the server stored: `saved` with the library as it is now, which the page
 * shows by then, or `savedNotRead` when the library could not be read again. A change the server did not store is no
 * value of this type: its call rejects with one of the api module's errors, so the two are never mixed up.
 *
 * @typeParam Item - What the server answered to the change: the stored item, or nothing.
 */
export type LibraryChange<Item = unknown> =
  | { readonly kind: "saved"; readonly item: Item; readonly library: LibraryResponseDto }
  | { readonly kind: "savedNotRead"; readonly item: Item };

/**
 * Reads the library again after a change, and waits for the answer. A read that still runs is ended first, because its
 * answer may be older than the change. Only a library that a page shows is read: after the page was left nobody needs
 * it, and the browser may be signed in to another account by then. A library that left the cache while it was read
 * counts as not read.
 *
 * @param queryClient - The query client that holds the library.
 * @returns The library in the cache after the read, or nothing when the read failed or no page shows a library.
 */
const readAgain = async (queryClient: QueryClient): Promise<LibraryResponseDto | undefined> => {
  const { queryKey } = libraryQueryOptions();
  const shown = { queryKey, exact: true, type: "active" } as const;
  const cache = queryClient.getQueryCache();
  const query = cache.find<LibraryResponseDto>(shown);
  await queryClient.refetchQueries(shown);
  return query !== undefined && query === cache.find(shown) && query.state.status === "success"
    ? query.state.data
    : undefined;
};

/**
 * Waits for the session answer that the app asks for after an error that says the session is lost, so a form keeps its
 * waiting look until it is known whether the page stays. A session that was not asked again is not asked here, and a
 * session request that fails ends the wait too.
 *
 * @param queryClient - The query client that holds the session answer.
 * @returns A promise that settles with the session request and never rejects.
 */
const sessionAnswered = async (queryClient: QueryClient): Promise<void> => {
  const options = sessionQueryOptions();
  if (queryClient.isFetching({ queryKey: options.queryKey, exact: true }) > 0) {
    await queryClient.query(options).catch(() => undefined);
  }
};

/**
 * Builds the hook of a call that changes the library, the same way for every kind of item: the request is sent once,
 * and after the server stored the change the library is read again.
 *
 * @typeParam Item - What the server answers to the change.
 * @typeParam Variables - The variables of the generated call.
 * @param options - Gives the generated mutation options of the operation.
 * @returns The hook. Its function resolves with a {@link LibraryChange} and rejects with one of the api module's
 * errors when the server did not store the change.
 */
const libraryCall =
  <Item, Variables>(options: () => UseMutationOptions<Item, Error, Variables>) =>
  () => {
    const queryClient = useQueryClient();
    const { mutateAsync } = useMutation({ ...options(), ...sentOnce });

    return async (variables: Variables): Promise<LibraryChange<Item>> => {
      const item = await mutateAsync(variables).catch(async (error: unknown) => {
        if (isSessionLostError(error)) {
          await sessionAnswered(queryClient);
        }
        throw error;
      });
      const library = await readAgain(queryClient);
      return library === undefined ? { kind: "savedNotRead", item } : { kind: "saved", item, library };
    };
  };

/**
 * The call of the `saveProfile` operation, as a function whose argument is `{ data }` with the id of the library on
 * the page, the values and the version the user saw; a first profile has no version. After the server stored the
 * profile the library is read again, and the call resolves when the answer is in the cache: with `saved` and that
 * library, or with `savedNotRead` when the read failed. A profile the server did not store rejects with one of the api
 * module's errors, which carries the problem code and the field errors when the server sent them, and nothing is read.
 * After an answer that says the session is lost, the call rejects once the session is known again. The call is not
 * retried.
 *
 * @returns The function.
 */
export const useSaveProfile = libraryCall(() => getSaveProfileMutationOptions<Error>());

/**
 * The call of the `addContact` operation, as a function whose argument is `{ data }` with the id of the library on the
 * page and the values. The new contact goes to the end of the list. It ends as {@link useSaveProfile} does.
 *
 * @returns The function.
 */
export const useAddContact = libraryCall(() => getAddContactMutationOptions<Error>());

/**
 * The call of the `editContact` operation, as a function whose argument is `{ contactId, data }` with the version the
 * user saw and every value: a label that is left out is removed. It ends as {@link useSaveProfile} does.
 *
 * @returns The function.
 */
export const useEditContact = libraryCall(() => getEditContactMutationOptions<Error>());

/**
 * Reads the library of the signed-in user aside: the answer goes to the caller alone, and the page keeps what it shows.
 * A form whose change was refused compares itself with the stored library this way before the page shows it. A read
 * that fails follows the same rules as every other query, the one for a lost session among them.
 *
 * @param queryClient - The query client of the app.
 * @returns The library as the server holds it now; a failed read rejects with one of the api module's errors.
 */
export const readLibraryAside = (queryClient: QueryClient): Promise<LibraryResponseDto> =>
  queryClient.query({
    queryKey: [...userDataKey, "library-aside"],
    queryFn: () => getLibrary(),
    staleTime: 0,
    gcTime: 0,
    retry: false,
  });

/**
 * Brings the page up to date after a change that got no answer: the server may have stored it all the same. The library
 * is read aside, so a read that fails takes nothing from the page. An answer that came too late is dropped: the page
 * was left, or it got a newer library meanwhile.
 *
 * @param queryClient - The query client of the app.
 * @returns A promise that settles when the page shows the library or keeps the one it has, and never rejects.
 */
export const showStoredLibrary = async (queryClient: QueryClient): Promise<void> => {
  const { queryKey } = libraryQueryOptions();
  const shownAt = () =>
    queryClient.getQueryCache().find({ queryKey, exact: true, type: "active" })?.state.dataUpdatedAt;
  const before = shownAt();
  if (before === undefined) {
    return;
  }
  const library = await readLibraryAside(queryClient).catch(() => undefined);
  if (library !== undefined && shownAt() === before) {
    queryClient.setQueryData(queryKey, library);
  }
};
