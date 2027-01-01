import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useImperativeHandle, useRef, useState } from "react";
import type { ReactNode, RefObject } from "react";
import {
  ApiHttpError,
  isSessionLostError,
  libraryQueryOptions,
  readLibraryAside,
  sessionQueryOptions,
  showStoredLibrary,
} from "@/api";
import type { LibraryChange, LibraryResponseDto } from "@/api";
import { useErrorLines, useFormRequest, useIsOnPage } from "@/shared/forms";
import type { ErrorLines, FieldError, FieldErrorsOf, FieldInputs } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import type { ConflictChoice } from "./conflict-block";
import type { FieldGroupProps } from "./item-values";
import type { LibraryFocus, LibraryPlace } from "./use-library-focus";
import type { OpenPart, OpenPartState } from "./use-open-part";

/**
 * What every part of the library page works with: the library, the one open thing, the focus and the announcements.
 */
export interface LibraryPage {
  /** The library on the page. */
  readonly library: LibraryResponseDto;

  /** The one form or question that is open. */
  readonly openPart: OpenPartState;

  /** The places that take keyboard focus. */
  readonly focus: LibraryFocus;

  /** Puts a finished text into the announcement region. */
  readonly announce: (text: string) => void;
}

/**
 * What a form tells {@link useItemSave} of its kind of item.
 *
 * @typeParam Item - A stored item, and what the server answers to its save.
 * @typeParam Values - What the fields hold, as the user typed it.
 * @typeParam Field - The fields, by the names of the members of the request body.
 */
export interface ItemSaveOptions<Item, Values, Field extends string> {
  /** The library page. */
  readonly page: LibraryPage;

  /** The form, by the name of the button that opened it. */
  readonly part: OpenPart;

  /** The fields in the order of the form. */
  readonly fields: readonly [Field, ...Field[]];

  /** The element of each field. */
  readonly inputs: FieldInputs<Field>;

  /** Finds the stored item of the form in a library; nothing for a new item. */
  readonly find: (library: LibraryResponseDto) => Item | undefined;

  /** Gives what the fields hold at first, for a stored item or for a new one. */
  readonly valuesOf: (item: Item | undefined) => Values;

  /** Tells whether the typed values are those of a stored item, or the empty ones of a new item. */
  readonly isSame: (values: Values, item: Item | undefined) => boolean;

  /**
   * Gives the members of the request the values stand for, each in the form the server stores. Two values with the same
   * members say the same, however they were typed. It is also asked for values that passed no check.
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

  /** Checks the values before they are sent, and gives the error of each field that failed. */
  readonly check: (values: Values) => FieldErrorsOf<Field>;

  /** Gives the finished text of an error on a field, in the active language. */
  readonly errorText: (field: Field, error: FieldError, values: Values) => string;

  /** Sends the checked values with the version the user saw; a new item has none. */
  readonly save: (values: Values, version: number | undefined) => Promise<LibraryChange<Item>>;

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
 * How a save ended that got an answer about its item:
 *
 * - `stored`: the server stored it.
 * - `same`: it was refused, and the stored item says what the form says, so nothing is left to choose.
 * - `changed`: it was refused, and the stored item says something else.
 * - `dropped`: the library is the one of another account, so the page drops the form with everything else.
 */
type SaveEnding<Item> =
  | { readonly name: "stored"; readonly change: LibraryChange<Item> }
  | { readonly name: "same" | "changed"; readonly saved: Item }
  | { readonly name: "dropped" };

/**
 * What the fields of an open form hold.
 */
interface TypedValues<Item, Values, Field extends string> {
  /** The stored item at the time the form opened; nothing for a new one. */
  readonly opened: Item | undefined;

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
 * in the first field when the form opens.
 *
 * @param options - What the form tells of its kind of item.
 * @returns The item, the values, their change handler and the error lines.
 */
const useTypedValues = <Item, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
): TypedValues<Item, Values, Field> => {
  const { page, fields, inputs } = options;
  const [opened] = useState(() => options.find(page.library));
  const [values, setValues] = useState(() => options.valuesOf(opened));
  const latestRef = useRef(values);
  const lines = useErrorLines(fields, inputs, (field, error) => options.errorText(field, error, values));
  const firstInputRef = inputs[fields[0]];

  useEffect(() => {
    firstInputRef.current?.focus();
  }, [firstInputRef]);

  const onChange = (change: Partial<Values>, changedFields: readonly Field[]): void => {
    changedFields.forEach(lines.hide);
    latestRef.current = { ...latestRef.current, ...change };
    setValues(latestRef.current);
  };

  return { opened, values, latest: () => latestRef.current, onChange, lines };
};

/**
 * Gives the function that sends a form and finds out what a refusal means before anything is said about the item. After
 * the answer that the item was changed, the library is read aside, so a read that fails takes nothing from the page,
 * and an answer is put on the page. While it is read the form still runs. An answer with the library of another account
 * goes to the page too, which then drops everything.
 *
 * Every other refusal, every failure and a failed read reject with their error, which the message of the form shows.
 *
 * @param options - What the form tells of its kind of item.
 * @param latest - Gives the values as they are at the moment.
 * @returns The function; it takes the version of the stored item the user was shown, and a new item has none.
 */
const useSend = <Item, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
  latest: () => Values,
) => {
  const { libraryId } = options.page.library;
  const queryClient = useQueryClient();
  const isOnPage = useIsOnPage();

  const readStored = async (): Promise<LibraryResponseDto> => {
    const library = await readLibraryAside(queryClient).catch(async (error: unknown) => {
      if (isSessionLostError(error)) {
        await queryClient.query(sessionQueryOptions()).catch(() => undefined);
      }
      throw error;
    });
    if (isOnPage()) {
      queryClient.setQueryData(libraryQueryOptions().queryKey, library);
    }
    return library;
  };

  const textOf = (values: Values): string => JSON.stringify(options.requestOf(values));

  const endingOf = async (error: unknown): Promise<SaveEnding<Item>> => {
    if (!(error instanceof ApiHttpError) || error.code !== "ItemChanged") {
      throw error;
    }
    const library = await readStored();
    if (library.libraryId !== libraryId) {
      return { name: "dropped" };
    }
    const saved = options.find(library);
    if (saved === undefined) {
      throw error;
    }
    return { name: textOf(latest()) === textOf(options.valuesOf(saved)) ? "same" : "changed", saved };
  };

  return (version: number | undefined): Promise<SaveEnding<Item>> =>
    options
      .save(latest(), version)
      .then((change): SaveEnding<Item> => ({ name: "stored", change }))
      .catch(endingOf);
};

