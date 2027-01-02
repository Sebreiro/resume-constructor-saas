import { useId } from "react";
import { useTranslation } from "@/shared/i18n";
import { CheckboxField, FieldErrorLine, NarrowTextField, SelectField, TextField } from "@/shared/ui";
import type { NarrowTextFieldProps } from "@/shared/ui";
import type { FieldGroupProps, RoleField, RoleFormValues } from "./item-values";
import styles from "./library-fields.module.css";
import { monthNames } from "./partial-date";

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
 * The field of a year, 96 px wide, with the keyboard for numbers on a phone.
 */
const YearField = (props: NarrowTextFieldProps) => (
  <div className={styles["year"]}>
    <NarrowTextField {...props} required inputMode="numeric" autoComplete="off" />
  </div>
);

/**
 * The props of {@link RoleFields}.
 */
export type RoleFieldsProps = FieldGroupProps<RoleFormValues, RoleField>;

/**
 * The props of {@link DateFields}.
 */
interface DateFieldsProps extends RoleFieldsProps {
  /** The date the two fields hold. */
  readonly date: "start" | "end";
}

/**
 * The month and the year of one date, side by side; the year stands under the month in a narrow column. The error line
 * of the date stands under both, as wide as the form: the year field is too narrow for a sentence.
 */
const DateFields = ({ date, values, inputs, lineOf, onChange }: DateFieldsProps) => {
  const { t } = useTranslation("library");
  const { [date]: yearRef } = inputs;
  const [month, year] = [`${date}Month`, `${date}Year`] as const;
  const errorId = useId();
  const line = lineOf(date);

  return (
    <div>
      <div className={styles["date"]}>
        <MonthField
          label={t(`field.${month}`)}
          value={values[month]}
          onChoose={(chosen) => {
            onChange({ [month]: chosen }, [date]);
          }}
        />
        <YearField
          ref={yearRef}
          label={t(`field.${year}`)}
          value={values[year]}
          errorId={line.error === undefined ? undefined : errorId}
          onChange={({ target }) => {
            onChange({ [year]: target.value }, [date]);
          }}
        />
      </div>
      <FieldErrorLine id={errorId} text={line.error} alertKey={line.errorAlertKey} />
    </div>
  );
};

/**
 * The field of a location, which may stay empty: of a role and of the profile.
 *
 * @param props - The values, the inputs, the error lines and the change handler of a group with a location.
 * @returns The field.
 */
export const LocationField = ({
  values,
  inputs: { location: locationRef },
  lineOf,
  onChange,
}: FieldGroupProps<{ readonly location: string }, "location">) => {
  const { t } = useTranslation("library");

  return (
    <TextField
      ref={locationRef}
      label={t("field.locationOptional")}
      autoComplete="off"
      value={values.location}
      {...lineOf("location")}
      onChange={({ target }) => {
        onChange({ location: target.value }, ["location"]);
      }}
    />
  );
};

/**
 * The fields of a role: the title, the location, the month and the year of the start, "I work here now", and the
 * month and the year of the end while the box is not ticked. What was typed in the end fields stays in the values, so
 * it comes back when the box is unticked. The error line of a date stands under its month and its year. No field
 * limits what can be typed or pasted: the check says when a text is too long.
 *
 * @param props - The values, the inputs, the error lines and the change handler.
 * @returns The fields.
 */
export const RoleFields = (props: RoleFieldsProps) => {
  const { values, inputs, lineOf, onChange } = props;
  const { title: titleRef } = inputs;
  const { t } = useTranslation("library");

  return (
    <div className={styles["fields"]}>
      <TextField
        ref={titleRef}
        label={t("field.roleTitle")}
        required
        autoComplete="off"
        value={values.title}
        {...lineOf("title")}
        onChange={({ target }) => {
          onChange({ title: target.value }, ["title"]);
        }}
      />
      <LocationField {...props} />
      <DateFields {...props} date="start" />
      <CheckboxField
        checked={values.worksHere}
        onChange={({ target }) => {
          onChange({ worksHere: target.checked }, ["end"]);
        }}
      >
        {t("field.worksHere")}
      </CheckboxField>
      {values.worksHere ? null : <DateFields {...props} date="end" />}
    </div>
  );
};
