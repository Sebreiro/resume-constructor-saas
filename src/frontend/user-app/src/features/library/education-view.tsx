import type { EducationResponseDto } from "@/api";
import { DatedTextLines } from "@/shared/library-view";
import styles from "./item-text.module.css";

/**
 * The props of a part that shows a stored education entry.
 */
interface StoredEducationProps {
  /** The stored entry. */
  readonly education: EducationResponseDto;
}

/**
 * What stands under the qualification of an education entry: the institution, then the dates, the location and the
 * details, each only when it is given.
 *
 * @param props - The entry.
 * @returns The lines.
 */
export const EducationDetails = ({ education }: StoredEducationProps) => (
  <>
    <p className={styles["line"]} dir="auto">
      {education.institution}
    </p>
    <DatedTextLines item={education}>
      {education.location ? (
        <p className={styles["location"]} dir="auto">
          {education.location}
        </p>
      ) : null}
    </DatedTextLines>
  </>
);

/**
 * A stored education entry as its whole text, for a place where its qualification is no heading.
 *
 * @param props - The entry.
 * @returns The qualification and the lines under it.
 */
export const EducationText = ({ education }: StoredEducationProps) => (
  <div>
    <p className={styles["name"]} dir="auto">
      {education.qualification}
    </p>
    <EducationDetails education={education} />
  </div>
);
