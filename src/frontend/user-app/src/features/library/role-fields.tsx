import { useTranslation } from "@/shared/i18n";
import { CheckboxField, TextField } from "@/shared/ui";
import { EdgeDateField } from "./date-fields";
import type { FieldGroupProps, RoleField, RoleFormValues } from "./item-values";
import styles from "./library-fields.module.css";

/**
 * The props of {@link RoleFields}.
 */
export type RoleFieldsProps = FieldGroupProps<RoleFormValues, RoleField>;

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
      <EdgeDateField {...props} edge="start" isRequired />
      <CheckboxField
        checked={values.worksHere}
        onChange={({ target }) => {
          onChange({ worksHere: target.checked }, ["end"]);
        }}
      >
        {t("field.worksHere")}
      </CheckboxField>
      {values.worksHere ? null : <EdgeDateField {...props} edge="end" isRequired />}
    </div>
  );
};
