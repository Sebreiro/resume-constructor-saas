import { notifyManager, useQueryClient } from "@tanstack/react-query";
import { useEffect, useEffectEvent, useRef, useState } from "react";
import type { ReactNode, RefObject } from "react";
import { readPageLibrary, showStoredLibrary } from "@/api";
import type { LibraryChange, LibraryResponseDto } from "@/api";
import { useErrorLines, useFormRequest, useIsOnPage } from "@/shared/forms";
import type { ErrorLines, FieldError, FieldErrorsOf, FieldInputs } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import type { ConflictChoice } from "./conflict-block";
import type { FieldGroupProps } from "./item-values";
import { useLibraryTexts } from "./library-texts";
import { isFocusWith } from "./use-library-focus";
import type { LibraryPlace } from "./use-library-focus";
import type { OpenItemProps } from "./library-page";
import { useFormVoice } from "./use-form-voice";
import { goneKeyOf, senderOf, useSend } from "./use-item-send";
import type { SaveEnding } from "./use-item-send";
import { headingNear } from "./library-rows";

/**
 * What the form needs to know of every stored item. The profile has no id.
 */
export interface SavedItem {
  /** Its id. */
  readonly id?: string;

  /** Its version. */
  readonly version: number;
}

/**
 * What a form tells {@link useItemSave} of its kind of item.
 *
 * @typeParam Item - A stored item, and what the server answers to its save.
 * @typeParam Values - What the fields hold, as the user typed it.
 * @typeParam Field - The fields, by the names of the members of the request body.
 */
export interface ItemSaveOptions<Item, Values, Field extends string> extends OpenItemProps {
  /** The fields in the order of the form. */
  readonly fields: readonly [Field, ...Field[]];

  /** The element of each field. */
  readonly inputs: FieldInputs<Field>;

  /**
   * Finds the stored item of the form in a library; nothing for a new item. It is given the item the form has until
   * now, for a form that holds more than one.
   */
  readonly find: (library: LibraryResponseDto, before: Item | undefined) => Item | undefined;

  /** Gives what the fields hold at first, for a stored item or for a new one. */
  readonly valuesOf: (item: Item | undefined) => Values;

  /** Tells whether the typed values are those of a stored item, or the empty ones of a new item. */
  readonly isSame: (values: Values, item: Item | undefined) => boolean;

  /**
   * Gives the members of the request the values stand for, each in the form the server stores. Two values with the same
   * members say the same, however they were typed. What is typed and can be in no request yet is one more member, so it
   * counts as a difference. It is also asked for values that passed no check.
   */
  readonly requestOf: (values: Values) => unknown;

  /** Shows a stored item as its normal text, without its actions, for the choice after a conflict. */
  readonly savedText: (item: Item) => ReactNode;

  /**
   * Finishes what a field still holds apart from the values, such as a typed link address, before they are checked. The
   * field hands it over through `onChange` in the same step. `false` stops the save: the field says why. A form whose
   * fields hold nothing apart leaves it out.
   */
  readonly settle?: () => boolean;

  /**
   * Puts keyboard focus into the first field when the form opens, for a field that has to do more for it than an input.
   * A form whose first field is an input leaves it out.
   */
  readonly enter?: () => void;

  /** Checks the values before they are sent, and gives the error of each field that failed. */
  readonly check: (values: Values) => FieldErrorsOf<Field>;

  /** Gives the finished text of an error on a field, in the active language. */
  readonly errorText: (field: Field, error: FieldError, values: Values) => string;

  /** Sends the checked values as a new item. A form that only edits leaves it out. */
  readonly add?: (values: Values) => Promise<LibraryChange<Item>>;

  /**
   * Sends the checked values with the version of the stored item the user was shown. A form that needs two requests
   * hands over what the first one stored, before it sends the second one.
   */
  readonly edit: (values: Values, shown: Item, onStored: (item: Item) => void) => Promise<LibraryChange<Item>>;

  /** Names the place that takes focus after the save, from the answer of the server. */
  readonly savedPlace: (item: Item) => LibraryPlace;
}

/**
 * What the frame of a form needs: its message, its state and its actions.
 */
export interface ItemFormState {
  /** The form element. */
  readonly formRef: RefObject<HTMLFormElement | null>;

