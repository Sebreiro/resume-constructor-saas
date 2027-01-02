import { useEffect, useId, useImperativeHandle, useRef, useState } from "react";
import type { RefObject, SubmitEvent } from "react";
import { useTranslation } from "@/shared/i18n";
import { ConflictBlock, bringIntoSight, useAnswerInSight } from "@/shared/page-parts";
import type { OpenPartState } from "@/shared/page-parts";
import { Button, FormMessage, PrimaryButton, TextField } from "@/shared/ui";
import type { FormMessageProps } from "@/shared/ui";
import type { ResumePlace } from "./resumes-page";
import styles from "./resumes-screen.module.css";
import { useNameSave } from "./use-name-save";
import type { NameSaveOptions } from "./use-name-save";

/**
 * The props of {@link ResumeNameForm}.
 */
export interface ResumeNameFormProps extends NameSaveOptions {
  /** The title line, which names the form. */
  readonly title: string;

  /** The text of the button that sends the name. */
  readonly submitText: string;
}

/**
 * How often the message of a form spoke, and whether its last word is for a press elsewhere.
 */
interface Said {
  readonly count: number;
  readonly isHeld: boolean;
}

/**
 * Lets the page hold a changed form: for a press elsewhere, a link or "Back" the message says that the name is not
 * saved yet, and comes into the window with the button that gets focus. That is the button that saves, and "Cancel"
 * while it cannot be used: then the message keeps its text, which says more. Every answer and every held press is a new
 * alert, so the same text twice is read twice.
 *
 * @param openPart - What is open on the page.
 * @param formRef - The form element.
 * @param state - What the form was told so far, and whether the name is not stored for sure.
 * @param setSaid - Takes what the form is told.
 */
const useHeldForm = (
  openPart: OpenPartState<ResumePlace>,
  formRef: RefObject<HTMLFormElement | null>,
  { said, isChanged }: { readonly said: Said; readonly isChanged: boolean },
  setSaid: (next: (last: Said) => Said) => void,
): void => {
  useImperativeHandle(openPart.formRef, () => ({
    isChanged: () => isChanged,
    sayFinishFirst: () => {
      if (!openPart.isWaiting) {
        setSaid(({ count }) => ({ count: count + 1, isHeld: true }));
      }
    },
    focusTarget: () => formRef.current?.querySelector<HTMLElement>("button:not([aria-disabled='true'])") ?? null,
    element: () => formRef.current,
  }));

  useEffect(() => {
    const alert = said.isHeld ? formRef.current?.querySelector(":scope > div [role='alert']") : undefined;
    return alert == null ? undefined : bringIntoSight(alert);
  }, [formRef, said]);
};

/**
 * Gives the message the form shows: its own one, or the one for a press elsewhere.
 *
 * @param own - What the form says of its request and its resume.
 * @param said - What the form was told.
 * @param heldText - The text for a press elsewhere; nothing while the form says something that matters more.
 * @returns The message, as a new alert each time it speaks.
 */
const spoken = (own: FormMessageProps, said: Said, heldText: string | undefined): FormMessageProps => {
  const problem = said.isHeld && heldText !== undefined ? { text: heldText } : own.problem;
  return problem === undefined ? own : { problem: { ...problem, alertKey: said.count } };
};

/**
 * Puts the cursor behind the name when the form opens.
 */
const useCursorInField = (formRef: RefObject<HTMLFormElement | null>): void => {
  useEffect(() => {
    const input = formRef.current?.querySelector("input");
    input?.focus();
    input?.setSelectionRange(input.value.length, input.value.length);
  }, [formRef]);
};

/**
 * The stored name of a conflict, as the list shows it.
 */
const StoredNameText = ({ name }: { readonly name: string }) => (
  <p className={styles["name"]} dir="auto">
    {name}
  </p>
);

/**
 * The form with the one field for the name of a resume. Its title, the text of its button and what the name is sent for
 * come from outside. It is a native form without the checks of the browser, so Enter in the field sends it too.
 *
 * While the name is sent, the form is busy and its buttons are unavailable and keep focus. The field is not locked: a
 * locked one would lose key presses without a word. Every refusal and every failure keeps the typed name. A name that
 * is not saved is not lost by a press elsewhere either: the form says that it has to be finished first.
 *
 * @param props - The page, the texts, the stored resume and what the name is sent for.
 * @returns The form.
 */
export const ResumeNameForm = ({ title, submitText, ...options }: ResumeNameFormProps) => {
  const { openPart } = options.page;
  const { isWaiting } = openPart;
  const { t } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");
  const titleId = useId();
  const messageId = useId();
  const formRef = useRef<HTMLFormElement>(null);
  const [said, setSaid] = useState<Said>({ count: 0, isHeld: false });
  const { field, isChanged, isBlocked, choice, onSubmit, onCancel, ...own } = useNameSave(options, () => {
    setSaid(({ count }) => ({ count: count + 1, isHeld: false }));
  });
  const message = spoken(own.message, said, isWaiting || isBlocked ? undefined : libraryText("form.finishFirst"));
  const answerRef = useAnswerInSight<HTMLDivElement>(message, isWaiting, () => [formRef.current]);
  useHeldForm(openPart, formRef, { said, isChanged }, setSaid);
  useCursorInField(formRef);

  return (
    <form
      ref={formRef}
      className={styles["form"]}
      aria-labelledby={titleId}
      aria-busy={isWaiting}
      noValidate
      onSubmit={(event: SubmitEvent<HTMLFormElement>) => {
        event.preventDefault();
        onSubmit();
      }}
    >
      <p id={titleId} className={styles["title"]}>
        {title}
      </p>
      <TextField {...field} label={t("field.name")} hint={t("hint.name")} required autoComplete="off" />
      <div className={styles["buttons"]}>
        <PrimaryButton
          aria-describedby={isBlocked ? messageId : undefined}
          aria-disabled={isWaiting || isBlocked}
          type="submit"
        >
          {submitText}
        </PrimaryButton>
        <Button variant="tonal" aria-disabled={isWaiting} onClick={onCancel}>
          {libraryText("action.cancel")}
        </Button>
      </div>
      <div ref={answerRef}>
        <div id={messageId}>
          <FormMessage {...message} />
        </div>
        {choice && (
          <ConflictBlock choice={{ ...choice, saved: <StoredNameText name={choice.saved} /> }} isWaiting={isWaiting} />
        )}
      </div>
    </form>
  );
};
