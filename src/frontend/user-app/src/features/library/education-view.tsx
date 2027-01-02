import type { EducationResponseDto } from "@/api";
import { EducationDetails } from "@/shared/library-view";
import styles from "./item-text.module.css";

/**
 * The props of a part that shows a stored education entry.
 */
interface StoredEducationProps {
  /** The stored entry. */
  readonly education: EducationResponseDto;
}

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
