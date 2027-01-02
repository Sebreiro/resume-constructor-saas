import { TryAgainButton, useAskedMessage } from "@/shared/forms";
import type { AskedRequest } from "@/shared/forms";
import { FormMessage } from "@/shared/ui";
import styles from "./load-block.module.css";

/**
 * What the load block knows of the requests of its page, and the "Try again" action: see `usePageLoad`.
 */
export interface PageLoading extends AskedRequest {
  /** Asks again for what failed. */
  readonly onTryAgain: () => void;

  /** Whether the failed read came after a change that was stored, which the text says then; not so when absent. */
  readonly isChangeSaved?: boolean;
}

/**
 * The props of {@link LoadBlock}: what it knows of the requests, and the texts of its page in the active language.
 */
export interface LoadBlockProps extends PageLoading {
  /** The text while something is asked. */
  readonly loadingText: string;

  /**
   * The text after a change that was stored and could not be read again. A page that stores nothing leaves it out, and
   * then the failure has the text of its kind.
   */
  readonly savedText?: string;
}

/**
 * The page sends no field and has no text of its own for a problem code: every failure gets a shared request text.
 */
const loadProblems = { fields: [], problemText: () => undefined };

/**
 * The load block of a page, which stands in the place of what the page shows until that is there. It is one block for
 * everything the page waits for, so the text does not change between two waits. While something is asked it holds the
 * loading text. After a failure it holds the shared text of the request kind as an alert, the trace id line when
 * there is one, and "Try again"; while that runs the trace id line and the button stay in place, and the button waits
 * and keeps keyboard focus. When the page could not be read after a change that was stored, the text says both, so
 * nobody types the change again.
 *
 * @param props - What the block knows of the requests, the "Try again" action and the texts of the page.
 * @returns The block with the form message and, after a failure, the button.
 */
export const LoadBlock = ({ onTryAgain, isChangeSaved = false, loadingText, savedText, ...asked }: LoadBlockProps) => {
  const { problem, ...message } = useAskedMessage(asked, loadProblems, loadingText);
  const shown = problem && isChangeSaved && savedText !== undefined ? { ...problem, text: savedText } : problem;
  const { failure, isAsking } = asked;

  return (
    <div className={styles["load"]} aria-busy={isAsking}>
      <FormMessage {...message} problem={shown} />
      {failure !== undefined && (
        <TryAgainButton className={styles["retry"]} isWaiting={isAsking} onPress={onTryAgain} />
      )}
    </div>
  );
};