/**
 * What {@link useFormVoice} needs of the form.
 */
interface FormVoiceOptions {
  /** What is open on the page. */
  readonly openPart: OpenPartState;

  /** The form element. */
  readonly formRef: ItemFormState["formRef"];

  /** Whether a field holds something else than when the form opened. */
  readonly isChanged: boolean;

  /** The request of the form: whether it runs, and its message. */
  readonly request: { readonly isSending: boolean; readonly message: FormMessageProps };

  /** The text that says why "Save" cannot be used and stays until the user has answered it; nothing while it can. */
  readonly blockedText: string | undefined;
}

/**
 * Says everything the message of a form says, one thing at a time, and lets the page hold a changed form. While the
 * request runs it is the progress text. After it, it is the text of a failure, else the one that says why "Save"
 * cannot be used.
 *
 * For a press elsewhere, a link or "Back" the message says that the text is not saved yet, in place of what it said
 * before, and is scrolled into view; focus goes to "Save". While "Save" cannot be used the message stays and is said
 * again instead, and focus goes to "Cancel". While the request runs such a press changes no text. Every answer and
 * every held press is a new alert, so the same text twice is read twice.
 *
 * @param options - What the form is and says.
 * @returns The message of the form, and the function that starts a new answer.
 */
const useFormVoice = ({ openPart, formRef, isChanged, request, blockedText }: FormVoiceOptions) => {
  const { t } = useTranslation("library");
  const [said, setSaid] = useState({ count: 0, isHeld: false });
  const isBlocked = blockedText !== undefined;

  useImperativeHandle(openPart.formRef, () => ({
    isChanged: () => isChanged || isBlocked,
    sayFinishFirst: () => {
      if (!request.isSending) {
        setSaid(({ count }) => ({ count: count + 1, isHeld: true }));
      }
    },
    focusTarget: () =>
      formRef.current?.querySelector<HTMLElement>(`button[type='submit']${isBlocked ? " + button" : ""}`) ?? null,
  }));

  useEffect(() => {
    if (said.isHeld) {
      const alerts = formRef.current?.querySelectorAll("[role='alert']") ?? [];
      [...alerts].at(-1)?.scrollIntoView({ block: "nearest" });
    }
  }, [formRef, said]);

  const problemNow = (): FormMessageProps["problem"] => {
    const own = said.isHeld && !isBlocked ? t("form.finishFirst") : undefined;
    const { problem = blockedText === undefined ? undefined : { text: blockedText } } = request.message;
    const shown = own === undefined ? problem : { text: own };
    return shown && { ...shown, alertKey: said.count };
  };
  const problem = request.isSending ? undefined : problemNow();

  return {
    message: problem === undefined ? request.message : { problem },
    startAnswer: () => {
      setSaid(({ count }) => ({ count: count + 1, isHeld: false }));
    },
  };
};

/**
 * Runs the save of a form and acts on how it ended: it closes the form, or keeps it with the stored item of a conflict.
 *
 * @param options - What the form tells of its kind of item.
 * @param typed - What the fields hold.
 * @returns The function that starts the save with the version of the stored item the user was shown, its request, the
 * stored item of a conflict, the function that keeps that item and drops the typed text, and the function that closes
 * the form and moves focus to a place.
 */
