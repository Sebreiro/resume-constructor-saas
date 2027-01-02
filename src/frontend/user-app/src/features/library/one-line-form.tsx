import { useRef } from "react";
import type { ReactNode, RefObject } from "react";
import type { LibraryChange } from "@/api";
import type { ErrorLineProps } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { TextField } from "@/shared/ui";
import { checkRequiredLine, errorsOf } from "./field-rules";
import { lineTexts, useFieldErrorText } from "./field-texts";
import type { ItemKind, LibraryTextKey, StoredItem } from "./item-kind";
import { toSingleLine } from "./item-values";
import { KindForm } from "./kind-form";
import { libraryLimits } from "./library-limits";
import type { OpenItemProps } from "./library-page";
import styles from "./work-part.module.css";

/**
 * The props of {@link LineField}.
 */
export interface LineFieldProps {
  /** The text of the label. */
  readonly label: string;

  /** The text of the hint; no hint when absent. */
  readonly hint?: string | undefined;

  /** Whether the field has to be filled. */
  readonly isRequired: boolean;

  /** What the field holds. */
  readonly text: string;

  /** The element of the field. */
  readonly inputRef: RefObject<HTMLInputElement | null>;

  /** The error line of the field. */
  readonly line: ErrorLineProps;

  /** Called with what the field holds after a change. */
  readonly onType: (text: string) => void;
}

/**
 * A field for a name, a title or another text on one line. It does not limit what can be typed or pasted: the check
 * says when a text is too long.
 *
 * @param props - The label, the hint, the text, the element, the error line and the change handler.
 * @returns The field.
 */
export const LineField = ({ isRequired, text, inputRef, line, onType, ...texts }: LineFieldProps) => (
  <TextField
    {...texts}
    {...line}
    ref={inputRef}
    required={isRequired}
    autoComplete="off"
    value={text}
    onChange={({ target }) => {
      onType(target.value);
    }}
  />
);

/**
 * What the form holds, as the user typed it.
 */
interface LineValues {
  readonly text: string;
}

/**
 * The two requests of the form. Each is given the text as the server stores it.
 *
 * @typeParam Item - A stored item.
 */
export interface LineCalls<Item> {
  /** Sends the text as a new item of what has the id: the parent of the item, or the library. */
  readonly add: (text: string, ownerId: string) => Promise<LibraryChange<Item>>;

  /** Sends the text with the version of the stored item the user was shown. */
  readonly edit: (text: string, shown: Item) => Promise<LibraryChange<Item>>;
}

/**
 * What the form of a kind whose items are one line of text has of its own.
 *
 * @typeParam Item - A stored item.
 * @typeParam Field - The name of the line in the request body.
 */
export interface OneLineKind<Item extends StoredItem, Field extends string> extends Pick<
  ItemKind<Item, LineValues, Field>,
  "place" | "newTitle" | "editTitle" | "isHeaded"
> {
  /** The name of the line in the request body. */
  readonly field: Field;

  /** Puts a value under that name, as in `(name) => ({ name })`. */
  readonly named: <Value>(value: Value) => Readonly<Record<Field, Value>>;

  /** Gives the stored line. */
  readonly textOf: (item: Item) => string;

  /** The key of its label. */
  readonly label: LibraryTextKey;

  /** The key of its hint; no hint when absent. */
  readonly hint?: LibraryTextKey;

  /** The name of the error text for an empty line. */
  readonly required: Parameters<typeof lineTexts>[0];

  /** Shows the stored line for the choice after a conflict; as a heading in bold words when absent. */
  readonly savedText?: (text: string) => ReactNode;

  /** Gives the two requests. */
  readonly useLineCalls: () => LineCalls<Item>;
}

const boldName = (text: string): ReactNode => (
  <p className={styles["name"]} dir="auto">
    {text}
  </p>
);

const lineKindOf = <Item extends StoredItem, Field extends string>(
  own: OneLineKind<Item, Field>,
): ItemKind<Item, LineValues, Field> => {
  const { field, named, textOf, label, hint, required, savedText = boldName, useLineCalls, ...places } = own;
  const storedIn = (item: Item | undefined): string => (item === undefined ? "" : textOf(item));
  const texts = named(lineTexts(required));

  return {
    ...places,
    fields: [field],
    valuesOf: (item) => ({ text: storedIn(item) }),
    isSame: ({ text }, item) => text === storedIn(item),
    requestOf: ({ text }) => toSingleLine(text),
    check: ({ text }) => errorsOf<Field>(named(checkRequiredLine(text, libraryLimits.name))),
    savedText: (item) => savedText(textOf(item)),
    useErrorText: () => useFieldErrorText<Field, LineValues>(texts),
    useCalls: () => {
      const { add, edit } = useLineCalls();
      return {
        add: ({ text }, ownerId) => add(toSingleLine(text), ownerId),
        edit: ({ text }, shown) => edit(toSingleLine(text), shown),
      };
    },
    useFields: () => {
      const { t } = useTranslation("library");
      const inputRef = useRef<HTMLInputElement>(null);
      return {
        inputs: named(inputRef),
        draw: ({ values: { text }, lineOf, onChange }) => (
          <LineField
            label={t(label)}
            hint={hint && t(hint)}
            isRequired
            text={text}
            inputRef={inputRef}
            line={lineOf(field)}
            onType={(typed) => {
              onChange({ text: typed }, [field]);
            }}
          />
        ),
      };
    },
  };
};

/**
 * Makes the form of a kind whose items are one line of text that has to be there: a skill group, a skill or an own
 * section. It is called once for each kind, at the top level of its file.
 *
 * @typeParam Item - A stored item.
 * @typeParam Field - The name of the line in the request body.
 * @param own - What the kind has of its own.
 * @returns The form, for a new item and for a stored one.
 */
export const oneLineForm = <Item extends StoredItem, Field extends string>(own: OneLineKind<Item, Field>) => {
  const kind = lineKindOf(own);
  const OneLineForm = (props: OpenItemProps) => <KindForm {...props} kind={kind} />;
  return OneLineForm;
};
