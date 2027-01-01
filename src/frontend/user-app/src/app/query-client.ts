import { MutationCache, QueryCache, QueryClient, hashKey } from "@tanstack/react-query";
import { isSessionLostError, markSessionStale, sessionQueryOptions } from "@/api";
import { userDataRule } from "./user-data-rule";

/**
 * The hash of the key of the session query, by which the query cache knows an error of the session query itself.
 */
const sessionQueryHash = hashKey(sessionQueryOptions().queryKey);

/**
 * Marks the session answer stale when an error of a request means that the server no longer knows the session: a
 * 401 with no problem code the app knows, or the code "not signed in". The app then asks the session again, and the
 * last answer stays until the new one arrives. Every other error, such as a 401 with the code of a wrong address or
 * password, a 403, a 500 or a network error, leaves the session as it is. The function does not wait for the new
 * answer, so the request that failed reports its error at once.
 *
 * @param error - What the request rejected with.
 */
const markLostSession = (error: unknown): void => {
  if (isSessionLostError(error)) {
    void markSessionStale(queryClient);
  }
};

/**
 * The app's one TanStack Query client. Queries do not retry, because the api module's ky transport already retries
 * the requests that are safe to repeat; a second retry layer would multiply the attempts. No request is repeated
 * because of a 401 either.
 *
 * The query cache and the mutation cache hold the 401 rule: every query and every call that fails with a lost
 * session marks the session answer stale, so the header and the guards follow the new answer. An error of the
 * session query itself is left out, so the rule can never ask the session in a loop.
 *
 * The rule of `user-data-rule.ts` follows the session answer of this client for as long as the app runs: it drops every
 * answer with data of a user when the account of the session changes.
 */
export const queryClient: QueryClient = new QueryClient({
  queryCache: new QueryCache({
    onError: (error, query) => {
      if (query.queryHash !== sessionQueryHash) {
        markLostSession(error);
      }
    },
  }),
  mutationCache: new MutationCache({ onError: markLostSession }),
  defaultOptions: {
    queries: {
      retry: false,
    },
  },
});

userDataRule(queryClient);
