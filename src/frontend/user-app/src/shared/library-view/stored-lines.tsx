import type { ReactNode } from "react";
import type { TextRunResponseDto } from "@/api";
import { FormattedText } from "@/shared/formatted-text";
import { useDateTexts } from "./date-texts";
import { toTextRuns } from "./text-runs";
import styles from "./stored-lines.module.css";

/**
 * Two dates as an answer of the server carries them and as a request does. A missing one is left out or null.
 */
export interface StoredDates {
  /** The written form of the start. */
  readonly start?: string | null | undefined;

  /** The written form of the end. */
  readonly end?: string | null | undefined;
}

/**
 * The dates and the text of a stored item. Each may be missing: then it is left out or null.
 */
export interface StoredDatedText extends StoredDates {
  /** The runs of the text. */
  readonly runs?: readonly TextRunResponseDto[] | null | undefined;
}

/**
 * The props of {@link DatedTextLines}.
 */
export interface DatedTextLinesProps {
  /** The stored item. */
  readonly item: StoredDatedText;

  /** The lines of the item between its dates and its text; none when absent. */
  readonly children?: ReactNode;
}

/**
 * The dates and the text of a stored item as they are read, each only when it is given: the line of the dates, the
 * lines the kind puts between them, and the text.
 *
 * @param props - The item and its other lines.
 * @returns The lines.
 */
export const DatedTextLines = ({ item: { start, end, runs }, children }: DatedTextLinesProps) => {
  const { rangeText } = useDateTexts();
  const range = rangeText(start, end);

  return (
    <>
      {range === undefined ? null : <p className={styles["storedLine"]}>{range}</p>}
      {children}
      {runs == null || runs.length === 0 ? null : (
        <div className={styles["storedText"]}>
          <FormattedText runs={toTextRuns(runs)} />
        </div>
      )}
    </>
  );
};
