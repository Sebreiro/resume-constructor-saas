import { useQueryClient } from "@tanstack/react-query";
import { readPageResumes, useRenameResume } from "@/api";
import type { ResumeListItemResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { problemCodeOf, toStoredName } from "./resume-problems";
import type { ResumesPage } from "./resumes-page";
import type { NameEnding, NameSaveOptions } from "./use-name-save";
import { readStoredResumes } from "./use-resumes-load";

/**
 * Gives the form of a stored resume what it is sent for, and the ways it closes.
 *
 * A refusal is looked into before anything is said about the resume. After a change elsewhere the list is read and
 * compared: the same name counts as saved. When the resume was not found, the session is asked first, because in
 * another account nothing of this page can be found; then nothing is said, and the page leaves with everything of the
 * last account.
 *
 * @param page - The page.
 * @param resume - The resume.
 * @returns The three functions of the form.
 */
export const useRename = (
  page: ResumesPage,
  { id }: Pick<ResumeListItemResponseDto, "id">,
): Required<Pick<NameSaveOptions, "send" | "onClose" | "onLeaveGone">> => {
  const { t } = useTranslation("library");
  const queryClient = useQueryClient();
  const rename = useRenameResume();
  const { libraryId } = page.list;

  const close = (text?: string): NameEnding => {
    page.closeTo({ spot: "edit", id }, text);
    return { kind: "closed" };
  };

  const changedEnding = async (latest: () => string): Promise<NameEnding> => {
    const list = await readStoredResumes(queryClient);
    if (list?.libraryId !== libraryId) {
      return { kind: "closed" };
    }
    const stored = list.resumes.find((resume) => resume.id === id);
    if (stored === undefined) {
      return { kind: "gone" };
    }
    return stored.name === toStoredName(latest()) ? close(t("announce.saved")) : { kind: "changed", stored };
  };

  return {
    send: async (name, shown, latest) => {
      const end = await rename({ resumeId: id, data: { version: shown?.version ?? 0, name } }).catch(
        async (error: unknown): Promise<NameEnding> => {
          const code = problemCodeOf(error);
          if (code === "ItemChanged") {
            return changedEnding(latest);
          }
          if (code === "NotFound") {
            return { kind: (await page.isSameAccount()) ? "gone" : "closed" };
          }
          throw error;
        },
      );
      if (end.kind === "savedNotRead") {
        page.onSavedNotRead();
      }
      if (end.kind !== "saved") {
        return end.kind === "savedNotRead" || end.kind === "dropped" ? { kind: "closed" } : end;
      }
      return toStoredName(latest()) === name ? close(t("announce.saved")) : { kind: "typedOn", stored: end.item };
    },
    onClose: close,
    onLeaveGone: async () => {
      const list = await readPageResumes(queryClient);
      if (list?.libraryId === libraryId) {
        close();
      }
      return list !== undefined;
    },
  };
};
