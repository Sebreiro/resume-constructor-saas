import { useId } from "react";
import { useTranslation } from "@/shared/i18n";
import type { ResolvedResume } from "@/shared/resume";
import { ResumeContent } from "./resume-content";
import styles from "./content-area.module.css";

/**
 * The props of {@link ContentArea}.
 */
export interface ContentAreaProps {
  /** What the resume shows. */
  readonly resume: ResolvedResume;
}

/**
 * The region "Content" of the composer: its heading, and a card with what the resume shows. It gets that one value and
 * knows nothing of the choices, of a request or of the page around it, so another view of the same value can stand in
 * its card or beside it. Its id is the address of the link that leads to it, and its heading takes focus from code.
 *
 * @param props - What the resume shows.
 * @returns The region.
 */
export const ContentArea = ({ resume }: ContentAreaProps) => {
  const { t } = useTranslation("resumes");
  const headingId = useId();

  return (
    <section id="content" className={styles["region"]} aria-labelledby={headingId}>
      <h2 id={headingId} className={styles["heading"]} tabIndex={-1}>
        {t("content.heading")}
      </h2>
      <div className={styles["card"]}>
        <ResumeContent resume={resume} />
      </div>
    </section>
  );
};
