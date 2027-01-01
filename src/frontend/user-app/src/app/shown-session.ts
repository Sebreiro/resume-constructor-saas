import { useQuery, useQueryClient } from "@tanstack/react-query";
import { lastSessionOf, sessionQueryOptions } from "@/api";
import type { SessionResponseDto } from "@/api";

/**
 * What {@link useShownSession} gives.
 */
export interface ShownSession {
  /** The session answer, or the last one while a page asks for a new one; nothing before the first answer. */
  readonly session: SessionResponseDto | undefined;

  /** Whether the last session request failed. */
  readonly isError: boolean;
}

/**
 * Reads the session for the header, which stays while the pages change. A page that needs a session takes the answer
 * away when it opens and asks anew. The header does not follow that: it keeps the items of the last answer until the
 * new one is there, also when the request fails. It shows no data of an account, so it can show nothing under a wrong
 * name.
 *
 * @returns The session of the header, and whether the last request failed.
 */
export const useShownSession = (): ShownSession => {
  const queryClient = useQueryClient();
  const { data, isError } = useQuery(sessionQueryOptions());

  return { session: data ?? lastSessionOf(queryClient), isError };
};
