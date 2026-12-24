import { useEffect, useRef, useState } from "react";
import { toRequestDisplayState } from "@/api";

/**
 * The state of a query that {@link useAbortReask} reads: its status and error, whether it is fetching, and its
 * `refetch`, as `useQuery` returns them.
 */
export interface ReaskableQuery {
  /** The query's status. */
  readonly status: "pending" | "error" | "success";

  /** The query's error, or `null` when it has none. */
  readonly error: unknown;

  /** Whether a request of the query is running. */
  readonly isFetching: boolean;

  /** Asks again and resolves with the query's status and error after that request. */
  readonly refetch: () => Promise<{ readonly status: "pending" | "error" | "success"; readonly error: unknown }>;
}

/**
 * What {@link useAbortReask} gives a screen.
 */
export interface AbortReask {
  /** `true` once the one automatic re-ask after an abort was aborted too, so the screen shows the failed state. */
  readonly gaveUp: boolean;

  /** Asks again for the user ("Try again"); a request it starts that is aborted gets one re-ask again. */
  readonly tryAgain: () => void;
}

const isAborted = ({ status, error }: Pick<ReaskableQuery, "status" | "error">): boolean =>
  status === "error" && toRequestDisplayState(error).kind === "none";

/**
 * Asks again once after an aborted request, as the UI-SPEC's App Foundation Contract row "Abort" says: an abort is
 * never shown as an error (D-22), so while the query holds an abort the screen shows its loading line and this hook
 * repeats the request once. When that request is aborted too, `gaveUp` turns `true` and the screen shows the failed
 * state with "Try again", so repeated aborts cannot ask again forever.
 *
 * @param query - The query's status, error, fetching flag and `refetch`.
 * @returns Whether the re-ask was aborted too, and the "Try again" action.
 */
export const useAbortReask = (query: ReaskableQuery): AbortReask => {
  const { isFetching, refetch } = query;
  const aborted = isAborted(query);
  const reaskedRef = useRef(false);
  const [gaveUp, setGaveUp] = useState(false);

  useEffect(() => {
    if (!aborted || isFetching || reaskedRef.current) {
      return;
    }
    reaskedRef.current = true;
    void refetch().then((result) => {
      const abortedAgain = isAborted(result);
      reaskedRef.current = abortedAgain;
      setGaveUp(abortedAgain);
    });
  }, [aborted, isFetching, refetch]);

  const tryAgain = () => {
    reaskedRef.current = false;
    setGaveUp(false);
    void refetch();
  };

  return { gaveUp, tryAgain };
};
