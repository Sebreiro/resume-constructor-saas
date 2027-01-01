import type { AskedRequest } from "@/shared/forms";

/**
 * The props of {@link LibraryLoad}: what it knows of the requests of the page, and the "Try again" action.
 */
export interface LibraryLoadProps extends AskedRequest {
  /** Asks again for what failed. */
  readonly onTryAgain: () => void;
}

/**
 * The load block of the library page, still without its parts.
 *
 * @param props - What the block knows of the requests, and the "Try again" action.
 * @returns Nothing yet.
 */
export const LibraryLoad = ({ failure }: LibraryLoadProps) => (failure === undefined ? null : <div />);