  /** The props of the form message. */
  readonly message: FormMessageProps;

  /** Whether a request of the form runs, so its buttons wait. */
  readonly isWaiting: boolean;

  /** Whether "Save" cannot be used, because the message asks for another answer first. */
  readonly isBlocked: boolean;

  /** The choice between the two texts of a conflict; nothing while there is none to make. */
  readonly choice: ConflictChoice | undefined;

  /** Answers a submit. */
  readonly onSubmit: () => void;

  /** Answers "Cancel". */
  readonly onCancel: () => void;
}

/**
 * What {@link useItemSave} gives a form: what its group of fields needs beside the inputs, and the frame.
 *
 * @typeParam Values - What the fields hold.
 * @typeParam Field - The fields.
 */
export interface ItemSave<Values, Field extends string> extends Pick<
  FieldGroupProps<Values, Field>,
  "values" | "lineOf" | "onChange"
> {
  /** What the frame of the form needs. */
  readonly form: ItemFormState;
}

/**
 * Where an open form stands. It is one value, so no two of these hold at once:
 *
 * - `open`: "Save" sends the form. It is so from the start and after every failure.
 * - `typedOn`: the same, after a save that stored less than what the fields hold, which the message says.
 * - `changed`: the item was changed elsewhere, `saved` is the one the user is shown, and the two choices stand.
 * - `gone`: what the form belongs to is gone, and only "Cancel" is left.
 * - `leaving`: "Cancel" of a gone item reads the library, and the form leaves with the answer.
 */
type FormStage<Item> =
  { readonly name: "open" | "typedOn" | "gone" | "leaving" } | { readonly name: "changed"; readonly saved: Item };

/**
 * What the fields of an open form hold.
 */
export interface TypedValues<Item, Values, Field extends string> {
  /** The stored item the form edits, as it was when the form opened or last saved it; nothing for a new one. */
  readonly opened: Item | undefined;

  /** Takes the stored item the form edits from now on. */
  readonly setOpened: (item: Item) => void;

  /**
   * Whether a save of `opened` ended without an answer. The server may hold what was sent then, so values that are
   * those of `opened` are not stored for sure. It is so until the form has another stored item.
   */
  readonly isUnsure: boolean;

  /** Says that a save ended without an answer. For a new item it changes nothing: there is no stored one. */
  readonly onUnanswered: () => void;

  /** The values. */
  readonly values: Values;

  /** Gives the values as they are at the moment, for an answer that arrives after more was typed. */
  readonly latest: () => Values;

  /** Takes a change of the fields. */
  readonly onChange: (change: Partial<Values>, changedFields: readonly Field[]) => void;

  /** The error lines of the fields. */
  readonly lines: ErrorLines<Field>;
}

/**
 * Keeps what the fields of a form hold, from the item the form was opened with, and shows their errors. It puts focus
 * in the first field when the form opens. A form that could send nothing does not open: its page fails.
 *
 * @param options - What the form tells of its kind of item.
 * @returns The item, the values, their change handler and the error lines.
 */
const useTypedValues = <Item, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
): TypedValues<Item, Values, Field> => {
  const { page, fields, inputs } = options;
  const [start, setStart] = useState(() => {
    const item = options.find(page.library, undefined);
    senderOf(options, item);
    return { opened: item, isUnsure: false };
  });
  const [values, setValues] = useState(() => options.valuesOf(start.opened));
  const latestRef = useRef(values);
  const lines = useErrorLines(fields, inputs, (field, error) => options.errorText(field, error, values));
  const enterFirst = useEffectEvent(options.enter ?? (() => inputs[fields[0]].current?.focus()));

  useEffect(() => {
    enterFirst();
  }, []);

  const onChange = (change: Partial<Values>, changedFields: readonly Field[]): void => {
    changedFields.forEach(lines.hide);
    latestRef.current = { ...latestRef.current, ...change };
    setValues(latestRef.current);
  };

  return {
    ...start,
    setOpened: (item) => {
      setStart({ opened: item, isUnsure: false });
    },
    onUnanswered: () => {
      setStart((last) => ({ ...last, isUnsure: last.opened !== undefined }));
    },
    values,
    latest: () => latestRef.current,
    onChange,
    lines,
  };
};

