import { useId } from "react";
import type { ReactNode } from "react";
import { useTranslation } from "@/shared/i18n";
import { Button } from "@/shared/ui";
import styles from "./conflict-block.module.css";

/**
 * The choice a form offers after its item was changed elsewhere: the stored item and what the two buttons do.
 */
export interface ConflictChoice {
  /** The stored item as its normal text, without its actions. */
  readonly saved: ReactNode;

  /** Answers "Use the saved text". */
  readonly onUseSaved: () => void;

  /** Answers "Save mine over it". */
  readonly onSaveMine: () => void;
}

/**
 * The props of {@link ConflictBlock}.
 */
export interface ConflictBlockProps {
  /** The stored item and the two answers. */
  readonly choice: ConflictChoice;

  /** Whether a request of the form runs, so both buttons wait and keep keyboard focus. */
  readonly isWaiting: boolean;
}

/**
 * The block under the message of a form whose item was changed in another tab or on another device: the line "Saved
 * now", the item as it is stored, and the two buttons that pick which text stays. The typed text is in the fields above
 * it, so the user sees both before the choice. The app never picks by itself.
 *
 * @param props - The choice, and whether the form waits.
 * @returns The block, a group named by its line.
 */
export const ConflictBlock = ({ choice: { saved, onUseSaved, onSaveMine }, isWaiting }: ConflictBlockProps) => {
  const { t } = useTranslation("library");
  const labelId = useId();

  return (
    <div className={styles["block"]} role="group" aria-labelledby={labelId}>
      <p id={labelId} className={styles["label"]}>
        {t("conflict.savedNow")}
      </p>
      {saved}
      <div className={styles["buttons"]}>
        <Button variant="tonal" aria-disabled={isWaiting} onClick={onUseSaved}>
          {t("conflict.useSaved")}
        </Button>
        <Button variant="tonal" aria-disabled={isWaiting} onClick={onSaveMine}>
          {t("conflict.saveMine")}
        </Button>
      </div>
    </div>
  );
};
