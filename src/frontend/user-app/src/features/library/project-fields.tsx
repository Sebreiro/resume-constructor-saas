import type { RefObject } from "react";
import { useTranslation } from "@/shared/i18n";
import { TextField } from "@/shared/ui";
import { DatedTextFields } from "./dated-text";
import type { DatedTextFieldsProps, DatedTextInputs, DatedTextValues } from "./dated-text";
import { dateRangeTexts, formattedTexts, lineTexts, linkTexts } from "./field-texts";
import type { FieldTexts } from "./field-texts";
import type { FieldGroupProps } from "./item-values";
import styles from "./library-fields.module.css";
import type { ProjectField, ProjectFormValues } from "./project-values";
import { WebLinkField } from "./web-link";

/**
 * The texts of the field errors of a project. Those of the dates name the box of its form.
 */
export const projectTexts = {
  name: lineTexts("projectRequired"),
  link: linkTexts(),
  ...dateRangeTexts("field.worksOnIt"),
  ...formattedTexts(),
} as const satisfies FieldTexts<ProjectField, DatedTextValues>;

/**
 * The elements of the fields of a project.
 */
type ProjectInputs = Readonly<Record<"name" | "link", RefObject<HTMLInputElement | null>>> & DatedTextInputs;

/**
 * The props of {@link ProjectFields}.
 */
export type ProjectFieldsProps = FieldGroupProps<ProjectFormValues, ProjectField, ProjectInputs> &
  Pick<DatedTextFieldsProps, "handleRef" | "onEnter">;

/**
 * The fields of a project: the name, the link, the dates with "I still work on it" and the description. Only the name
 * has to be there.
 *
 * @param props - The values, the elements of the fields, the error lines, the change handler and what Enter in the text
 * does.
 * @returns The fields.
 */
export const ProjectFields = (props: ProjectFieldsProps) => {
  const { values, inputs, lineOf, onChange } = props;
  const { name: nameRef, link: linkRef } = inputs;
  const { t } = useTranslation("library");

  return (
    <div className={styles["fields"]}>
      <TextField
        ref={nameRef}
        label={t("field.projectName")}
        required
        autoComplete="off"
        value={values.name}
        {...lineOf("name")}
        onChange={({ target }) => {
          onChange({ name: target.value }, ["name"]);
        }}
      />
      <WebLinkField
        ref={linkRef}
        label={t("field.linkOptional")}
        value={values.link}
        {...lineOf("link")}
        onChange={({ target }) => {
          onChange({ link: target.value }, ["link"]);
        }}
      />
      <DatedTextFields {...props} boxLabel={t("field.worksOnIt")} textLabel={t("field.descriptionOptional")} />
    </div>
  );
};
