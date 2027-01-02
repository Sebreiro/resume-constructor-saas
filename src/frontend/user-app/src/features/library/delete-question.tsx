import { useEffectEvent, useImperativeHandle, useLayoutEffect, useRef } from "react";
import type { RefObject } from "react";
import { useTranslation } from "@/shared/i18n";
import { useAnswerInSight } from "@/shared/page-parts";
import { QuestionBox } from "@/shared/ui";
import { headingsAround } from "./library-rows";
import { useItemDelete } from "./use-item-delete";
import type { ItemDeleteOptions } from "./use-item-delete";
import type { OpenItemProps } from "./library-page";

/**
 * The props of {@link DeleteQuestion}: what the deletion needs, and the texts of the kind.
 */
export interface DeleteQuestionProps extends ItemDeleteOptions {
  /** The finished question of the kind, with the name of the item and what goes with it. */
  readonly question: string;

  /** The text of the red button. */
  readonly confirm: string;

  /** Whether the page lets the item be deleted now: every item but the only role of a job. */
  readonly canDelete: boolean;
}

/**
 * Tells the page which element the open question is, and saves the focus of a question that leaves with its item: when
 * focus was in it, it goes to the nearest heading that is left.
 *
 * @param options - The page and the question.
 * @returns The ref of the element.
 */
const useQuestionElement = ({ page, part }: OpenItemProps): RefObject<HTMLDivElement | null> => {
  const { openPart, focus, library } = page;
  const groupRef = useRef<HTMLDivElement>(null);

  useImperativeHandle(openPart.formRef, () => ({
    isChanged: () => false,
    sayFinishFirst: () => undefined,
    focusTarget: () => groupRef.current,
    element: () => groupRef.current,
  }));

  const onLeave = useEffectEvent((hadFocus: boolean) => {
    if (hadFocus) {
      focus.rescue(headingsAround(library, part));
    }
  });

  useLayoutEffect(() => {
    const group = groupRef.current;
    return () => {
      onLeave(group?.contains(document.activeElement) === true);
    };
  }, []);

  return groupRef;
};

/**
 * The question before a delete, the same one for every kind of item. After the question of the kind it says that the
 * item also leaves the resumes, so no kind can forget it. It stands under the text and the action row of the item,
 * which both stay, so the red button is never where "Delete" was pressed. The button that opens it gives it focus, so
 * the question is read, and a second Enter does nothing. Tab reaches the red button and then "Keep it", which closes
 * the question and gives focus back.
 *
 * When it leaves with its item while it has focus, focus goes to the nearest heading that is left.
 *
 * @param props - The page, the item, the call and the texts.
 * @returns The question, a group named by its text.
 */
export const DeleteQuestion = ({ question, confirm, canDelete, ...options }: DeleteQuestionProps) => {
  const { t } = useTranslation("library");
  const { page, part } = options;
  const { openPart, focus } = page;
  const groupRef = useQuestionElement(options);
  const { message, isSending, isLastRole, onDelete } = useItemDelete(options);
  const answerRef = useAnswerInSight<HTMLDivElement>(message, isSending, () => [groupRef.current]);

  return (
    <QuestionBox
      ref={groupRef}
      id={focus.idOf({ ...part, spot: "question" })}
      question={`${question} ${t("delete.leavesResumes")}`}
      confirm={confirm}
      keep={t("action.keep")}
      message={message}
      messageRef={answerRef}
      isWaiting={isSending}
      isBlocked={isLastRole && !canDelete}
      onConfirm={onDelete}
      onKeep={() => {
        openPart.close();
        focus.moveTo(part, { ...part, spot: "edit" });
      }}
    />
  );
};
