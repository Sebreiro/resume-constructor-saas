import { useTranslation } from "@/shared/i18n";
import { TextField } from "@/shared/ui";
import type { FieldGroupProps, ProfileField, ProfileFormValues } from "./item-values";
import styles from "./library-fields.module.css";
import { LocationField } from "./role-fields";

/**
 * The props of {@link ProfileFields}.
 */
export type ProfileFieldsProps = FieldGroupProps<ProfileFormValues, ProfileField>;

/**
 * The fields of the profile: the full name, which the browser may fill in, and the location, which may stay empty.
 *
 * @param props - The values, the inputs, the error lines and the change handler.
 * @returns The fields.
 */
export const ProfileFields = (props: ProfileFieldsProps) => {
  const { values, inputs, lineOf, onChange } = props;
  const { fullName: fullNameRef } = inputs;
  const { t } = useTranslation("library");

  return (
    <div className={styles["fields"]}>
      <TextField
        ref={fullNameRef}
        label={t("field.fullName")}
        required
        autoComplete="name"
        value={values.fullName}
        {...lineOf("fullName")}
        onChange={({ target }) => {
          onChange({ fullName: target.value }, ["fullName"]);
        }}
      />
      <LocationField {...props} />
    </div>
  );
};
