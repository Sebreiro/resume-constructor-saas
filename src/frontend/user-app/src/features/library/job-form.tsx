import { useRef } from "react";
import type { RefObject } from "react";
import { useAddJob, useEditJob } from "@/api";
import type { JobResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { ItemForm } from "./item-form";
import {
  areSameRoleValues,
  jobFields,
  jobFormValues,
  newJobFields,
  newJobFormValues,
  toJobRequest,
  toNewJobRequest,
} from "./item-values";
import type { JobFormValues, NewJobFormValues } from "./item-values";
import { JobFields, NewJobFields } from "./job-fields";
import { checkJob, checkNewJob } from "./library-field-checks";
import { useLibraryTexts } from "./library-texts";
import { useItemSave } from "./use-item-save";
import type { OpenItemProps } from "./use-item-save";
import styles from "./work-part.module.css";

/**
 * The props of a part that shows a stored job.
 */
interface StoredJobProps {
  /** The stored job. */
  readonly job: JobResponseDto;
}

/**
 * The props of {@link JobForm}.
 */
export type JobFormProps = OpenItemProps & StoredJobProps;

/**
 * What stands under the company of a job: its description in one line, when it has one.
 *
 * @param props - The job.
 * @returns The line, or nothing.
 */
export const JobDetails = ({ job: { description } }: StoredJobProps) =>
  description ? (
    <p className={styles["line"]} dir="auto">
      {description}
    </p>
  ) : null;

/**
 * A stored job as its text without its roles, for the choice after a conflict.
 */
const JobText = ({ job }: StoredJobProps) => (
  <div>
    <p className={styles["name"]} dir="auto">
      {job.company}
    </p>
    <JobDetails job={job} />
  </div>
);

const isSameJob = (values: JobFormValues, job: JobResponseDto | undefined): boolean => {
  const { company, description } = jobFormValues(job);
  return values.company === company && values.description === description;
};

/**
 * The form of a stored job: the company and the description. Its roles are items of their own and stay as they are.
 *
 * @param props - The page, the name of the form and the job.
 * @returns The form.
 */
export const JobForm = ({ page, part, job }: JobFormProps) => {
  const { t } = useTranslation("library");
  const { fieldErrorText } = useLibraryTexts();
  const editJob = useEditJob();
  const companyRef: RefObject<HTMLInputElement | null> = useRef(null);
  const descriptionRef: RefObject<HTMLInputElement | null> = useRef(null);
  const inputs = { company: companyRef, description: descriptionRef };
  const { form, ...fields } = useItemSave({
    page,
    part,
    fields: jobFields,
    inputs,
    find: ({ jobs }) => jobs.find(({ id }) => id === job.id),
    valuesOf: jobFormValues,
    isSame: isSameJob,
    requestOf: toJobRequest,
    savedText: (stored) => <JobText job={stored} />,
    check: checkJob,
    errorText: (field, error) => fieldErrorText(field, error),
    savedPlace: () => part,
    save: (values, version = job.version) => editJob({ jobId: job.id, data: { version, ...toJobRequest(values) } }),
  });

  return (
    <ItemForm title={t("job.edit")} form={form}>
      <JobFields inputs={inputs} {...fields} />
    </ItemForm>
  );
};

const isEmptyJob = (values: NewJobFormValues): boolean =>
  isSameJob(values, undefined) && areSameRoleValues(values.role, newJobFormValues().role);

/**
 * The form of a new job: its company, its description and its first role, which are saved in one step, because a job
 * always has a role. After it focus goes to the company, because the next step is under it.
 *
 * @param props - The page and the name of the form.
 * @returns The form.
 */
export const NewJobForm = ({ page, part }: OpenItemProps) => {
  const { t } = useTranslation("library");
  const { fieldErrorText } = useLibraryTexts();
  const addJob = useAddJob();
  const companyRef: RefObject<HTMLInputElement | null> = useRef(null);
  const descriptionRef: RefObject<HTMLInputElement | null> = useRef(null);
  const titleRef: RefObject<HTMLInputElement | null> = useRef(null);
  const locationRef: RefObject<HTMLInputElement | null> = useRef(null);
  const startRef: RefObject<HTMLInputElement | null> = useRef(null);
  const endRef: RefObject<HTMLInputElement | null> = useRef(null);
  const inputs = {
    company: companyRef,
    description: descriptionRef,
    "role.title": titleRef,
    "role.location": locationRef,
    "role.start": startRef,
    "role.end": endRef,
  };
  const { form, ...fields } = useItemSave({
    page,
    part,
    fields: newJobFields,
    inputs,
    find: (): JobResponseDto | undefined => undefined,
    valuesOf: newJobFormValues,
    isSame: isEmptyJob,
    requestOf: toNewJobRequest,
    savedText: (job) => <JobText job={job} />,
    check: checkNewJob,
    errorText: (field, error, { role }) => fieldErrorText(field, error, role),
    save: (values) => addJob({ data: { libraryId: page.library.libraryId, ...toNewJobRequest(values) } }),
    savedPlace: ({ id }) => ({ spot: "heading", kind: "job", id }),
  });

  return (
    <ItemForm title={t("job.new")} form={form}>
      <NewJobFields inputs={inputs} {...fields} />
    </ItemForm>
  );
};