/**
 * Gives the ways a form closes: with no word and focus on a place of the page, with a result that is announced, and
 * after a change that was stored. When the library was not read after that one, the page itself says so. Focus moves
 * only when it was in the form, was lost, or is on a button of the page that waits for this save, so a press on it did
 * nothing. A user who went to another place while the save ran stays there.
 *
 * @param options - What the form tells of its kind of item.
 * @returns The three functions. The last one takes what to do when the page has the library.
 */
const useClosings = <Item, Values, Field extends string>(options: ItemSaveOptions<Item, Values, Field>) => {
  const { page } = options;
  const { t } = useTranslation("library");

  const leaveFor = (...places: readonly LibraryPlace[]): void => {
    const form = page.openPart.formRef.current?.element() ?? null;
    const isUserWaiting = isFocusWith(form) || page.focus.isOnWaitingButton();
    page.openPart.close();
    if (isUserWaiting) {
      page.focus.moveTo(...places);
    }
  };

  const finish = (item: Item, result: "added" | "saved" | "savedTextKept"): void => {
    page.announce(t(`announce.${result}`));
    leaveFor(options.savedPlace(item));
  };

  const showStored = (change: LibraryChange<Item>, onRead: (item: Item) => void): void => {
    if (change.kind === "savedNotRead") {
      page.onSavedNotRead();
    } else if (change.library.libraryId === page.library.libraryId) {
      onRead(change.item);
    }
  };

  return { leaveFor, finish, showStored };
};

/**
 * Keeps where an open form stands, and what it says of its item for that.
 *
 * @param options - What the form tells of its kind of item.
 * @param typed - What the fields hold.
 * @returns The stored item of a conflict, whether something is gone, whether the gone form leaves, whether the user
 * typed on, and three functions: one that sets the stage, one that takes an item that was stored before the whole form
 * is, and one that keeps the form as the one of the item that was stored.
 */
const useFormStage = <Item extends SavedItem, Values, Field extends string>(
  { page, part }: ItemSaveOptions<Item, Values, Field>,
  { setOpened }: TypedValues<Item, Values, Field>,
) => {
  const [stage, setStage] = useState<FormStage<Item>>({ name: "open" });
  const isLeaving = stage.name === "leaving";
  const isGone = page.isPartGone || isLeaving || stage.name === "gone";

  return {
    saved: stage.name === "changed" && !isGone ? stage.saved : undefined,
    isGone,
    isLeaving,
    isTypedOn: stage.name === "typedOn",
    setStage,
    onStored: (item: Item): void => {
      setOpened(item);
      setStage((last) => (last.name === "changed" ? { name: "changed", saved: item } : last));
    },
    stayWith: (item: Item): void => {
      setOpened(item);
      setStage({ name: "typedOn" });
      if (part.spot === "add") {
        page.openPart.become({ spot: "edit", kind: part.kind, id: item.id });
      }
    },
  };
};

/**
 * Gives what "Cancel" does when what the form belongs to is gone: it reads the library as the page does, and the form
 * leaves in the same step as what is gone. When that read fails, the page shows so in place of the
 * form. Without an answer and without a failure the form stays as it was, and "Cancel" tries again.
 *
 * @param options - What the form tells of its kind of item.
 * @param setStage - Sets where the form stands.
 * @returns The function.
 */
const useLeaveGone = <Item, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
  setStage: (stage: FormStage<Item>) => void,
) => {
  const { page, part } = options;
  const queryClient = useQueryClient();
  const { leaveFor } = useClosings(options);
  const isOnPage = useIsOnPage();

  return async (): Promise<void> => {
    setStage({ name: "leaving" });
    page.openPart.setIsWaiting(true);
    const library = await readPageLibrary(queryClient);
    if (library === undefined) {
      await new Promise<void>((resolve) => {
        notifyManager.schedule(resolve);
      });
      setStage({ name: "gone" });
      page.openPart.setIsWaiting(false);
    } else if (isOnPage() && library.libraryId === page.library.libraryId) {
      page.openPart.setIsWaiting(false);
      leaveFor(headingNear(page.library, library, page.formAt ?? part));
    }
  };
};

