import { useRef } from "react";
import type { ReactNode, RefObject } from "react";
import type { TextRunRequestDto, TextRunResponseDto } from "@/api";
import { FormattedText } from "@/shared/formatted-text";
import type { FieldErrorsOf } from "@/shared/forms";
import { useDateTexts } from "@/shared/library-view";
import {
  DateRange,
  dateRangeFields,
  dateRangeValuesOf,
  isSameDateRange,
  toDateRangeRequest,
  unsentDatesOf,
} from "./date-fields";
import type { DateRangeField, DateRangeProps, DateRangeValues, StoredDates } from "./date-fields";
import { checkDateRange, checkOptionalText } from "./field-rules";
import type { FieldGroupProps } from "./item-values";
import styles from "./library-fields.module.css";
import { toTextRuns } from "./library-runs";
import { isSameText, textFields, TextPart, textValuesOf, toTextRequest, useTextPart } from "./text-part";
import type { TextInputs, TextPartProps, TextValues } from "./text-part";

/**
 * The fields of the dates and the text in the order of the form. They stand last in it.
 */
export const datedTextFields = [...dateRangeFields, ...textFields] as const;

/**
 * A field of the dates and the text, by the path of its member in the request body.
 */
export type DatedTextField = (typeof datedTextFields)[number];

/**
 * What the fields of the dates and the text hold, as the user typed it.
 */
export interface DatedTextValues extends DateRangeValues, TextValues {}

/**
 * The dates and the text of a stored item. Each may be missing: then it is left out or null.
 */
export interface StoredDatedText extends StoredDates {
  /** The runs of the text. */
  readonly runs?: readonly TextRunResponseDto[] | null | undefined;
}

/**
 * The members of a request that carry the dates and the text, each only when it is given.
 */
export interface DatedTextRequest {
  /** The written form of the start. */
  readonly start?: string;

  /** The written form of the end. */
  readonly end?: string;

  /** The runs of the text. */
  readonly runs?: TextRunRequestDto[];
}

/**
 * Gives what the fields of the dates and the text hold at first.
 *
 * @param stored - The stored item; empty fields when absent.
 * @returns The values of the form.
 */
export const datedTextValuesOf = (stored?: StoredDatedText): DatedTextValues => ({
  ...dateRangeValuesOf(stored),
  ...textValuesOf(stored?.runs),
});

/**
 * Tells whether the fields still hold the dates and the text of a stored item.
 *
 * @param typed - What the fields hold.
 * @param stored - What they hold for the stored item.
 * @returns Whether nothing that counts is different.
 */
export const isSameDatedText = (typed: DatedTextValues, stored: DatedTextValues): boolean =>
  isSameDateRange(typed, stored) && isSameText(typed, stored);

/**
 * Turns checked dates and a checked text into the members of a request.
 *
 * @param values - What the fields hold; they passed the checks.
 * @returns The members that are given.
 */
export const toDatedTextRequest = (values: DatedTextValues): DatedTextRequest => {
  const runs = toTextRequest(values);
  return { ...toDateRangeRequest(values), ...(runs === undefined ? {} : { runs }) };
};

/**
 * Gives what the fields of the dates and the text hold and no request can carry yet: a typed address that is not set,
 * and what {@link unsentDatesOf} names. A form adds it to the members it compares, and never to those it sends.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The members to compare.
 */
export const unsentDatedTextOf = (values: DatedTextValues) => ({
  ...unsentDatesOf(values),
  isLinkTyped: values.isLinkTyped,
});

/**
 * Checks the dates and the text by the server's rules. All of them may be missing.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkDatedText = (values: DatedTextValues): FieldErrorsOf<DatedTextField> => ({
  ...checkDateRange(values),
  ...checkOptionalText(values.runs),
});

/**
 * The elements of the fields of the dates and the text.
 */
export type DatedTextInputs = Readonly<Record<DateRangeField, RefObject<HTMLInputElement | null>>> & TextInputs;

/**
 * Gives a form what it needs of its dates and its text beside the values.
 *
 * @returns The elements of the fields and the handle of the text, both for {@link DatedTextFields}, and `settle`, which
 * sets a typed address before the checks of a save.
 */
export const useDatedText = () => {
  const startRef: RefObject<HTMLInputElement | null> = useRef(null);
  const endRef: RefObject<HTMLInputElement | null> = useRef(null);
  const { inputs: textInputs, handleRef, settle } = useTextPart();
  const inputs: DatedTextInputs = { start: startRef, end: endRef, ...textInputs };

  return { inputs, handleRef, settle };
};

/**
 * The props of {@link DatedTextFields}.
 */
export interface DatedTextFieldsProps
  extends
    FieldGroupProps<DatedTextValues, DatedTextField, DatedTextInputs>,
    Pick<DateRangeProps, "boxLabel">,
    Pick<TextPartProps, "handleRef" | "onEnter"> {
  /** The label of the text. */
  readonly textLabel: string;
}

/**
 * The fields a form with dates and a text ends with: the two dates with their box, and the text. They stand in the
 * column of the fields of that form.
 *
 * @param props - The words of the box and of the text, the values, what {@link useDatedText} gives, the error lines,
 * the change handler and what Enter in the text does.
 * @returns The fields.
 */
export const DatedTextFields = ({ boxLabel, textLabel, handleRef, onEnter, ...group }: DatedTextFieldsProps) => (
  <>
    <DateRange {...group} boxLabel={boxLabel} />
    <TextPart {...group} label={textLabel} handleRef={handleRef} onEnter={onEnter} isOptional />
  </>
);

/**
 * The props of {@link DatedTextLines}.
 */
export interface DatedTextLinesProps {
  /** The stored item. */
  readonly item: StoredDatedText;

  /** The lines of the item between its dates and its text; none when absent. */
  readonly children?: ReactNode;
}

/**
 * The dates and the text of a stored item as they are read, each only when it is given: the line of the dates, the
 * lines the kind puts between them, and the text.
 *
 * @param props - The item and its other lines.
 * @returns The lines.
 */
export const DatedTextLines = ({ item: { start, end, runs }, children }: DatedTextLinesProps) => {
  const { rangeText } = useDateTexts();
  const range = rangeText(start, end);

  return (
    <>
      {range === undefined ? null : <p className={styles["storedLine"]}>{range}</p>}
      {children}
      {runs == null || runs.length === 0 ? null : (
        <div className={styles["storedText"]}>
          <FormattedText runs={toTextRuns(runs)} />
        </div>
      )}
    </>
  );
};
