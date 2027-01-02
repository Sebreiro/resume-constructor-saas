import { useMutation, useQueryClient } from "@tanstack/react-query";
import type { QueryClient, UseMutationOptions } from "@tanstack/react-query";
import { isSessionLostError, sessionQueryOptions } from "./session-query";
import { libraryQueryOptions } from "./library-query";
import type { LibraryResponseDto } from "./library-query";
import { sentOnce } from "./sent-once";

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
 * Reads the library of the page again, and waits for the answer. A read that still runs is ended first, because its
 * answer may be older than what was done before. Only a library that a page shows is read: after the page was left
 * nobody needs it, and the browser may be signed in to another account by then.
 *
 * Only an answer counts as a read. A read that failed or that was not sent is none, and neither is a library that left
 * the cache meanwhile, so the library from before the read is never taken for the one after it.
 *
 * @param queryClient - The query client that holds the library.
 * @returns The library that was read, or nothing without an answer and when no page shows a library.
 */
export const readPageLibrary = async (queryClient: QueryClient): Promise<LibraryResponseDto | undefined> => {
  const { queryKey } = libraryQueryOptions();
  const shown = { queryKey, exact: true, type: "active" } as const;
  const cache = queryClient.getQueryCache();
  const query = cache.find<LibraryResponseDto>(shown);
  const answersBefore = query?.state.dataUpdateCount;
  await queryClient.refetchQueries(shown);
  return query !== undefined &&
    query === cache.find(shown) &&
    query.state.status === "success" &&
    query.state.dataUpdateCount !== answersBefore
    ? query.state.data
    : undefined;
};

/**
 * Waits for the session answer that the app asks for after an error that says the session is lost, so a form keeps its
 * waiting look until it is known whether the page stays. After any other error there is nothing to wait for. A session
 * that was not asked again is not asked here, and a session request that fails ends the wait too.
 *
 * @param queryClient - The query client that holds the session answer.
 * @param error - The error of a request.
 * @returns A promise that settles with the session request and never rejects.
 */
export const sessionAnsweredAfter = async (queryClient: QueryClient, error: unknown): Promise<void> => {
  const options = sessionQueryOptions();
  if (isSessionLostError(error) && queryClient.isFetching({ queryKey: options.queryKey, exact: true }) > 0) {
    await queryClient.query(options).catch(() => undefined);
  }
};

/**
 * Builds the hook that sends a change of the library once and reads nothing after it.
 *
 * @typeParam Item - What the server answers to the change.
 * @typeParam Variables - The variables of the generated call.
 * @param options - Gives the generated mutation options of the operation.
 * @returns The hook. Its function resolves with the answer and rejects with one of the api module's errors; after an
 * answer that says the session is lost it rejects once the session is known again.
 */
export const sentCall =
  <Item, Variables>(options: () => UseMutationOptions<Item, Error, Variables>) =>
  () => {
    const queryClient = useQueryClient();
    const { mutateAsync } = useMutation({ ...options(), ...sentOnce });

    return (variables: Variables): Promise<Item> =>
      mutateAsync(variables).catch(async (error: unknown) => {
        await sessionAnsweredAfter(queryClient, error);
        throw error;
      });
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
export const libraryCall = <Item, Variables>(options: () => UseMutationOptions<Item, Error, Variables>) => {
  const useSend = sentCall(options);

  return () => {
    const queryClient = useQueryClient();
    const send = useSend();

    return async (variables: Variables): Promise<LibraryChange<Item>> => {
      const item = await send(variables);
      const library = await readPageLibrary(queryClient);
      return library === undefined ? { kind: "savedNotRead", item } : { kind: "saved", item, library };
    };
  };
};
