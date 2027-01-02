import { useQueryClient } from "@tanstack/react-query";
import { useRef, useState } from "react";
import type { RefObject } from "react";
import { useErrorLines, useFormRequest } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import type { ConflictChoice } from "@/shared/page-parts";
import type { FormMessageProps, TextFieldProps } from "@/shared/ui";
import { checkResumeName, toStoredName, useResumeTexts } from "./resume-problems";
import type { ResumesPage } from "./resumes-page";
import { readStoredResumes } from "./use-resumes-load";

/**
 * The name of a stored resume, and the version it has with it.
 */
export interface StoredName {
  /** The name. */
  readonly name: string;

  /** The version the next save has to name. */
  readonly version: number;
}

/**
 * How a name that was sent ended, for the form:
 *
 * - `closed`: nothing is left for the form to do. It was closed, the app moved on, or the page drops it.
 * - `typedOn`: the name was stored, and the field holds another one by then.
 * - `changed`: it was refused, and the stored resume has another name.
 * - `gone`: it was refused, because the resume is there no longer.
 */
export type NameEnding =
  { readonly kind: "closed" | "gone" } | { readonly kind: "typedOn" | "changed"; readonly stored: StoredName };

/**
 * What the form for a name needs of whoever opens it.
 */
export interface NameSaveOptions {
  /** The page. */
  readonly page: ResumesPage;

  /** The stored resume the form was opened for; nothing for a resume that is not made yet. */
  readonly stored?: StoredName | undefined;

  /**
   * What was typed while the resume was made. The form opens with it and says that it is not saved yet.
   */
  readonly typedOn?: string | undefined;

  /**
   * Sends the name in the form the server stores, with the stored resume the user was shown, and finds out how that
   * ended. The last argument gives what the field holds at the moment. It rejects with the error the form shows.
   */
  readonly send: (name: string, shown: StoredName | undefined, latest: () => string) => Promise<NameEnding>;

  /** Closes the form without a save, and says a text when there is one. */
  readonly onClose: (text?: string) => void;

  /** Answers "Cancel" when the resume is gone. It gives `false` when the form has to stay. */
  readonly onLeaveGone?: (() => Promise<boolean>) | undefined;
}

/**
 * Where the open form stands. `changed` and `gone` leave no "Save", and `leaving` is a gone one that reads the list.
 */
type Stage =
  | { readonly kind: "open" | "typedOn" | "gone" | "leaving" }
  | { readonly kind: "changed"; readonly stored: StoredName };

/**
 * What {@link useNameSave} gives the form.
 */
export interface NameSave {
  /** The props of the field that change. */
  readonly field: Pick<TextFieldProps, "value" | "onChange" | "error" | "errorAlertKey"> & {
    readonly ref: RefObject<HTMLInputElement | null>;
  };

  /** Whether the name is not stored for sure. */
  readonly isChanged: boolean;

  /** Whether the name cannot be sent, because another answer of the user comes first. */
  readonly isBlocked: boolean;

  /** What the form says of its request and of its resume. */
  readonly message: FormMessageProps;

  /** The two names of a conflict to choose from; nothing while there is no conflict. */
  readonly choice: (ConflictChoice & { readonly saved: string }) | undefined;

  /** Answers "Cancel". */
  readonly onCancel: () => void;

  /** Answers a submit. */
  readonly onSubmit: () => void;
}

/**
 * Gives the message of the form: what its request says, and else what it knows of its resume.
 *
 * @param stage - Where the form stands.
 * @param message - What the request says.
 * @returns The message.
 */
const useStageMessage = (stage: Stage, message: FormMessageProps): FormMessageProps => {
  const { t } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");

  if (stage.kind === "gone") {
    return { problem: { text: t("problem.goneName"), alertKey: 0 } };
  }
  if (stage.kind === "leaving") {
    return { status: { tone: "progress", text: t("list.loading") } };
  }
  if (message.problem !== undefined || message.status !== undefined) {
    return message;
  }
  if (stage.kind === "changed") {
    return { problem: { text: libraryText("conflict.changed"), alertKey: 0 } };
  }
  return stage.kind === "typedOn" ? { status: { tone: "success", text: libraryText("form.changedSince") } } : message;
};

/**
 * Keeps what the field holds and its error line.
 *
 * @param start - What the field holds at first.
 * @returns The value, the value at the moment for an answer that comes later, the error line and the field.
 */
const useTypedName = (start: string) => {
  const { nameErrorText } = useResumeTexts();
  const inputRef = useRef<HTMLInputElement>(null);
  const [typed, setTyped] = useState(start);
  const latestRef = useRef(typed);
  const lines = useErrorLines(["name"], { name: inputRef }, (_, error) => nameErrorText(error));

  return {
    typed,
    latest: () => latestRef.current,
    lines,
    field: {
      ref: inputRef,
      value: typed,
      ...lines.lineOf("name"),
      onChange: ({ target }: { readonly target: HTMLInputElement }) => {
        lines.hide("name");
        latestRef.current = target.value;
        setTyped(target.value);
      },
    },
  };
};

