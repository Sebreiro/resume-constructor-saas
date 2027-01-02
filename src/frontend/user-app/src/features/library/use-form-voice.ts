import { useEffect, useImperativeHandle, useState } from "react";
import { useTranslation } from "@/shared/i18n";
import { bringIntoSight } from "@/shared/page-parts";
import type { FormMessageProps } from "@/shared/ui";
import type { LibraryOpenPartState } from "./library-page";
import type { ItemFormState } from "./use-item-save";

/**
 * What {@link useFormVoice} needs of the form.
 */
export interface FormVoiceOptions {
  /** What is open on the page. */
  readonly openPart: LibraryOpenPartState;

  /** The form element. */
  readonly formRef: ItemFormState["formRef"];

  /** Whether a field holds something else than when the form opened, or a save of it ended without an answer. */
  readonly isChanged: boolean;

  /** The request of the form: whether it runs, and its message. */
  readonly request: { readonly isSending: boolean; readonly message: FormMessageProps };

  /** The text that asks for one of the two choices after a conflict; nothing while there is none to make. */
  readonly changedText: string | undefined;

  /** The text that says what is gone; nothing while nothing is. */
  readonly goneText: string | undefined;

  /** The text that says that only a part of what the fields hold is saved; nothing while that is not so. */
  readonly typedOnText: string | undefined;
}

/**
 * Says everything the message of a form says, one thing at a time, and lets the page hold a changed form. While the
 * request runs it is the progress text. After it, it is the text that something is gone, else the text of a failure,
 * else the one that asks for a choice, else the calm one that says that what was typed on is not saved.
 *
 * For a press elsewhere, a link or "Back" the message says that the text is not saved yet, in place of what it said
 * before, and comes into the window together with "Save", which gets focus. While "Save" cannot be used the message
 * stays and is said again instead, and focus goes to "Cancel". While the request runs such a press changes no text.
 * Every answer and every held press is a new alert, so the same text twice is read twice.
 *
 * When something is gone, the two choices leave. Focus that was on one of them goes to "Save".
 *
 * @param options - What the form is and says.
 * @returns The message of the form, and the function that starts a new answer.
 */
export const useFormVoice = (options: FormVoiceOptions) => {
  const { openPart, formRef, isChanged, request, changedText, goneText, typedOnText } = options;
  const { t } = useTranslation("library");
  const [said, setSaid] = useState({ count: 0, isHeld: false });
  const isGone = goneText !== undefined;
  const isBlocked = isGone || changedText !== undefined;

  useImperativeHandle(openPart.formRef, () => ({
    isChanged: () => isChanged || isBlocked,
    sayFinishFirst: () => {
      if (!request.isSending) {
        setSaid(({ count }) => ({ count: count + 1, isHeld: true }));
      }
    },
    focusTarget: () =>
      formRef.current?.querySelector<HTMLElement>(`button[type='submit']${isBlocked ? " + button" : ""}`) ?? null,
    element: () => formRef.current,
  }));

  useEffect(() => {
    const alert = [...(formRef.current?.querySelectorAll("[role='alert']") ?? [])].at(-1);
    return said.isHeld && alert !== undefined ? bringIntoSight(alert) : undefined;
  }, [formRef, said]);

  useEffect(() => {
    if (isGone && document.activeElement === document.body) {
      formRef.current?.querySelector<HTMLElement>("button[type='submit']")?.focus();
    }
  }, [formRef, isGone]);

  const problemNow = (): FormMessageProps["problem"] => {
    if (isGone) {
      return { text: goneText, alertKey: -1 - said.count };
    }
    const held = said.isHeld && !isBlocked ? { text: t("form.finishFirst") } : undefined;
    const asked = changedText === undefined ? undefined : { text: changedText };
    const shown = held ?? request.message.problem ?? asked;
    return shown && { ...shown, alertKey: said.count };
  };
  const problem = request.isSending ? undefined : problemNow();
  const calm: FormMessageProps =
    request.isSending || typedOnText === undefined
      ? request.message
      : { status: { tone: "progress", text: typedOnText } };

  return {
    message: problem === undefined ? calm : { problem },
    startAnswer: () => {
      setSaid(({ count }) => ({ count: count + 1, isHeld: false }));
    },
  };
};
