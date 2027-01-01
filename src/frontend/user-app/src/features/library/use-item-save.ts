import { useQueryClient } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { useEffect, useImperativeHandle, useRef, useState } from "react";
import type { ReactNode, RefObject } from "react";
import {
  ApiHttpError,
  libraryQueryOptions,
  markSessionStale,
  readStoredLibrary,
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
import { useLibraryTexts } from "./library-texts";
import type { LibraryFocus, LibraryPlace } from "./use-library-focus";
import { headingNear } from "./library-rows";
import type { ListMoves } from "./use-list-moves";
import type { OpenPart, OpenPartState } from "./use-open-part";

/**
 * What every part of the library page works with: the library, the one open thing, the focus and the announcements.
 */
export interface LibraryPage {
  /** The library on the page. While a form is open it holds the item of the form, or what a new item belongs to. */
  readonly library: LibraryResponseDto;

  /** Whether the library that was read last holds that no longer. It waits until the form is closed. */
  readonly isPartGone: boolean;

  /** The one form or question that is open. */
  readonly openPart: OpenPartState;

  /** The places that take keyboard focus. */
  readonly focus: LibraryFocus;

  /** The moves of every list. */
  readonly moves: ListMoves;

  /** Puts a finished text into the announcement region. */
  readonly announce: (text: string) => void;

  /** Says that a change was stored and the library could not be read after it, so the page shows no library. */
  readonly onSavedNotRead: () => void;
}

/**
 * What every part of the page is given.
 */
export interface PagePartProps {
  /** The library page. */
  readonly page: LibraryPage;
}

/**
 * What every form and every question of the page is given.
 */
export interface OpenItemProps extends PagePartProps {
  /** The form or the question, by the name of the button that opened it. */
  readonly part: OpenPart;
}

/**
 * What the form of an item that belongs to another one is given: a role of a job, a bullet of a role.
 */
export interface OwnedItemProps extends OpenItemProps {
  /** The form, with the id of the item, or for a new item with the one of what it belongs to. */
  readonly part: OpenPart & { readonly id: string };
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
 * - `gone`: it was refused, because the item, or the job or the role a new item belongs to, is there no longer.
 * - `dropped`: the browser is signed in to another account or to none, so the page drops the form with everything else.
 */
type SaveEnding<Item> =
  | { readonly name: "stored"; readonly change: LibraryChange<Item> }
  | { readonly name: "same"; readonly saved: Item }
  | { readonly name: "changed"; readonly saved: Item }
  | { readonly name: "gone" }
  | { readonly name: "dropped" };

/**
 * Where an open form stands. It is one value, so no two of these hold at once:
 *
 * - `open`: "Save" sends the form. It is so from the start and after every failure.
 * - `changed`: the item was changed elsewhere, `saved` is the one the user is shown, and the two choices stand.
 * - `gone`: what the form belongs to is gone, and only "Cancel" is left.
 * - `leaving`: "Cancel" of a gone item reads the library, and the form leaves with the answer.
 */
type FormStage<Item> =
  { readonly name: "open" | "gone" | "leaving" } | { readonly name: "changed"; readonly saved: Item };

/**
 * Names the text that says what is gone for a form. The profile, a new contact and a new job belong to nothing that can
 * be deleted, so there is none for them.
 */
const goneKeyOf = ({ spot, kind, id }: OpenPart): "gone.parent" | "gone.item" | undefined => {
  if (spot === "add") {
    return id === undefined ? undefined : "gone.parent";
  }
  return kind === "profile" ? undefined : "gone.item";
};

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
 * Gives the function that sends a form and finds out what a refusal means before anything is said about the item. While
 * it asks, the form still runs.
 *
 * - The item was changed: the library is read aside, so a read that fails takes nothing from the page, and an answer is
 *   put on the page. An answer with the library of another account goes to the page too, which then drops everything.
 * - Something was not found: that is so as well when the browser is signed in to another account, so the session is
 *   asked first. Only for the same account the item is gone. A session that cannot be read counts as the same account.
 *
 * A form that can name nothing that is gone, every other refusal, every failure and a failed read reject with their
 * error, which the message of the form shows.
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

  const goneOr = (error: unknown): SaveEnding<Item> => {
    if (goneKeyOf(options.part) === undefined) {
      throw error;
    }
    return { name: "gone" };
  };
  const textOf = (values: Values): string => JSON.stringify(options.requestOf(values));
  const accountNow = () => queryClient.getQueryData(sessionQueryOptions().queryKey)?.email;

  const changedEnding = async (error: unknown): Promise<SaveEnding<Item>> => {
    const library = await readStoredLibrary(queryClient);
    if (library.libraryId !== libraryId) {
      return { name: "dropped" };
    }
    const saved = options.find(library);
    return saved === undefined
      ? goneOr(error)
      : { name: textOf(latest()) === textOf(options.valuesOf(saved)) ? "same" : "changed", saved };
  };
  const missingEnding = async (error: unknown): Promise<SaveEnding<Item>> => {
    const account = accountNow();
    await markSessionStale(queryClient);
    return accountNow() === account ? goneOr(error) : { name: "dropped" };
  };

  return (version: number | undefined): Promise<SaveEnding<Item>> =>
    options
      .save(latest(), version)
      .then((change): SaveEnding<Item> => ({ name: "stored", change }))
      .catch((error: unknown) => {
        const code = error instanceof ApiHttpError ? error.code : undefined;
        if (code === "ItemChanged") {
          return changedEnding(error);
        }
        if (code === "NotFound") {
          return missingEnding(error);
        }
        throw error;
      });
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

  /** The text that asks for one of the two choices after a conflict; nothing while there is none to make. */
  readonly changedText: string | undefined;

  /** The text that says what is gone; nothing while nothing is. */
  readonly goneText: string | undefined;
}

/**
 * Says everything the message of a form says, one thing at a time, and lets the page hold a changed form. While the
 * request runs it is the progress text. After it, it is the text that something is gone, else the text of a failure,
 * else the one that asks for a choice.
 *
 * For a press elsewhere, a link or "Back" the message says that the text is not saved yet, in place of what it said
 * before, and is scrolled into view; focus goes to "Save". While "Save" cannot be used the message stays and is said
 * again instead, and focus goes to "Cancel". While the request runs such a press changes no text. Every answer and
 * every held press is a new alert, so the same text twice is read twice.
 *
 * When something is gone, the two choices leave. Focus that was on one of them goes to "Save".
 *
 * @param options - What the form is and says.
 * @returns The message of the form, and the function that starts a new answer.
 */
const useFormVoice = ({ openPart, formRef, isChanged, request, changedText, goneText }: FormVoiceOptions) => {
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
    if (said.isHeld) {
      const alerts = formRef.current?.querySelectorAll("[role='alert']") ?? [];
      [...alerts].at(-1)?.scrollIntoView({ block: "nearest" });
    }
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

  return {
    message: problem === undefined ? request.message : { problem },
    startAnswer: () => {
      setSaid(({ count }) => ({ count: count + 1, isHeld: false }));
    },
  };
};

/**
 * Reads the library of the page again, and not aside: when the read fails, the page shows that and no library.
 *
 * @param queryClient - The query client of the app.
 * @returns The library, or nothing when it could not be read.
 */
const readPage = async (queryClient: QueryClient): Promise<LibraryResponseDto | undefined> => {
  const { queryKey } = libraryQueryOptions();
  await queryClient.refetchQueries({ queryKey, exact: true, type: "active" });
  const state = queryClient.getQueryState(queryKey);
  return state?.status === "success" ? state.data : undefined;
};

/**
 * Gives the ways a form closes: with no word and focus on a place of the page, with a result that is announced, and
 * after a change that was stored. When the library was not read after that one, the page itself says so.
 *
 * @param options - What the form tells of its kind of item.
 * @returns The three functions.
 */
const useClosings = <Item, Values, Field extends string>(options: ItemSaveOptions<Item, Values, Field>) => {
  const { page } = options;
  const { t } = useTranslation("library");

  const leaveFor = (place: LibraryPlace): void => {
    page.openPart.close();
    page.focus.moveTo(place);
  };

  const finish = (item: Item, result: "added" | "saved" | "savedTextKept"): void => {
    page.announce(t(`announce.${result}`));
    leaveFor(options.savedPlace(item));
  };

  const showStored = (change: LibraryChange<Item>, result: "added" | "saved"): void => {
    if (change.kind === "savedNotRead") {
      page.onSavedNotRead();
    } else if (change.library.libraryId === page.library.libraryId) {
      finish(change.item, result);
    }
  };

  return { leaveFor, finish, showStored };
};

/**
 * Runs the save of a form and acts on how it ended: it closes the form, or keeps it with the stored item of a conflict,
 * or with nothing but "Cancel" when what it belongs to is gone. That "Cancel" reads the library as the page does, and
 * the form leaves in the same step as what is gone. When that read fails, the page shows so in place of the form.
 *
 * @param options - What the form tells of its kind of item.
 * @param typed - What the fields hold.
 * @returns The function that starts the save with the version of the stored item the user was shown, its request, the
 * stored item of a conflict, whether something is gone, and three ways to close the form: with a result that is
 * announced, with no word and focus on a place, and after something was gone.
 */
const useSaveRun = <Item extends { readonly version: number }, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
  { latest, lines }: TypedValues<Item, Values, Field>,
) => {
  const { page, part, fields } = options;
  const { t } = useTranslation("library");
  const queryClient = useQueryClient();
  const { problemText } = useLibraryTexts();
  const sendWith = useSend(options, latest);
  const { leaveFor, finish, showStored } = useClosings(options);
  const isOnPage = useIsOnPage();
  const [stage, setStage] = useState<FormStage<Item>>({ name: "open" });
  const isLeaving = stage.name === "leaving";
  const isGone = page.isPartGone || isLeaving || stage.name === "gone";
  const saved = stage.name === "changed" && !isGone ? stage.saved : undefined;
  const { send, submit, isSending, message } = useFormRequest<Field, never>({
    fields,
    problemText,
    progressText: t("form.saving"),
    successText: () => "",
  });

  const start = async (version: number | undefined): Promise<void> => {
    const result = part.spot === "add" && version === undefined ? "added" : "saved";
    page.openPart.setIsWaiting(true);
    const outcome = await send(() => sendWith(version));
    page.openPart.setIsWaiting(false);
    lines.showRefused(outcome);
    if (outcome?.kind === "failed") {
      void showStoredLibrary(queryClient);
    }
    const ending = outcome?.kind === "ok" ? outcome.data : undefined;
    if (ending?.name === "changed" || ending?.name === "gone") {
      setStage(ending);
    } else if (ending?.name === "same") {
      finish(ending.saved, result);
    } else if (ending?.name === "stored") {
      showStored(ending.change, result);
    }
  };

  const leaveGone = async (): Promise<void> => {
    setStage({ name: "leaving" });
    page.openPart.setIsWaiting(true);
    const library = await readPage(queryClient);
    if (isOnPage() && library?.libraryId === page.library.libraryId) {
      page.openPart.setIsWaiting(false);
      leaveFor(headingNear(page.library, library, part));
    }
  };

  const reading: FormMessageProps = { status: { tone: "progress", text: t("load.loading") } };
  const request = { submit, isSending: isSending || isLeaving, message: isLeaving ? reading : message };
  return { start, request, saved, isGone, finish, leaveFor, leaveGone };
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
  { start, request, saved, isGone, finish, leaveFor, leaveGone }: ReturnType<typeof useSaveRun<Item, Values, Field>>,
  startAnswer: () => void,
): Pick<ItemFormState, "choice" | "onSubmit" | "onCancel"> => {
  const { part, settle = () => true } = options;

  const send = (version: number | undefined): void => {
    startAnswer();
    void start(version);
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
    leaveFor(saved === undefined ? part : options.savedPlace(saved));
  };
  const onSubmit = (): void => {
    if (request.isSending || isGone || saved !== undefined || !settle()) {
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
        finish(item, "savedTextKept");
      }
    },
    onSaveMine: () => {
      if (!request.isSending && settle() && !showErrors()) {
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
 * announced and focus goes to the place the form names. When that read fails, the page says that the change is saved. A
 * field error of the server stands on its field. Every refusal and every failure keeps what was typed.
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
 * change may be stored all the same, so the library is read again behind the form: the user sees a first item before an
 * add is sent twice.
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
export const useItemSave = <Item extends { readonly version: number }, Values, Field extends string>(
  options: ItemSaveOptions<Item, Values, Field>,
): ItemSave<Values, Field> => {
  const { t } = useTranslation("library");
  const formRef = useRef<HTMLFormElement>(null);
  const typed = useTypedValues(options);
  const { opened, values, lines, onChange } = typed;
  const run = useSaveRun(options, typed);
  const goneKey = goneKeyOf(options.part);
  const { message, startAnswer } = useFormVoice({
    openPart: options.page.openPart,
    formRef,
    isChanged: !options.isSame(values, opened),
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
