import { Link } from "@tanstack/react-router";
import { useId, useState } from "react";
import { useResumeChangeState } from "@/api";
import type { ResumeListItemResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { textLinkClassName } from "@/shared/ui";
import { OpenButton } from "./open-button";
import { ResumeDelete } from "./resume-delete";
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
 * The line at a resume whose last changes are not saved, from what the app holds of them after the page of the resume
 * was left: they may not be saved, or they were refused. It is an alert when it comes while the list is there. One that
 * was there at first is text like the rest of the row.
 */
const ChangesLine = ({ resumeId }: { readonly resumeId: string }) => {
  const { t } = useTranslation("resumes");
  const { phase } = useResumeChangeState(resumeId);
  const [first] = useState(phase);
  const [hasMoved, setHasMoved] = useState(false);

  if (!hasMoved && phase !== first) {
    setHasMoved(true);
  }
  if (phase !== "failed" && phase !== "refused") {
    return null;
  }
  return (
    <p className={styles["changes"]} role={hasMoved ? "alert" : undefined}>
      {t(phase === "failed" ? "list.unsaved" : "list.dropped")}
    </p>
  );
};

/**
 * One resume of the list: its name, which is the link to its page and the one way in, the moment it was made, and its
 * buttons. The form for another name takes the place of all of them, and the question before a delete stands under
 * them.
 *
 * @param props - The page and the resume.
 * @returns The entry of the list.
 */
export const ResumeRow = ({ page, resume }: ResumeRowProps) => {
  const { id, name, createdAt } = resume;
  const { t } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");
  const momentOf = useResumeMoment();
  const nameId = useId();
  const momentId = useId();
  const { part } = page.openPart;
  const look = { page, resume: { nameId, momentId }, variant: "outlined", size: "compact" } as const;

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
          <ChangesLine resumeId={id} />
        </div>
        <div className={styles["actions"]}>
          <OpenButton {...look} place={{ spot: "edit", id }}>
            {t("list.rename")}
          </OpenButton>
          <OpenButton {...look} place={{ spot: "delete", id }}>
            {libraryText("action.delete")}
          </OpenButton>
        </div>
      </div>
      {part?.spot === "delete" && part.id === id ? <ResumeDelete page={page} resume={resume} /> : null}
    </li>
  );
};
