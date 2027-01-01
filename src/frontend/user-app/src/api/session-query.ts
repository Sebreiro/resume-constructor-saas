import { queryOptions } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { ApiHttpError } from "./errors";
import { getGetSessionQueryKey, getGetSessionQueryOptions } from "./generated/endpoints/account/account";
import type { SessionResponseDto } from "./generated/model/session-response-dto.zod";

export type { SessionResponseDto } from "./generated/model/session-response-dto.zod";
export { SessionState } from "./generated/model/session-state.zod";

/**
 * The query options for the `getSession` operation, for `useQuery(sessionQueryOptions())`. It is the app's one query
 * for who is signed in: the header and the guards read the same answer. The query function sends the request through
 * the api module's mutator, so the data is the validated session answer, with the state `SignedIn` or `SignedOut`
 * and, for a signed-in user, the address and the language of the account; a signed-out answer may hold the state
 * alone. The error is one of the api module's errors. The session is asked once: the refetch on window focus and the
 * refetch on reconnect are off, and the answer never goes stale by time. It is asked again only after
 * {@link markSessionStale}, after an account call that changes the session, and when the browser shows a page it
 * kept, where the app shell asks every query again.
 *
 * @returns The query key, the query function, the defaults of the generated client, the two refetch settings and
 * the stale time without end.
 */
export const sessionQueryOptions = () =>
  queryOptions({
    ...getGetSessionQueryOptions<SessionResponseDto, Error>(),
    queryKey: getGetSessionQueryKey(),
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    staleTime: Infinity,
  });

/**
 * Marks the session answer stale, for a caller that saw an error {@link isSessionLostError} accepts. The last answer
 * stays in the cache while the session is asked again, so a screen that shows it keeps what it shows. When a screen
 * reads the session, the new request starts at once; when none does, the next reader starts it.
 *
 * @param queryClient - The query client that holds the session answer.
 * @returns A promise that settles when the new request has ended, or at once when no screen reads the session. It
 * does not reject when that request fails: the failure is the error of the session query.
 */
export const markSessionStale = (queryClient: QueryClient): Promise<void> =>
  queryClient.invalidateQueries({ queryKey: getGetSessionQueryKey(), exact: true });

/**
 * Tells whether an error of a request means that the server no longer knows the session, so the cached session
 * answer cannot be trusted. That is an {@link ApiHttpError} with the status 401 and no problem code the app knows,
 * or with the code `NotSignedIn`. A 401 with another known code, such as `InvalidCredentials` of a refused sign-in,
 * says nothing about the session, and neither does any other status or any error that is no HTTP error.
 *
 * @param error - The rejection of a request, of any type.
 * @returns `true` when the session is lost.
 */
export const isSessionLostError = (error: unknown): boolean =>
  error instanceof ApiHttpError && (error.code === "NotSignedIn" || (error.status === 401 && error.code === undefined));
