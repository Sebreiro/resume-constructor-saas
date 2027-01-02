import type { ResumesResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { AnnouncementRegion, LoadBlock, useAnnouncement, useLeavingGuard } from "@/shared/page-parts";
import type { Announcement } from "@/shared/page-parts";
import { PageTitle } from "@/shared/ui";
import { ResumeList } from "./resume-list";
import type { ResumeListProps } from "./resume-list";
import { useResumesPage } from "./resumes-page";
import type { ResumesPage } from "./resumes-page";
import styles from "./resumes-screen.module.css";
import { useResumesLoad } from "./use-resumes-load";

/**
 * Every press of a button can end with a text, so each one empties the region first.
 */
const isOnButton = (target: Element) => target.closest("button") !== null;

interface LoadedListProps
  extends Pick<ResumeListProps, "isLibraryEmpty">, Pick<ResumesPage, "onSavedNotRead">, Pick<Announcement, "announce"> {
  readonly list: ResumesResponseDto;
}

/**
 * The list once it is there. What is open on the page is kept here, so it leaves with the list.
 */
const LoadedList = ({ list, isLibraryEmpty, ...answers }: LoadedListProps) => {
  const page = useResumesPage(list, answers);
  useLeavingGuard(page.openPart);

  return <ResumeList page={page} isLibraryEmpty={isLibraryEmpty} />;
};

/**
 * The page of the resumes at `/resumes`: its title, a sentence that says what a resume is, and under them the list of
 * the signed-in user with the form for a new one. The title and the sentence are there at once. Until the list is
 * there, and after a load that failed, {@link LoadBlock} stands in its place, so a page without a resume always means
 * that there is none.
 *
 * The list is keyed by the id of the library, so the one of another account never gets what the last one held.
 *
 * @returns The section with the title, the sentence, and the list or the load block.
 */
export const ResumesScreen = () => {
  const { t } = useTranslation("resumes");
  const { list, isLibraryEmpty, load, onSavedNotRead } = useResumesLoad();
  const { announceRef, announce } = useAnnouncement();

  return (
    <section>
      <PageTitle>{t("list.title")}</PageTitle>
      <AnnouncementRegion announceRef={announceRef} emptiesOn={isOnButton} />
      <p className={styles["sentence"]}>{t("list.sentence")}</p>
      {list === undefined ? null : (
        <LoadedList
          key={list.libraryId}
          list={list}
          isLibraryEmpty={isLibraryEmpty}
          announce={announce}
          onSavedNotRead={onSavedNotRead}
        />
      )}
      {list !== undefined || load === undefined ? null : (
        <LoadBlock {...load} loadingText={t("list.loading")} savedText={t("list.savedNotShown")} />
      )}
    </section>
  );
};
