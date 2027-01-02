import { useId } from "react";
import type { ReactNode, RefObject } from "react";
import type { ErrorLineProps } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { monthNames } from "@/shared/library-view";
import { CheckboxField, FieldErrorLine, NarrowTextField, SelectField } from "@/shared/ui";
import { writtenDateOf } from "./field-rules";
import type { FieldGroupProps } from "./item-values";
import styles from "./library-fields.module.css";

/**
 * What the two fields of one date hold, as the user typed it.
 */
export interface DateValue {
  /** The chosen month in two digits, or an empty text for none. */
  readonly month: string;

  /** The year. */
  readonly year: string;
}

/**
 * Gives what the two fields of a date hold at first.
 *
 * @param stored - The written form of the stored date; a missing one is left out or null.
 * @returns The month and the year, or empty fields.
 */
export const dateValueOf = (stored: string | null | undefined): DateValue => {
  const [year = "", month = ""] = (stored ?? "").split("-");
  return { month, year };
};

/**
 * The props of {@link MonthField}.
 */
interface MonthFieldProps {
  /** The text of the label. */
  readonly label: string;

  /** The chosen month in two digits, or an empty text for none. */
  readonly value: string;

  /** Called with the month the user chose. */
  readonly onChoose: (month: string) => void;
}

/**
 * The select of a month. It starts with "No month" and has the months of the translation files.
 */
const MonthField = ({ label, value, onChoose }: MonthFieldProps) => {
  const { t } = useTranslation("library");

  return (
    <div className={styles["month"]}>
      <SelectField
        label={label}
        autoComplete="off"
        value={value}
        onChange={({ target }) => {
          onChoose(target.value);
        }}
      >
        <option value="">{t("month.none")}</option>
        {monthNames.map((name, index) => (
          <option key={name} value={String(index + 1).padStart(2, "0")}>
            {t(`month.${name}`)}
          </option>
        ))}
      </SelectField>
    </div>
  );
};

/**
 * The props of {@link DateField}.
 */
export interface DateFieldProps {
  /** The label of the month. */
  readonly monthLabel: string;

  /** The label of the year. */
  readonly yearLabel: string;

  /** Whether the date has to be there, which the year field says. */
  readonly isRequired: boolean;

  /** What the two fields hold. */
  readonly value: DateValue;

  /** The error line of the date. */
  readonly line: ErrorLineProps;

  /** The element of the year, which takes focus after a failed submit. */
  readonly yearRef: RefObject<HTMLInputElement | null>;

  /** Called with what the two fields hold after a change of one of them. */
  readonly onChange: (value: DateValue) => void;
}

/**
 * One date of any form: the month and the year side by side. The year stands under the month in a narrow column. The
 * error line of the date stands under both, as wide as the form: the year field is too narrow for a sentence. The year
 * is 96 px wide and asks for the keyboard for numbers on a phone.
 *
 * @param props - The labels, what the fields hold, the error line, the element of the year and the change handler.
 * @returns The two fields and the line.
 */
export const DateField = ({ monthLabel, yearLabel, isRequired, value, line, yearRef, onChange }: DateFieldProps) => {
  const errorId = useId();

  return (
    <div>
      <div className={styles["date"]}>
        <MonthField
          label={monthLabel}
          value={value.month}
          onChoose={(month) => {
            onChange({ ...value, month });
          }}
        />
        <div className={styles["year"]}>
          <NarrowTextField
            ref={yearRef}
            label={yearLabel}
            required={isRequired}
            inputMode="numeric"
            autoComplete="off"
            value={value.year}
            errorId={line.error === undefined ? undefined : errorId}
            onChange={({ target }) => {
              onChange({ ...value, year: target.value });
            }}
          />
        </div>
      </div>
      <FieldErrorLine id={errorId} text={line.error} alertKey={line.errorAlertKey} />
    </div>
  );
};

