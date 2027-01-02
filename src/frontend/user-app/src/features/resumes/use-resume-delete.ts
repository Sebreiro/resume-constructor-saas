import { useQueryClient } from "@tanstack/react-query";
import { toRequestDisplayState, useDeleteResume } from "@/api";
import type { ResumeListItemResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { useFormRequest } from "@/shared/forms";
import type { FormRequest } from "@/shared/forms";
import { readStoredResumes } from "./use-resumes-load";
import { problemCodeOf, useResumeTexts } from "./resume-problems";
import type { ResumesPage } from "./resumes-page";

/**
 * What {@link useResumeDelete} gives the question.
 */
export interface ResumeDeletion extends Pick<FormRequest<never, never>, "message" | "isSending"> {
  /** Deletes the resume. While a request of the page runs it does nothing. */
  readonly onDelete: () => void;
}

/**
 * Gives the function that sends the deletion and finds out what a refusal means. It resolves with whether the resume is
 * deleted in the list of this page, and rejects with the error the question shows.
 *
 * After a change elsewhere the list is read: the page then shows the resume as it is now, or it is gone. A request
 * without an answer may have deleted it all the same, so the list is read behind the question.
 * The user may have opened a form by then, so that read closes nothing.
 */
const useSend = (page: ResumesPage, { id, version }: ResumeListItemResponseDto) => {
  const queryClient = useQueryClient();
  const remove = useDeleteResume();
  const { t } = useTranslation("library");
  const { libraryId } = page.list;

  const isStored = async (): Promise<boolean | undefined> => {
    const list = await readStoredResumes(queryClient);
    return list?.libraryId === libraryId ? list.resumes.some((resume) => resume.id === id) : undefined;
  };

  return async (): Promise<boolean> => {
    try {
      const { kind } = await remove({ resumeId: id, params: { version } });
      if (kind === "savedNotRead") {
        page.onSavedNotRead();
      }
      return kind === "saved";
    } catch (error) {
      if (problemCodeOf(error) === "ItemChanged") {
        const isLeft = await isStored();
        if (isLeft !== true) {
          return isLeft === false;
        }
      } else if (toRequestDisplayState(error, "failed").kind !== "problem") {
        void isStored().then(
          (isLeft) => {
            if (isLeft === false) {
              page.announce(t("announce.deleted"));
            }
          },
          () => undefined,
        );
      }
      throw error;
    }
  };
};

/**
 * Deletes a resume with the version the page shows. While the deletion runs every button of the page waits. The resume
 * leaves the list, the deletion is announced, and focus goes to the title of the page, because the list has no other
 * heading. A resume that is gone already ends in the same way.
 *
 * A resume that was changed elsewhere is shown as it is now, and the question asks once more: the next press sends the
 * version just read. Every failure keeps the question, and the red button is the retry. When the page belongs to
 * another account by then, nothing is said.
 *
 * @param page - The page.
 * @param resume - The resume as the list holds it now.
 * @returns The message of the question, whether the deletion runs, and the function of the red button.
 */
export const useResumeDelete = (page: ResumesPage, resume: ResumeListItemResponseDto): ResumeDeletion => {
  const { isWaiting, setIsWaiting } = page.openPart;
  const sendDelete = useSend(page, resume);
  const { problemText } = useResumeTexts();
  const { t } = useTranslation("library");
  const { send, isSending, message } = useFormRequest<never, never>({
    problemText: (code) => (code === "ItemChanged" ? t("conflict.deleteChanged") : problemText(code)),
    progressText: t("form.deleting"),
    successText: () => "",
    fields: [],
  });

  const run = async (): Promise<void> => {
    setIsWaiting(true);
    const outcome = await send(sendDelete);
    setIsWaiting(false);
    if (outcome?.kind === "ok" && outcome.data) {
      page.closeTo(undefined, t("announce.deleted"));
    }
  };

  const onDelete = (): void => {
    if (!isWaiting) {
      void run();
    }
  };
  return { onDelete, message, isSending };
};
