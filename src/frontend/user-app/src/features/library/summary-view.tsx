import type { TextRunResponseDto } from "@/api";
import { FormattedText } from "@/shared/formatted-text";
import { toTextRuns } from "@/shared/library-view";
import cardStyles from "./item-card.module.css";
import styles from "./library-fields.module.css";

/**
 * The props of {@link SummaryText}.
 */
export interface SummaryTextProps {
  /** The label of the user; a summary without one leaves it out or has null. */
  readonly label?: string | null | undefined;

  /** The runs of the stored text. */
  readonly runs: readonly TextRunResponseDto[];
}

/**
 * A summary as it is read: its label in small words when it has one, and under it the whole text with its bold words
 * and links.
 *
 * @param props - The label and the runs of the text.
 * @returns The lines.
 */
export const SummaryText = ({ label, runs }: SummaryTextProps) => {
  const text = <FormattedText runs={toTextRuns(runs)} />;

  return label == null ? (
    text
  ) : (
    <div>
      <p className={cardStyles["label"]} dir="auto">
        {label}
      </p>
      <div className={styles["storedLine"]}>{text}</div>
    </div>
  );
};