const useSaveRun = <Item extends { readonly version: number }, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
  { opened, latest, lines }: TypedValues<Item, Values, Field>,
) => {
  const { page, part, fields } = options;
  const { t } = useTranslation("library");
  const queryClient = useQueryClient();
  const sendWith = useSend(options, latest);
  const [saved, setSaved] = useState<Item>();
  const request = useFormRequest<Field, never>({
    fields,
    problemText: () => undefined,
    progressText: t("form.saving"),
    successText: () => "",
  });

  const isWanted = (library: LibraryResponseDto): boolean =>
    opened === undefined || library.libraryId !== page.library.libraryId || options.find(library) !== undefined;

  const leaveFor = (place: LibraryPlace): void => {
    page.openPart.close();
    page.focus.moveTo(place);
  };

  const finish = (item: Item, result: "added" | "saved" | "savedTextKept"): void => {
    page.announce(t(`announce.${result}`));
    leaveFor(options.savedPlace(item));
  };

  const start = async (version: number | undefined): Promise<void> => {
    const result = part.spot === "add" && version === undefined ? "added" : "saved";
    page.openPart.setIsWaiting(true);
    const outcome = await request.send(() => sendWith(version));
    page.openPart.setIsWaiting(false);
    lines.showRefused(outcome);
    if (outcome?.kind === "failed") {
      void showStoredLibrary(queryClient, isWanted);
    }
    const ending = outcome?.kind === "ok" ? outcome.data : undefined;
    if (ending?.name === "changed") {
      setSaved(ending.saved);
    } else if (ending?.name === "same") {
      finish(ending.saved, result);
    } else if (ending?.name === "stored" && ending.change.kind === "saved") {
      if (ending.change.library.libraryId === page.library.libraryId) {
        finish(ending.change.item, result);
      }
    }
  };

  const keepSaved = (item: Item): void => {
    finish(item, "savedTextKept");
  };

  return { start, request, saved, keepSaved, leaveFor };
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
const actionsOf = <Item extends { readonly version: number }, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
  { opened, latest, lines }: TypedValues<Item, Values, Field>,
  { start, request, saved, keepSaved, leaveFor }: ReturnType<typeof useSaveRun<Item, Values, Field>>,
  startAnswer: () => void,
): Pick<ItemFormState, "choice" | "onSubmit" | "onCancel"> => {
  const { part } = options;

  const send = (version: number | undefined): void => {
    startAnswer();
    void start(version);
  };
  const showErrors = (): boolean => lines.show(options.check(latest()));

  const onCancel = (): void => {
    if (!request.isSending) {
      leaveFor(saved === undefined ? part : options.savedPlace(saved));
    }
  };
  const onSubmit = (): void => {
    if (request.isSending || saved !== undefined) {
      return;
    }
    if (opened !== undefined && options.isSame(latest(), opened)) {
      onCancel();
      return;
    }
    startAnswer();
    request.submit(showErrors, () => void start(opened?.version));
  };
  const choiceOf = (item: Item): ConflictChoice => ({
    saved: options.savedText(item),
    onUseSaved: () => {
      if (!request.isSending) {
        keepSaved(item);
      }
    },
    onSaveMine: () => {
      if (!request.isSending && !showErrors()) {
        send(item.version);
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
 * announced and focus goes to the place the form names. A field error of the server stands on its field. Every refusal
 * and every failure keeps what was typed.
 *
 * An item that was changed elsewhere is never written over unseen. The form shows the stored item beside the typed text
 * and two choices, and "Save" waits. "Use the saved text" closes the form. "Save mine over it" sends the typed text
 * with the version of the item that is shown, and no newer one: a change after that one is refused again and shown
 * again. The choices stay through every failure. When the stored item says what the form says, the form closes as after
 * a save.
 *
 * Every other refusal and every failure shows the text of a failed request with its trace id, and "Save" is the retry.
 * After a failure the change may be stored all the same, so the library is read again behind the form: the user sees a
 * first item before an add is sent twice. A library without the item of the form stays off the page while the form is
 * open.
 *
 * When the library that was read belongs to another account, nothing is said and no focus moves: the page drops the
 * form with everything else.
 *
 * @typeParam Item - A stored item.
 * @typeParam Values - What the fields hold.
 * @typeParam Field - The fields.
 * @param options - What the form tells of its kind of item.
 * @returns The values, the error lines, the change handler, and what the frame of the form needs.
 */
export const useItemSave = <Item extends { readonly version: number }, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
): ItemSave<Values, Field> => {
  const { t } = useTranslation("library");
  const formRef = useRef<HTMLFormElement>(null);
  const typed = useTypedValues(options);
  const { opened, values, lines, onChange } = typed;
  const run = useSaveRun(options, typed);
  const isBlocked = run.saved !== undefined;
  const { message, startAnswer } = useFormVoice({
    openPart: options.page.openPart,
    formRef,
    isChanged: !options.isSame(values, opened),
    request: run.request,
    blockedText: isBlocked ? t("conflict.changed") : undefined,
  });

  return {
    values,
    lineOf: lines.lineOf,
    onChange,
    form: {
      formRef,
      message,
      isWaiting: run.request.isSending,
      isBlocked,
      ...actionsOf(options, typed, run, startAnswer),
    },
  };
};
