import { queryOptions } from "@tanstack/react-query";
import { getGetGooglePendingSignUpQueryKey, getGooglePendingSignUp } from "./generated/endpoints/account/account";

export type { GooglePendingSignUpResponseDto } from "./generated/model/google-pending-sign-up-response-dto.zod";

/**
 * The query options for the `getGooglePendingSignUp` operation, for
 * `useQuery(googlePendingSignUpQueryOptions())`. The consent page of a Google sign-up asks with it whose sign-up
 * waits in this browser: the server reads that from its own cookie, so the request carries nothing. The query
 * function sends the request through the api module's mutator, so the data is the validated answer, with the state
 * `Pending` and the address that came from Google, or the state `None`, which may come alone. The error is one of
 * the api module's errors.
 *
 * The page asks once. The refetch on window focus and the refetch on reconnect are off, the answer never goes stale
 * by time, and a request that failed is not repeated by the query: the page shows the failure with "Try again". The
 * query function does not hand the query's abort signal to the request. A query that did would end its request
 * when its reader leaves, so a part the development build mounts twice would ask twice; this one keeps the one
 * request, and the second mount reads its answer. The answer is dropped as soon as no part of the page reads it,
 * so a later open of the page asks again and never shows the address of an earlier sign-up.
 *
 * @returns The query key, the query function, the two refetch settings, no retry, the stale time without end and
 * no time in the cache after the last reader.
 */
export const googlePendingSignUpQueryOptions = () =>
  queryOptions({
    queryKey: getGetGooglePendingSignUpQueryKey(),
    queryFn: () => getGooglePendingSignUp(),
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    retry: false,
    staleTime: Infinity,
    gcTime: 0,
  });