/**
 * What the fields of a start and an end hold, as the user typed it. A month is two digits, or an empty text for none.
 */
export interface StartAndEndValues {
  /** The chosen month of the start. */
  readonly startMonth: string;

  /** The year of the start. */
  readonly startYear: string;

  /** The chosen month of the end. */
  readonly endMonth: string;

  /** The year of the end. */
  readonly endYear: string;
}

/**
 * The props of {@link EdgeDateField}.
 */
export interface EdgeDateFieldProps extends FieldGroupProps<StartAndEndValues, "start" | "end"> {
  /** The date the two fields hold. */
  readonly edge: "start" | "end";

  /** Whether the date has to be there. */
  readonly isRequired: boolean;
}

/**
 * The start or the end of a stretch of time as a {@link DateField}, with the labels both have in every form.
 *
 * @param props - Which of the two it is, and the props of the group of fields it stands in.
 * @returns The two fields and the error line.
 */
export const EdgeDateField = ({ edge, isRequired, values, inputs, lineOf, onChange }: EdgeDateFieldProps) => {
  const { t } = useTranslation("library");
  const { [edge]: yearRef } = inputs;
  const [month, year] = [`${edge}Month`, `${edge}Year`] as const;

  return (
    <DateField
      monthLabel={t(`field.${month}`)}
      yearLabel={t(`field.${year}`)}
      isRequired={isRequired}
      value={{ month: values[month], year: values[year] }}
      line={lineOf(edge)}
      yearRef={yearRef}
      onChange={(date) => {
        onChange({ [month]: date.month, [year]: date.year }, [edge]);
      }}
    />
  );
};

/**
 * What the fields of two dates and the box beside them hold, as the user typed it.
 */
export interface DateRangeValues extends StartAndEndValues {
  /** Whether the box is ticked: it still goes on. The two end fields keep what they hold, and it does not count. */
  readonly goesOn: boolean;
}

/**
 * Two dates as an answer of the server carries them and as a request does. A missing one is left out or null.
 */
export interface StoredDates {
  /** The written form of the start. */
  readonly start?: string | null | undefined;

  /** The written form of the end. */
  readonly end?: string | null | undefined;
}

/**
 * The fields of two dates in the order of the form. The error of a date belongs to its year field.
 */
export const dateRangeFields = ["start", "end"] as const;

/**
 * A field of two dates, by the name of its member in the request body.
 */
export type DateRangeField = (typeof dateRangeFields)[number];

/**
 * What the fields of two dates hold in a new form: nothing, with the box not ticked.
 */
export const emptyDateRange: DateRangeValues = {
  startMonth: "",
  startYear: "",
  endMonth: "",
  endYear: "",
  goesOn: false,
};

/**
 * Gives what the fields of two dates hold at first. A stored start without an end means that it still goes on.
 *
 * @param stored - The item with its dates; empty fields when absent.
 * @returns The values of the form.
 */
export const dateRangeValuesOf = (stored?: StoredDates): DateRangeValues => {
  const [start, end] = [dateValueOf(stored?.start), dateValueOf(stored?.end)];
  return {
    startMonth: start.month,
    startYear: start.year,
    endMonth: end.month,
    endYear: end.year,
    goesOn: start.year !== "" && end.year === "",
  };
};

/**
 * Tells whether the fields of two dates hold the same in two forms. The end counts only while the box is not ticked, as
 * in a request.
 *
 * @param one - What the fields hold.
 * @param other - What the other fields hold.
 * @returns Whether nothing that counts is different.
 */
export const isSameDateRange = (one: DateRangeValues, other: DateRangeValues): boolean => {
  const sameEnd = one.goesOn || (one.endMonth === other.endMonth && one.endYear === other.endYear);
  return (
    one.goesOn === other.goesOn && one.startMonth === other.startMonth && one.startYear === other.startYear && sameEnd
  );
};

