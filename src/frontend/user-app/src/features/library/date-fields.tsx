import { useId } from "react";
import type { RefObject } from "react";
import type { ErrorLineProps } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { FieldErrorLine, NarrowTextField, SelectField } from "@/shared/ui";
import type { FieldGroupProps } from "./item-values";
import styles from "./library-fields.module.css";
import { monthNames } from "./partial-date";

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
