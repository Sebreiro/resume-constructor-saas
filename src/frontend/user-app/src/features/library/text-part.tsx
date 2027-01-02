import { useRef } from "react";
import type { RefObject } from "react";
import type { TextRunRequestDto, TextRunResponseDto } from "@/api";
import { FormattedTextField, haveSameText, toCanonicalRuns } from "@/shared/formatted-text";
import type { FormattedTextHandle, TextRun } from "@/shared/formatted-text";
import { toTextRuns } from "@/shared/library-view";
import type { FieldGroupProps } from "./item-values";
import styles from "./library-fields.module.css";
import { libraryLimits } from "./library-limits";
import { toRunRequests } from "./library-runs";

/**
 * The fields of a formatted text. Both stand for the one field of the form: `runs.link` names an address in the text.
 */
export const textFields = ["runs", "runs.link"] as const;

/**
 * A field of a formatted text, by the path of its member in the request body.
 */
export type TextPartField = (typeof textFields)[number];

/**
 * What the field of a formatted text holds.
 */
export interface TextValues {
  /** The runs of the text, as they were typed. */
  readonly runs: readonly TextRun[];

  /** Whether an address is typed that is not set on its words yet. It is a change, and it is in no request. */
  readonly isLinkTyped: boolean;
}

/**
 * Gives what the field of a text holds at first.
 *
 * @param stored - The runs of the stored text; a text that may be missing is left out or null.
 * @returns The stored text, or no text, with no typed address.
 */
export const textValuesOf = (stored: readonly TextRunResponseDto[] | null | undefined): TextValues => ({
  runs: toTextRuns(stored ?? []),
  isLinkTyped: false,
});

/**
 * Tells whether the field still holds a stored text. Two texts that look the same are the same, and a typed address
 * that is not set yet is a difference.
 *
 * @param typed - What the field holds.
 * @param stored - What it holds for the stored text.
 * @returns Whether nothing that counts is different.
 */
export const isSameText = (typed: TextValues, stored: TextValues): boolean =>
  !typed.isLinkTyped && haveSameText(typed.runs, stored.runs);

/**
 * Turns a checked text into the member of a request, in the form the server stores.
 *
 * @param values - What the field holds; it passed the checks.
 * @returns The runs of the canonical text; nothing for no text, so the member is left out.
 */
export const toTextRequest = ({ runs }: TextValues): TextRunRequestDto[] | undefined => {
  const canonical = toCanonicalRuns(runs);
  return canonical.length === 0 ? undefined : toRunRequests(canonical);
};

/**
 * The elements of the two fields of a text. Both are the area.
 */
export type TextInputs = Readonly<Record<TextPartField, RefObject<HTMLElement | null>>>;

/**
 * Gives a form what it needs of its text beside the values.
 *
 * @returns The elements of the fields and the handle of the field, both for {@link TextPart}; `settle`, which sets a
 * typed address before the checks of a save; and `enter`, which puts focus into the text with its cursor in the window.
 * A form hands `settle` on always, and `enter` only when the text is its first field.
 */
export const useTextPart = () => {
  const areaRef = useRef<HTMLElement>(null);
  const handleRef = useRef<FormattedTextHandle>(null);
  const inputs: TextInputs = { runs: areaRef, "runs.link": areaRef };

  return {
    inputs,
    handleRef,
    settle: (): boolean => handleRef.current?.settleLink() ?? true,
    enter: (): void => handleRef.current?.focus(),
  };
};

/**
 * The props of {@link TextPart}.
 */
export interface TextPartProps extends FieldGroupProps<TextValues, TextPartField, TextInputs> {
  /** The text of the label. */
  readonly label: string;

  /** The handle of the field, from {@link useTextPart}. */
  readonly handleRef: RefObject<FormattedTextHandle | null>;

  /** Called for Enter in the text, which saves as in every other field. */
  readonly onEnter: () => void;

  /** Whether the text may be missing; it has to be there when absent. */
  readonly isOptional?: boolean;
}

/**
 * The field of a formatted text in any form, with its two error lines on it: the one of the text and the one of an
 * address in it. In a form with other fields it is the only one that is as wide as the form.
 *
 * @param props - The label, the values, what {@link useTextPart} gives, the error lines and the change handler.
 * @returns The field.
 */
export const TextPart = (props: TextPartProps) => {
  const { label, values, inputs, handleRef, lineOf, onChange, onEnter, isOptional = false } = props;
  const { runs: areaRef } = inputs;

  return (
    <div className={styles["paragraph"]}>
      <FormattedTextField
        label={label}
        maxLength={libraryLimits.bulletText}
        isOptional={isOptional}
        initialRuns={values.runs}
        {...lineOf("runs")}
        {...lineOf("runs.link")}
        onChange={(runs) => {
          onChange({ runs }, textFields);
        }}
        onLinkTyped={(isLinkTyped) => {
          onChange({ isLinkTyped }, []);
        }}
        onEnter={onEnter}
        areaRef={areaRef}
        ref={handleRef}
      />
    </div>
  );
};
