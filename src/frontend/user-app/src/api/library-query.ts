import { queryOptions } from "@tanstack/react-query";
import { getLibrary } from "./generated/endpoints/library/library";
import { userDataKey } from "./user-data";

export type { LibraryResponseDto } from "./generated/model/library-response-dto.zod";

/**
 * The query options for the `getLibrary` operation, for `useQuery(libraryQueryOptions())`: the whole library of the
 * signed-in user in one answer, with the profile and the list of each other section. The query function sends the
 * request through the api module's mutator, so the data is the validated answer and the error is one of the api
 * module's errors. A visitor has no library, so the page asks only when the session answer says signed in.
 *
 * The library is asked each time its page opens. The answer is dropped as soon as no part of the page reads it, so an
 * answer of an earlier visit is never shown, and it is stale at once. The query never asks again by itself while
 * the page is open: not on window focus, not on reconnect and not after a failure. The query function does not hand
 * the query's abort signal to the request, so a page the development build mounts twice sends one request and its
 * second mount reads the answer of the first. The key starts with {@link userDataKey}, so the answer leaves the
 * cache with its account.
 *
 * Every answer is a new object, also one that says the same as the last one, so the page can tell that it was read.
 *
 * @returns The query key, the query function, no time as fresh data, no time in the cache after the last reader, the
 * two refetch settings, no retry and no sharing of equal parts between two answers.
 */
export const libraryQueryOptions = () =>
  queryOptions({
    queryKey: [...userDataKey, "library"] as const,
    queryFn: () => getLibrary(),
    staleTime: 0,
    gcTime: 0,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    retry: false,
    structuralSharing: false,
  });
