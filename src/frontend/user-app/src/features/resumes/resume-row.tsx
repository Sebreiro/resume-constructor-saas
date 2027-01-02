import { Link } from "@tanstack/react-router";
import type { ResumeListItemResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { textLinkClassName } from "@/shared/ui";
import { useResumeMoment } from "./resume-moment";
import styles from "./resumes-screen.module.css";

/**
 * The props of {@link ResumeRow}.
 */
export interface ResumeRowProps {
  /** The resume, as the list holds it. */
  readonly resume: ResumeListItemResponseDto;
}

/**
 * One resume of the list: its name, which is the link to its page and the one way in, and the moment it was made.
 *
 * @param props - The resume.
 * @returns The entry of the list.
 */
export const ResumeRow = ({ resume: { id, name, createdAt } }: ResumeRowProps) => {
  const { t } = useTranslation("resumes");
  const momentOf = useResumeMoment();

  return (
    <li className={styles["item"]}>
      <div className={styles["row"]}>
        <div className={styles["text"]}>
          <p className={styles["name"]} dir="auto">
            <Link to="/resumes/$resumeId" params={{ resumeId: id }} className={textLinkClassName()}>
              {name}
            </Link>
          </p>
          <p className={styles["moment"]}>{t("list.made", { date: momentOf(createdAt) })}</p>
        </div>
      </div>
    </li>
  );
};