/**
 * Runs the save of a form and acts on how it ended: it closes the form, or keeps it as the one of the item that was
 * stored when the user typed on, or with the stored item of a conflict, or with nothing but "Cancel" when what it
 * belongs to is gone.
 *
 * The form acts before its request counts as ended, so the page never shows the form with an empty message in between.
 *
 * @param options - What the form tells of its kind of item.
 * @param typed - What the fields hold.
 * @returns The function that starts the save with the stored item the user was shown, its request, where the form
 * stands, and three ways to close it: with a result that is announced, with no word and focus on a place, and after
 * something was gone.
 */
const useSaveRun = <Item extends SavedItem, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
  typed: TypedValues<Item, Values, Field>,
) => {
  const { page, part, fields } = options;
  const { lines } = typed;
  const { t } = useTranslation("library");
  const queryClient = useQueryClient();
  const { problemText } = useLibraryTexts();
  const sendWith = useSend(options, typed);
  const { leaveFor, finish, showStored } = useClosings(options);
  const { setStage, onStored, stayWith, isLeaving, ...stands } = useFormStage(options, typed);
  const leaveGone = useLeaveGone(options, setStage);
  const { send, submit, isSending, message } = useFormRequest<Field, never>({
    fields,
    problemText,
    progressText: t("form.saving"),
    successText: () => "",
  });

  const actOn = (ending: SaveEnding<Item>, result: "added" | "saved"): void => {
    page.openPart.setIsWaiting(false);
    if (ending.name === "changed" || ending.name === "gone") {
      setStage(ending);
    } else if (ending.name === "same") {
      finish(ending.saved, result);
    } else if (ending.name === "stored") {
      showStored(ending.change, (item) => {
        if (ending.isTypedOn) {
          stayWith(item);
        } else {
          finish(item, result);
        }
      });
    }
  };
  const start = async (shown: Item | undefined): Promise<void> => {
    const result = part.spot === "add" && shown === undefined ? "added" : "saved";
    page.openPart.setIsWaiting(true);
    const outcome = await send(async () => {
      actOn(await sendWith(shown, onStored), result);
    });
    page.openPart.setIsWaiting(false);
    lines.showRefused(outcome);
    if (outcome?.kind === "failed") {
      typed.onUnanswered();
      void showStoredLibrary(queryClient);
    }
  };

  const reading: FormMessageProps = { status: { tone: "progress", text: t("load.loading") } };
  const request = {
    submit: (...[showErrors, onPassed]: Parameters<typeof submit>): void => {
      setStage({ name: "open" });
      submit(showErrors, onPassed);
    },
    isSending: isSending || isLeaving,
    message: isLeaving ? reading : message,
  };
  return { ...stands, start, request, finish, leaveFor, leaveGone };
};

/**
 * Gives what the buttons of a form do.
 *
 * @param options - What the form tells of its kind of item.
 * @param typed - What the fields hold.
 * @param run - The save of the form.
 * @param startAnswer - Starts a new answer in the message of the form.
 * @returns What a submit and "Cancel" do, and the choice after a conflict.
 */
const actionsOf = <Item extends SavedItem, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
  { opened, isUnsure, latest, lines }: TypedValues<Item, Values, Field>,
  { start, request, saved, isGone, finish, leaveFor, leaveGone }: ReturnType<typeof useSaveRun<Item, Values, Field>>,
  startAnswer: () => void,
): Pick<ItemFormState, "choice" | "onSubmit" | "onCancel"> => {
  const { part, settle = () => true } = options;

  const send = (shown: Item): void => {
    startAnswer();
    void start(shown);
  };
  const showErrors = (): boolean => lines.show(options.check(latest()));

  const onCancel = (): void => {
    if (request.isSending) {
      return;
    }
    if (isGone) {
      void leaveGone();
      return;
    }
    if (saved === undefined) {
      leaveFor(part, { ...part, spot: "edit" });
    } else {
      leaveFor(options.savedPlace(saved));
    }
  };
  const onSubmit = (): void => {
    if (request.isSending || isGone || saved !== undefined || !settle()) {
      return;
    }
    if (!isUnsure && opened !== undefined && options.isSame(latest(), opened)) {
      onCancel();
      return;
    }
    startAnswer();
    request.submit(showErrors, () => void start(opened));
  };
  const choiceOf = (item: Item): ConflictChoice => ({
    saved: options.savedText(item),
    onUseSaved: () => {
      if (!request.isSending) {
        finish(item, "savedTextKept");
      }
    },
    onSaveMine: () => {
      if (!request.isSending && settle() && !showErrors()) {
        send(item);
      }
    },
  });

  return { onSubmit, onCancel, choice: saved === undefined ? undefined : choiceOf(saved) };
};

