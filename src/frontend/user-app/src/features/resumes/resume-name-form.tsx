import { useEffect, useId, useImperativeHandle, useRef, useState } from "react";
import type { RefObject, SubmitEvent } from "react";
import { useErrorLines, useFormRequest } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { bringIntoSight, useAnswerInSight } from "@/shared/page-parts";
import { Button, FormMessage, PrimaryButton, TextField } from "@/shared/ui";
import type { FormMessageProps } from "@/shared/ui";
import { checkResumeName, toStoredName, useResumeTexts } from "./resume-problems";
import type { ResumesPage } from "./resumes-page";
import styles from "./resumes-screen.module.css";

/**
 * The props of {@link ResumeNameForm}.
 */
export interface ResumeNameFormProps {
  /** The page. */
  readonly page: ResumesPage;

  /** The title line, which names the form. */
  readonly title: string;

  /** The text of the button that sends the name. */
  readonly submitText: string;

  /** The name the field holds at first; an empty one for a resume that is not made yet. */
  readonly name: string;

  /**
   * Sends the name in the form the server stores, and acts on how that ended before it resolves. It rejects with the
   * error the form shows.
   */
  readonly send: (name: string) => Promise<void>;

  /** Answers "Cancel". */
  readonly onCancel: () => void;
}

const fields = ["name"] as const;

/**
 * Says everything the message of the form says, one thing at a time, and lets the page hold a changed form: for a press
 * elsewhere, a link or "Back" the message says that the name is not saved yet, and comes into the window with the
 * button that saves it, which gets focus. Every answer and every held press is a new alert, so the same text twice is
 * read twice.
 *
 * @param page - The page.
 * @param formRef - The form element.
 * @param state - Whether the name is another one than at first, and what the request says.
 * @returns The message, and the function that starts a new answer.
 */
const useNameVoice = (
  { openPart }: ResumesPage,
  formRef: RefObject<HTMLFormElement | null>,
  { isChanged, message }: { readonly isChanged: boolean; readonly message: FormMessageProps },
) => {
  const { t } = useTranslation("library");
  const [said, setSaid] = useState({ count: 0, isHeld: false });
  const { isWaiting } = openPart;

  useImperativeHandle(openPart.formRef, () => ({
    isChanged: () => isChanged,
    sayFinishFirst: () => {
      if (!isWaiting) {
        setSaid(({ count }) => ({ count: count + 1, isHeld: true }));
      }
    },
    focusTarget: () => formRef.current?.querySelector<HTMLElement>("button[type='submit']") ?? null,
    element: () => formRef.current,
  }));

  useEffect(() => {
    const alert = said.isHeld ? formRef.current?.querySelector(":scope > div [role='alert']") : undefined;
    return alert == null ? undefined : bringIntoSight(alert);
  }, [formRef, said]);

  const problem = said.isHeld ? { text: t("form.finishFirst") } : message.problem;

  return {
    message: isWaiting || problem === undefined ? message : { problem: { ...problem, alertKey: said.count } },
    startAnswer: () => {
      setSaid(({ count }) => ({ count: count + 1, isHeld: false }));
    },
  };
};

/**
 * Keeps what the field holds, sends it and says how that ended.
 *
 * @param props - The props of the form.
 * @param formRef - The form element.
 * @returns The field, the message and what the two buttons do.
 */
const useNameForm = (props: ResumeNameFormProps, formRef: RefObject<HTMLFormElement | null>) => {
  const { page, name, send, onCancel } = props;
  const { t } = useTranslation("library");
  const { problemText, nameErrorText } = useResumeTexts();
  const inputRef = useRef<HTMLInputElement>(null);
  const [typed, setTyped] = useState(name);
  const lines = useErrorLines(fields, { name: inputRef }, (_, error) => nameErrorText(error));
  const request = useFormRequest<"name", never>({
    fields,
    problemText,
    progressText: t("form.saving"),
    successText: () => "",
  });
  const voice = useNameVoice(page, formRef, { isChanged: typed !== name, message: request.message });
  const { isWaiting, setIsWaiting } = page.openPart;

  const run = async (): Promise<void> => {
    setIsWaiting(true);
    const outcome = await request.send(() => send(toStoredName(typed)));
    setIsWaiting(false);
    lines.showRefused(outcome);
  };

  return {
    field: {
      ref: inputRef,
      value: typed,
      ...lines.lineOf("name"),
      onChange: ({ target }: { readonly target: HTMLInputElement }) => {
        lines.hide("name");
        setTyped(target.value);
      },
    },
    message: voice.message,
    onSubmit: () => {
      if (isWaiting) {
        return;
      }
      voice.startAnswer();
      request.submit(
        () => lines.show({ name: checkResumeName(typed) }),
        () => void run(),
      );
    },
    onCancel: () => {
      if (!isWaiting) {
        onCancel();
      }
    },
  };
};

/**
 * The form with the one field for the name of a resume. Its title, the text of its button and what the name is sent for
 * come from outside. It is a native form without the checks of the browser, so Enter in the field sends it too.
 *
 * While the name is sent, the form is busy and its buttons are unavailable and keep focus. The field is not locked: a
 * locked one would lose key presses without a word. Every refusal and every failure keeps the typed name. A name that
 * is not saved is not lost by a press elsewhere either: the form says that it has to be finished first.
 *
 * @param props - The page, the texts, the name at first and the two actions.
 * @returns The form.
 */
export const ResumeNameForm = (props: ResumeNameFormProps) => {
  const { page, title, submitText } = props;
  const { t } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");
  const titleId = useId();
  const formRef = useRef<HTMLFormElement>(null);
  const { field, message, onSubmit, onCancel } = useNameForm(props, formRef);
  const { isWaiting } = page.openPart;

  useEffect(() => {
    formRef.current?.querySelector("input")?.focus();
  }, []);

  const answerRef = useAnswerInSight<HTMLDivElement>(message, isWaiting, () => [formRef.current]);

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
        <PrimaryButton type="submit" aria-disabled={isWaiting}>
          {submitText}
        </PrimaryButton>
        <Button variant="tonal" aria-disabled={isWaiting} onClick={onCancel}>
          {libraryText("action.cancel")}
        </Button>
      </div>
      <div ref={answerRef}>
        <FormMessage {...message} />
      </div>
    </form>
  );
};
