import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useEffectEvent, useImperativeHandle, useLayoutEffect, useRef } from "react";
import type { RefObject } from "react";
import { resumesQueryOptions } from "@/api";
import { isolatedName, useTranslation } from "@/shared/i18n";
import { useAnswerInSight } from "@/shared/page-parts";
import { QuestionBox, focusPageTitle } from "@/shared/ui";
import { useResumeMoment } from "./resume-moment";
import type { ResumeRowProps } from "./resume-row";
import { useResumeDelete } from "./use-resume-delete";

/**
 * Gives the open question focus, so it is read, and tells the page which element it is. When the question leaves with
 * its resume while it has focus, the title of the page gets it at once, before the list was read again.
 *
 * @param props - The page and the resume.
 * @returns The ref of the element.
 */
const useQuestionFocus = ({ page: { openPart }, resume }: ResumeRowProps): RefObject<HTMLDivElement | null> => {
  const queryClient = useQueryClient();
  const questionRef = useRef<HTMLDivElement>(null);

  useImperativeHandle(openPart.formRef, () => ({
    element: () => questionRef.current,
    focusTarget: () => questionRef.current,
    isChanged: () => false,
    sayFinishFirst: () => undefined,
  }));

  const onLeave = useEffectEvent(() => {
    const list = queryClient.getQueryData(resumesQueryOptions().queryKey);
    if (list?.resumes.every(({ id }) => id !== resume.id) === true) {
      focusPageTitle();
    }
  });

  useEffect(() => {
    questionRef.current?.focus();
  }, []);

  useLayoutEffect(() => {
    const question = questionRef.current;
    return () => {
      if (question?.contains(document.activeElement) === true) {
        onLeave();
      }
    };
  }, []);

  return questionRef;
};

/**
 * The question before a resume is deleted. It names the resume and its moment, and says that the library stays. It
 * stands under the row, which stays too, so the red button is never where "Delete" was pressed. Tab reaches the red
 * button and then "Keep it", which closes the question and gives focus back.
 *
 * @param props - The page and the resume.
 * @returns The question, a group named by its text.
 */
export const ResumeDelete = ({ page, resume }: ResumeRowProps) => {
  const { t } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");
  const momentOf = useResumeMoment();
  const questionRef = useQuestionFocus({ page, resume });
  const { message, isSending, onDelete } = useResumeDelete(page, resume);
  const answerRef = useAnswerInSight<HTMLDivElement>(message, isSending, () => [questionRef.current]);

  return (
    <QuestionBox
      ref={questionRef}
      question={t("delete.question", { name: isolatedName(resume.name), date: momentOf(resume.createdAt) })}
      confirm={t("delete.confirm")}
      keep={libraryText("action.keep")}
      message={message}
      messageRef={answerRef}
      isWaiting={isSending}
      onConfirm={onDelete}
      onKeep={() => {
        page.closeTo({ spot: "delete", id: resume.id });
      }}
    />
  );
};