/**
 * The one way an item of the library is saved, for every kind of item. The form takes the values and the version of the
 * stored item when it opens and keeps both, also when the library is read again under it. Nothing is sent while the
 * user types. A submit of the unchanged form of a stored item closes it as "Cancel" does and sends nothing. Every other
 * form is checked, an empty one of a new item too; a failed check shows its lines and sends nothing.
 *
 * While the form is changed the page holds it: see {@link useFormVoice}.
 *
 * While the save runs every button of the page waits and the fields can be changed. After a save that went well the
 * form stays until the library was read again; then it closes, the page shows what the server stored, the result is
 * announced and focus goes to the place the form names. When that read fails, the page says that the change is saved. A
 * field error of the server stands on its field. Every refusal and every failure keeps what was typed.
 *
 * When the fields hold something else by then than what was sent, the form stays and says that the later text is not
 * saved yet, and nothing is announced. It edits the stored item from then on, also the form of a new item, so the next
 * save sends an edit with the version that was just stored. "Cancel" drops only the later text.
 *
 * An item that was changed elsewhere is never written over unseen. The form shows the stored item beside the typed text
 * and two choices, and "Save" waits. "Use the saved text" closes the form. "Save mine over it" sends the typed text
 * with the version of the item that is shown, and no newer one: a change after that one is refused again and shown
 * again. The choices stay through every failure. When the stored item says what the form says, the form closes as after
 * a save.
 *
 * When the item is gone, or the job or the role a new item belongs to, the form says so and keeps its text, so the user
 * can copy it. It says so after a refusal, and as soon as a library was read that holds it no longer. "Save" waits for
 * good, and "Cancel" reads the library before the form leaves. See {@link useSend} for what a refusal means.
 *
 * A full list, a full library and too many changes have a text of their own. Every other refusal and every failure
 * shows the text of a failed request with its trace id. After each of them "Save" is the retry. After a failure the
 * change may be stored all the same, so the library is read again behind the form. "Save" does not wait for that read:
 * a press before it ends sends an add again, and the library can then hold the item twice. An edit is not taken for
 * unchanged any more, also when the first text is typed again: "Save" sends it, and a press elsewhere is held.
 *
 * When the session or the library that was read belongs to another account, nothing is said and no focus moves: the
 * page drops the form with everything else.
 *
 * @typeParam Item - A stored item.
 * @typeParam Values - What the fields hold.
 * @typeParam Field - The fields.
 * @param options - What the form tells of its kind of item.
 * @returns The values, the error lines, the change handler, and what the frame of the form needs.
 */
export const useItemSave = <Item extends SavedItem, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
): ItemSave<Values, Field> => {
  const { t } = useTranslation("library");
  const formRef = useRef<HTMLFormElement>(null);
  const typed = useTypedValues(options);
  const { opened, isUnsure, values, lines, onChange } = typed;
  const run = useSaveRun(options, typed);
  const goneKey = goneKeyOf(options.part);
  const { message, startAnswer } = useFormVoice({
    typedOnText: run.isTypedOn ? t("form.changedSince") : undefined,
    openPart: options.page.openPart,
    formRef,
    isChanged: isUnsure || !options.isSame(values, opened),
    request: run.request,
    changedText: run.saved === undefined ? undefined : t("conflict.changed"),
    goneText: run.isGone && goneKey !== undefined ? t(goneKey) : undefined,
  });

  return {
    values,
    lineOf: lines.lineOf,
    onChange,
    form: {
      formRef,
      message,
      isWaiting: run.request.isSending,
      isBlocked: run.isGone || run.saved !== undefined,
      ...actionsOf(options, typed, run, startAnswer),
    },
  };
};
