import type { QueryClient } from "@tanstack/react-query";

/**
 * The first part of the key of every query whose answer holds data of the signed-in user. A query of a user's data
 * puts it before its own name, so {@link dropUserData} finds every such answer by this one prefix. A query without it
 * holds nothing of a signed-in user, or is the session answer itself.
 */
export const userDataKey = ["user-data"] as const;

/**
 * Drops every answer with data of a user from the cache: each query whose key starts with {@link userDataKey}. A
 * request that still runs is cancelled first, so its late answer is stored nowhere. Removing a query also cancels its
 * request in the present version of TanStack Query; the explicit cancel does not rely on that. The queries are
 * removed and not only marked stale, because a stale answer stays on the page until the next one is there. Nothing is
 * asked again: the next reader of a query asks by itself.
 *
 * A part that is on the page keeps the answer it has until it is drawn again, so the caller also has to put a new
 * page in the place of an open one.
 *
 * @param queryClient - The query client that holds the answers.
 */
export const dropUserData = (queryClient: QueryClient): void => {
  void queryClient.cancelQueries({ queryKey: userDataKey });
  queryClient.removeQueries({ queryKey: userDataKey });
};