/**
 * Keeps what the field holds and the stored resume the form edits, sends the name and keeps how that ended.
 *
 * After a failure the change may be stored all the same. So the list is read again behind the form, and the first name
 * is not taken for a stored one any more.
 *
 * @param options - What the form was opened for.
 * @param startAnswer - Starts a new answer in the message of the form.
 * @returns The values of the field, where the form stands, its message, and the function that sends the name.
 */
const useNameRun = ({ page, stored, typedOn, send }: NameSaveOptions, startAnswer: () => void) => {
  const { t } = useTranslation("library");
  const queryClient = useQueryClient();
  const { problemText } = useResumeTexts();
  const { typed, latest, lines, field } = useTypedName(typedOn ?? stored?.name ?? "");
  const [opened, setOpened] = useState({ stored, isUnsure: false });
  const [stage, setStage] = useState<Stage>({ kind: typedOn === undefined ? "open" : "typedOn" });
  const request = useFormRequest<"name", never>({
    successText: () => "",
    progressText: t("form.saving"),
    problemText,
    fields: ["name"],
  });
  const { setIsWaiting } = page.openPart;

  const actOn = (ending: NameEnding): void => {
    setIsWaiting(false);
    if (ending.kind === "typedOn") {
      setOpened({ stored: ending.stored, isUnsure: false });
    }
    if (ending.kind === "changed") {
      setStage(ending);
    } else if (ending.kind !== "closed") {
      setStage({ kind: ending.kind });
    }
  };

  const run = async (shown: StoredName | undefined): Promise<void> => {
    setIsWaiting(true);
    const outcome = await request.send(async () => {
      actOn(await send(toStoredName(latest()), shown, latest));
    });
    setIsWaiting(false);
    lines.showRefused(outcome);
    if (outcome?.kind === "failed") {
      setOpened((last) => ({ ...last, isUnsure: true }));
      void readStoredResumes(queryClient).catch(() => undefined);
    }
  };

  return {
    field,
    opened,
    isSame: !(opened.isUnsure && stored !== undefined) && toStoredName(typed) === (opened.stored?.name ?? ""),
    stage,
    setStage,
    message: useStageMessage(stage, request.message),
    submit: (shown: StoredName | undefined): void => {
      startAnswer();
      request.submit(
        () => lines.show({ name: checkResumeName(typed) }),
        () => void run(shown),
      );
    },
  };
};

/**
 * Saves the name of a resume, a new one or a stored one. Nothing is sent while the user types. An unchanged name of a
 * stored resume closes the form as "Cancel" does.
 *
 * What is typed while a name is saved is not stored with it: the form stays and says so, and the next save names the
 * version that was just stored. A name that was changed elsewhere is never written over unseen: the form shows the
 * stored one and two ways out, and "Save" waits. "Save mine over it" names the version that was shown, so a later
 * change is refused and shown again. When the resume is gone only "Cancel" is left.
 *
 * @param options - What the form was opened for.
 * @param startAnswer - Starts a new answer in the message of the form.
 * @returns What the form draws and what its buttons do.
 */
export const useNameSave = (options: NameSaveOptions, startAnswer: () => void): NameSave => {
  const { page, stored, onClose, onLeaveGone } = options;
  const { t } = useTranslation("library");
  const { field, opened, isSame, stage, setStage, message, submit } = useNameRun(options, startAnswer);
  const { isWaiting, setIsWaiting } = page.openPart;
  const isGone = stage.kind === "gone" || stage.kind === "leaving";

  const leaveGone = async (): Promise<void> => {
    setStage({ kind: "leaving" });
    setIsWaiting(true);
    if ((await onLeaveGone?.()) === false) {
      setStage({ kind: "gone" });
      setIsWaiting(false);
    }
  };

  const whenAtRest = (action: () => void) => (): void => {
    if (!isWaiting) {
      action();
    }
  };

  const onCancel = whenAtRest(() => {
    if (isGone) {
      void leaveGone();
    } else {
      onClose();
    }
  });

  return {
    field,
    message,
    isChanged: !isSame,
    isBlocked: isGone || stage.kind === "changed",
    choice:
      stage.kind === "changed"
        ? {
            saved: stage.stored.name,
            onUseSaved: whenAtRest(() => {
              onClose(t("announce.savedTextKept"));
            }),
            onSaveMine: whenAtRest(() => {
              submit(stage.stored);
            }),
          }
        : undefined,
    onSubmit: whenAtRest(() => {
      if (isGone || stage.kind === "changed") {
        return;
      }
      if (isSame && stored !== undefined) {
        onClose();
        return;
      }
      setStage({ kind: "open" });
      submit(opened.stored);
    }),
    onCancel,
  };
};
