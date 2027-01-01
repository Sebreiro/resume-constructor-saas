import { TryAgainButton, useAskedMessage } from "@/shared/forms";
import type { AskedRequest } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { FormMessage } from "@/shared/ui";
import styles from "./library-screen.module.css";

/**
 * The props of {@link LibraryLoad}: what it knows of the requests of the page, and the "Try again" action.
 */
export interface LibraryLoadProps extends AskedRequest {
  /** Asks again for what failed. */
  readonly onTryAgain: () => void;

  /** Whether the failed read came after a change that was stored, which the text says then; not so when absent. */
  readonly isChangeSaved?: boolean;
}

/**
 * The page sends no field and has no text of its own for a problem code: every failure gets a shared request text.
 */
const libraryProblems = { fields: [], problemText: () => undefined };

/**
 * The load block of the library page, which stands under the sentence while no library is shown. It is one block for
 * everything the page waits for, so the text does not change between two waits. While something is asked it holds the
 * loading text. After a failure it holds the shared text of the request kind as an alert, the trace id line when
 * there is one, and "Try again"; while that runs the trace id line and the button stay in place, and the button waits
 * and keeps keyboard focus. When the library could not be read after a change that was stored, the text says both, so
 * nobody types the change again.
 *
 * @param props - What the block knows of the requests, and the "Try again" action.
 * @returns The block with the form message and, after a failure, the button.
 */
export const LibraryLoad = ({ onTryAgain, isChangeSaved = false, ...asked }: LibraryLoadProps) => {
  const { t } = useTranslation("library");
  const { problem, ...message } = useAskedMessage(asked, libraryProblems, t("load.loading"));
  const shown = problem && isChangeSaved ? { ...problem, text: t("load.savedNotShown") } : problem;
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
