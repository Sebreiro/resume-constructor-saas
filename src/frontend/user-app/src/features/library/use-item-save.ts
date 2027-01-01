import { useEffect, useRef, useState } from "react";
import type { RefObject } from "react";
import type { LibraryChange, LibraryResponseDto } from "@/api";
import { useErrorLines, useFormRequest } from "@/shared/forms";
import type { ErrorLines, FieldError, FieldErrorsOf, FieldInputs } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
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

  /** Whether the save runs. */
  readonly isSaving: boolean;

  /** Answers a submit. */
  readonly onSubmit: () => void;

  /** Answers "Cancel". */
  readonly onCancel: () => void;
}

/**
 * What {@link useItemSave} gives a form.
 *
 * @typeParam Values - What the fields hold.
 * @typeParam Field - The fields.
 */
export interface ItemSave<Values, Field extends string> {
  /** What the fields hold now. */
  readonly values: Values;

  /** Gives the error line of a field as the props of its shared field. */
  readonly lineOf: ErrorLines<Field>["lineOf"];

  /** Takes changed values, and removes the error lines that no longer hold. */
  readonly onChange: (change: Partial<Values>, changedFields: readonly Field[]) => void;

  /** What the frame of the form needs. */
  readonly form: ItemFormState;
}

/**
 * Keeps what the fields of a form hold, from the item the form was opened with, and shows their errors. It puts focus
 * in the first field when the form opens.
 *
 * @param options - What the form tells of its kind of item.
 * @returns The item at the time the form opened, the values, their change handler and the error lines.
 */
const useTypedValues = <Item, Values, Field extends string>(options: ItemSaveOptions<Item, Values, Field>) => {
  const { page, fields, inputs } = options;
  const [opened] = useState(() => options.find(page.library));
  const [values, setValues] = useState(() => options.valuesOf(opened));
  const lines = useErrorLines(fields, inputs, (field, error) => options.errorText(field, error, values));
  const firstInputRef = inputs[fields[0]];

  useEffect(() => {
    firstInputRef.current?.focus();
  }, [firstInputRef]);

  const onChange = (change: Partial<Values>, changedFields: readonly Field[]): void => {
    changedFields.forEach(lines.hide);
    setValues((last) => ({ ...last, ...change }));
  };

  return { opened, values, onChange, lines };
};

/**
 * The one way an item of the library is saved, for every kind of item. The form takes the values and the version of the
 * stored item when it opens and keeps both, also when the library is read again under it. Nothing is sent while the
 * user types. A submit of an unchanged form closes it as "Cancel" does and sends nothing. A changed one is checked; a
 * failed check shows its lines and sends nothing.
 *
 * While the save runs every button of the page waits and the fields can be changed. After a save that went well the
 * form stays until the library was read again; then it closes, the page shows what the server stored, the result is
 * announced and focus goes to the place the form names. A field error of the server stands on its field. Every other
 * refusal and every failure keeps the form as it is, with the text of a failed request and its trace id.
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
  const { page, part, fields } = options;
  const { t } = useTranslation("library");
  const formRef = useRef<HTMLFormElement>(null);
  const { opened, values, onChange, lines } = useTypedValues(options);
  const request = useFormRequest<Field, never>({
    fields,
    problemText: () => undefined,
    progressText: t("form.saving"),
    successText: () => "",
  });

  const leaveFor = (place: LibraryPlace): void => {
    page.openPart.close();
    page.focus.moveTo(place);
  };

  const start = async (): Promise<void> => {
    page.openPart.setIsWaiting(true);
    const outcome = await request.send(() => options.save(values, opened?.version));
    page.openPart.setIsWaiting(false);
    lines.showRefused(outcome);
    const change = outcome?.kind === "ok" ? outcome.data : undefined;
    if (change?.kind === "saved" && change.library.libraryId === page.library.libraryId) {
      page.announce(t(part.spot === "add" ? "announce.added" : "announce.saved"));
      leaveFor(options.savedPlace(change.item));
    }
  };

  const onCancel = (): void => {
    if (!request.isSending) {
      leaveFor(part);
    }
  };

  const onSubmit = (): void => {
    if (options.isSame(values, opened)) {
      onCancel();
      return;
    }
    request.submit(
      () => lines.show(options.check(values)),
      () => void start(),
    );
  };

  return {
    values,
    lineOf: lines.lineOf,
    onChange,
    form: { formRef, message: request.message, isSaving: request.isSending, onSubmit, onCancel },
  };
};
