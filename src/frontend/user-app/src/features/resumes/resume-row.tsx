import { Link } from "@tanstack/react-router";
import { useId } from "react";
import type { ResumeListItemResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { textLinkClassName } from "@/shared/ui";
import { OpenButton } from "./open-button";
import { useResumeMoment } from "./resume-moment";
import { ResumeNameForm } from "./resume-name-form";
import type { ResumesPage } from "./resumes-page";
import styles from "./resumes-screen.module.css";
import { useRename } from "./use-rename";

/**
 * The props of {@link ResumeRow}.
 */
export interface ResumeRowProps {
  /** The page. */
  readonly page: ResumesPage;

  /** The resume, as the list holds it. */
  readonly resume: ResumeListItemResponseDto;
}

/**
 * The form for the name of a stored resume, in the place of its row.
 */
const RenameForm = ({ page, resume }: ResumeRowProps) => {
  const { t } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");
  const rename = useRename(page, resume);

  return (
    <ResumeNameForm
      page={page}
      title={t("list.renameTitle")}
      submitText={libraryText("action.save")}
      stored={resume}
      typedOn={page.openPart.part?.typedOn}
      {...rename}
    />
  );
};

/**
 * One resume of the list: its name, which is the link to its page and the one way in, the moment it was made, and its
 * buttons. The form for another name takes the place of all of them.
 *
 * @param props - The page and the resume.
 * @returns The entry of the list.
 */
export const ResumeRow = ({ page, resume }: ResumeRowProps) => {
  const { id, name, createdAt } = resume;
  const { t } = useTranslation("resumes");
  const momentOf = useResumeMoment();
  const nameId = useId();
  const momentId = useId();
  const { part } = page.openPart;

  if (part?.spot === "edit" && part.id === id) {
    return (
      <li className={styles["item"]}>
        <RenameForm page={page} resume={resume} />
      </li>
    );
  }
  return (
    <li className={styles["item"]}>
      <div className={styles["row"]}>
        <div className={styles["text"]}>
          <p className={styles["name"]} dir="auto">
            <Link id={nameId} to="/resumes/$resumeId" params={{ resumeId: id }} className={textLinkClassName()}>
              {name}
            </Link>
          </p>
          <p id={momentId} className={styles["moment"]}>
            {t("list.made", { date: momentOf(createdAt) })}
          </p>
        </div>
        <div className={styles["actions"]}>
          <OpenButton
            page={page}
            place={{ spot: "edit", id }}
            resume={{ nameId, momentId }}
            variant="outlined"
            size="compact"
          >
            {t("list.rename")}
          </OpenButton>
        </div>
      </div>
    </li>
  );
};