/**
 * Turns two checked dates into the members of a request. A date that is not given makes no member, and neither does the
 * end while the box is ticked: the box itself is stored nowhere.
 *
 * @param values - What the fields hold; they passed the checks.
 * @returns The members of the request.
 */
export const toDateRangeRequest = (values: DateRangeValues): { readonly start?: string; readonly end?: string } => {
  const start = writtenDateOf({ month: values.startMonth, year: values.startYear });
  const end = values.goesOn ? undefined : writtenDateOf({ month: values.endMonth, year: values.endYear });
  return { ...(start === undefined ? {} : { start }), ...(end === undefined ? {} : { end }) };
};

/**
 * Gives the month of a date that no request can carry yet, because its year is empty.
 *
 * @param date - What the two fields of the date hold.
 * @returns The month, or an empty text when there is none or the date has a year.
 */
export const unsentMonthOf = (date: DateValue): string => (writtenDateOf(date) === undefined ? date.month : "");

/**
 * Gives what the fields of two dates hold beside the members of their request: the box, and a month without its year.
 * So a choice that makes no difference in the request still counts as typed. The fields of a stored item, and those
 * that passed the checks, hold no more than what they say in the request.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The box and the two months. The end does not count while the box is ticked.
 */
export const unsentDatesOf = (values: DateRangeValues) => ({
  goesOn: values.goesOn,
  startMonth: unsentMonthOf({ month: values.startMonth, year: values.startYear }),
  endMonth: values.goesOn ? "" : unsentMonthOf({ month: values.endMonth, year: values.endYear }),
});

/**
 * The props of {@link DateGroup}.
 */
export interface DateGroupProps {
  /** The line above the fields, which names the group. */
  readonly label: string;

  /** The hint under the line; the group has none when absent. */
  readonly hint?: string;

  /** The fields. */
  readonly children: ReactNode;
}

/**
 * The frame of dates that stand under a line of their own. A screen reader says the line with each field in it, so the
 * labels of the fields can be short.
 *
 * @param props - The line, the hint and the fields.
 * @returns The group.
 */
export const DateGroup = ({ label, hint, children }: DateGroupProps) => {
  const id = useId();
  const [labelId, hintId] = [`${id}-label`, `${id}-hint`];

  return (
    <div
      role="group"
      aria-labelledby={labelId}
      aria-describedby={hint === undefined ? undefined : hintId}
      className={styles["fields"]}
    >
      <div>
        <p id={labelId} className={styles["groupLine"]}>
          {label}
        </p>
        {hint === undefined ? null : (
          <p id={hintId} className={styles["groupHint"]}>
            {hint}
          </p>
        )}
      </div>
      {children}
    </div>
  );
};

/**
 * The props of {@link DateRange}.
 */
export interface DateRangeProps extends FieldGroupProps<DateRangeValues, DateRangeField> {
  /** The words beside the box. The table of the error texts of the form names the same text. */
  readonly boxLabel: string;
}

/**
 * Two dates that may be missing, with a box that says that it still goes on. While the box is ticked the two end fields
 * are not in the form. What was typed in them stays in the values, so it comes back when the box is unticked. A change
 * of the box takes the error lines of both dates away.
 *
 * @param props - The words of the box, the values, the inputs, the error lines and the change handler.
 * @returns The group.
 */
export const DateRange = ({ boxLabel, ...group }: DateRangeProps) => {
  const { t } = useTranslation("library");
  const { values, onChange } = group;

  return (
    <DateGroup label={t("field.datesOptional")} hint={t("hint.dates")}>
      <EdgeDateField {...group} edge="start" isRequired={false} />
      <CheckboxField
        autoComplete="off"
        checked={values.goesOn}
        onChange={({ target }) => {
          onChange({ goesOn: target.checked }, dateRangeFields);
        }}
      >
        {boxLabel}
      </CheckboxField>
      {values.goesOn ? null : <EdgeDateField {...group} edge="end" isRequired={false} />}
    </DateGroup>
  );
};
