import { queryOptions } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { getSignInMethods } from "./generated/endpoints/account/account";
import { userDataKey } from "./user-data";

export type { SignInMethodsResponseDto } from "./generated/model/sign-in-methods-response-dto.zod";

/**
 * The query options for the `getSignInMethods` operation, for `useQuery(signInMethodsQueryOptions())`. The section
 * "Ways to sign in" of the account page asks with it which ways the signed-in account has: a password, a connected
 * Google account, or both. The query function sends the request through the api module's mutator, so the data is
 * the validated answer with its two flags, and the error is one of the api module's errors.
 *
 * The query never asks again by itself. The refetch on window focus and the refetch on reconnect are off, the
 * answer never goes stale by time, and a request that failed is not repeated by the query: the section shows the
 * failure with "Try again". The ways in are asked again only by {@link askSignInMethodsAgain}, after a change of a
 * way in, and by the app shell when the browser shows a page it kept. The query function does not hand the query's
 * abort signal to the request, so a part the development build mounts twice sends one request and its second mount
 * reads the answer of the first. The answer is dropped as soon as no part of the page reads it, so a later open of
 * the account page asks again and never shows the ways in of an earlier account. The key starts with
 * {@link userDataKey}, so the answer also leaves the cache when the account of the session changes.
 *
 * @returns The query key, the query function, the stale time without end, the two refetch settings, no time in the
 * cache after the last reader and no retry.
 */
export const signInMethodsQueryOptions = () =>
  queryOptions({
    queryKey: [...userDataKey, "sign-in-methods"] as const,
    queryFn: () => getSignInMethods(),
    staleTime: Infinity,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    gcTime: 0,
    retry: false,
  });

/**
 * Asks the ways in again and waits for the answer, for the caller that changed a way in or was refused a change. A
 * ways-in request that still runs is ended first, because its answer may be older than the change. The cached
 * answer is marked stale before the new request, so a reader sees the failure when the request fails, while the
 * answer of before the change stays in the cache: a caller that shows the ways in must then show the failure in
 * their place.
 *
 * @param queryClient - The query client that holds the answer.
 * @returns A promise that settles when the new answer is in the cache, and rejects with the error of the request
 * when that request failed.
 */
export const askSignInMethodsAgain = async (queryClient: QueryClient): Promise<void> => {
  const options = signInMethodsQueryOptions();
  const theOneQuery = { queryKey: options.queryKey, exact: true } as const;
  await queryClient.cancelQueries(theOneQuery);
  await queryClient.invalidateQueries({ ...theOneQuery, refetchType: "none" });
  await queryClient.query(options);
};
