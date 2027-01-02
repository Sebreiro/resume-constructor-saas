import type { QueryClient } from "@tanstack/react-query";

/**
 * The first part of the key of every query whose answer holds data of the signed-in user. A query of a user's data
 * puts it before its own name, so {@link dropUserData} finds every such answer by this one prefix. A query without it
 * holds nothing of a signed-in user, or is the session answer itself.
 */
export const userDataKey = ["user-data"] as const;

/**
 * What the api module keeps about the drops of one query client.
 */
interface Drops {
  /** How many there were. */
  count: number;

  /** What a drop ends besides the queries. */
  readonly parts: (() => void)[];
}

const allDrops = new WeakMap<QueryClient, Drops>();

const dropsOf = (queryClient: QueryClient): Drops => {
  const drops = allDrops.get(queryClient) ?? { count: 0, parts: [] };
  allDrops.set(queryClient, drops);
  return drops;
};

/**
 * Lets {@link dropUserData} end something that is no query too, such as the queue of the changes of the resumes, whose
 * `dropAll` comes in here. It is told for as long as the query client lives.
 *
 * @param queryClient - The query client the part belongs to.
 * @param drop - Ends what the part holds of the user.
 */
export const dropWithUserData = (queryClient: QueryClient, drop: () => void): void => {
  dropsOf(queryClient).parts.push(drop);
};

/**
 * Remembers whose data a request belongs to. The cancel of {@link dropUserData} reaches reads only. The answer of a
 * call that changes something still comes, and then another user may be signed in. So whoever stores such an answer
 * calls this function before the request is sent, and asks the function it gives before anything is stored, read or
 * said.
 *
 * @param queryClient - The query client of the app.
 * @returns A function that tells whether the data of the user was dropped since.
 */
export const watchUserData = (queryClient: QueryClient): (() => boolean) => {
  const drops = dropsOf(queryClient);
  const before = drops.count;
  return () => drops.count !== before;
};

/**
 * Drops every answer with data of a user from the cache: each query whose key starts with {@link userDataKey}. A
 * request that still runs is cancelled first, so its late answer is stored nowhere. Removing a query also cancels its
 * request in the present version of TanStack Query; the explicit cancel does not rely on that. The queries are
 * removed and not only marked stale, because a stale answer stays on the page until the next one is there. Nothing is
 * asked again: the next reader of a query asks by itself.
 *
 * Every part that {@link dropWithUserData} named is ended too, so no change of this user is sent any more, and the
 * answer of a call that still runs is stored nowhere, see {@link watchUserData}.
 *
 * A part that is on the page keeps the answer it has until it is drawn again, so the caller also has to put a new
 * page in the place of an open one.
 *
 * @param queryClient - The query client that holds the answers.
 */
export const dropUserData = (queryClient: QueryClient): void => {
  const drops = dropsOf(queryClient);
  drops.count += 1;
  void queryClient.cancelQueries({ queryKey: userDataKey });
  queryClient.removeQueries({ queryKey: userDataKey });
  drops.parts.forEach((drop) => {
    drop();
  });
};
