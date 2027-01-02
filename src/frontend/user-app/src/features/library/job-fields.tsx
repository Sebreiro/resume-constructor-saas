import { useTranslation } from "@/shared/i18n";
import { TextField } from "@/shared/ui";
import type { FieldGroupProps, JobField, JobFormValues, NewJobField, NewJobFormValues } from "./item-values";
import styles from "./library-fields.module.css";
import { RoleFields } from "./role-fields";

/**
 * The props of {@link JobFields}.
 */
export type JobFieldsProps = FieldGroupProps<JobFormValues, JobField>;

/**
 * The fields of a job that is edited: the company, and the description in one line, which may stay empty.
 *
 * @param props - The values, the inputs, the error lines and the change handler.
 * @returns The fields.
 */
export const JobFields = ({
  values,
  inputs: { company: companyRef, description: descriptionRef },
  lineOf,
  onChange,
}: JobFieldsProps) => {
  const { t } = useTranslation("library");

  return (
    <div className={styles["fields"]}>
      <TextField
        ref={companyRef}
        label={t("field.company")}
        required
        autoComplete="off"
        value={values.company}
        {...lineOf("company")}
        onChange={({ target }) => {
          onChange({ company: target.value }, ["company"]);
        }}
      />
      <TextField
        ref={descriptionRef}
        label={t("field.description")}
        autoComplete="off"
        value={values.description}
        {...lineOf("description")}
        onChange={({ target }) => {
          onChange({ description: target.value }, ["description"]);
        }}
      />
    </div>
  );
};

/**
 * The props of {@link NewJobFields}.
 */
export type NewJobFieldsProps = FieldGroupProps<NewJobFormValues, NewJobField>;

/**
 * The fields of a new job: those of the job, the line "First role", and the fields of its first role, each of which
 * the form knows by its name with `role.` in front.
 *
 * @param props - The values, the inputs, the error lines and the change handler.
 * @returns The fields.
 */
export const NewJobFields = ({ values, inputs, lineOf, onChange }: NewJobFieldsProps) => {
  const { t } = useTranslation("library");
  const {
    "role.title": titleRef,
    "role.location": locationRef,
    "role.start": startRef,
    "role.end": endRef,
    ...jobInputs
  } = inputs;

  return (
    <div className={styles["fields"]}>
      <JobFields values={values} inputs={jobInputs} lineOf={lineOf} onChange={onChange} />
      <p className={styles["firstRole"]}>{t("job.firstRole")}</p>
      <RoleFields
        values={values.role}
        inputs={{ title: titleRef, location: locationRef, start: startRef, end: endRef }}
        lineOf={(field) => lineOf(`role.${field}`)}
        onChange={(change, fields) => {
          onChange(
            { role: { ...values.role, ...change } },
            fields.map((field) => `role.${field}` as const),
          );
        }}
      />
    </div>
  );
};
