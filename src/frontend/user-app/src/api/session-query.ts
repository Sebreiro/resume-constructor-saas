import { queryOptions } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import type { SessionResponseDto } from "./generated/model/session-response-dto.zod";

export type { SessionResponseDto } from "./generated/model/session-response-dto.zod";
export { SessionState } from "./generated/model/session-state.zod";

/**
 * The query options of the session. Not built yet: the query asks nothing.
 *
 * @returns Options whose query function rejects.
 */
export const sessionQueryOptions = () =>
  queryOptions({
    queryKey: ["session-not-built"],
    queryFn: (): Promise<SessionResponseDto> => Promise.reject(new Error("The session query is not built yet.")),
  });

/**
 * Marks the session stale. Not built yet: it does nothing.
 *
 * @returns A settled promise.
 */
export const markSessionStale: (queryClient: QueryClient) => Promise<void> = () => Promise.resolve();

/**
 * Tells whether an error means that the session is lost. Not built yet: it says no.
 *
 * @returns `false`.
 */
export const isSessionLostError: (error: unknown) => boolean = () => false;
