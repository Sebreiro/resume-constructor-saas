import type { RefObject } from "react";
import { useTranslation } from "@/shared/i18n";
import { DatedTextFields } from "./dated-text";
import type { DatedTextFieldsProps, DatedTextInputs, DatedTextValues } from "./dated-text";
import type { EducationField, EducationFormValues, EducationLine } from "./education-values";
import { dateRangeTexts, formattedTexts, lineTexts } from "./field-texts";
import type { FieldTexts } from "./field-texts";
import type { FieldGroupProps } from "./item-values";
import styles from "./library-fields.module.css";
import { LineField } from "./line-field";
import { LocationField } from "./role-fields";

/**
 * The texts of the field errors of an education entry. Those of the dates name the box of its form.
 */
export const educationTexts = {
  qualification: lineTexts("qualificationRequired"),
  institution: lineTexts("institutionRequired"),
  location: lineTexts(),
  ...dateRangeTexts("field.studiesHere"),
  ...formattedTexts(),
} as const satisfies FieldTexts<EducationField, DatedTextValues>;

/**
 * The elements of the fields of an education entry.
 */
type EducationInputs = Readonly<Record<EducationLine, RefObject<HTMLInputElement | null>>> & DatedTextInputs;

/**
 * The props of {@link EducationFields}.
 */
export type EducationFieldsProps = FieldGroupProps<EducationFormValues, EducationField, EducationInputs> &
  Pick<DatedTextFieldsProps, "handleRef" | "onEnter">;

/**
 * The fields of an education entry: the qualification, the institution, the location, the dates with "I study here now"
 * and the details. Only the first two have to be there.
 *
 * @param props - The values, the elements of the fields, the error lines, the change handler and what Enter in the text
 * does.
 * @returns The fields.
 */
export const EducationFields = (props: EducationFieldsProps) => {
  const { t } = useTranslation("library");

  return (
    <div className={styles["fields"]}>
      <LineField
        {...props}
        name="qualification"
        label={t("field.qualification")}
        hint={t("hint.qualification")}
        isRequired
      />
      <LineField {...props} name="institution" label={t("field.institution")} isRequired />
      <LocationField {...props} />
      <DatedTextFields {...props} boxLabel={t("field.studiesHere")} textLabel={t("field.detailsOptional")} />
    </div>
  );
};
