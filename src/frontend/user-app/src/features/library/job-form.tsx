import { useRef } from "react";
import type { RefObject } from "react";
import { ApiHttpError, useAddJob, useEditJob, useEditRole } from "@/api";
import type { JobResponseDto, LibraryChange, RoleResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { ItemForm } from "./item-form";
import type { ItemKind } from "./item-kind";
import {
  areSameRoleValues,
  jobFields,
  jobFormValues,
  newJobFields,
  newJobFormValues,
  roleFormValues,
  toJobRequest,
  toNewJobRequest,
  toRoleRequest,
} from "./item-values";
import type { JobField, JobFormValues, NewJobField, NewJobFormValues, NewJobRequest } from "./item-values";
import { JobFields, NewJobFields } from "./job-fields";
import { KindForm } from "./kind-form";
import { checkJob, checkNewJob } from "./library-field-checks";
import { libraryKinds } from "./library-kinds";
import { useLibraryTexts } from "./library-texts";
import { RoleText } from "./role-form";
import { useItemSave } from "./use-item-save";
import type { OpenItemProps } from "./library-page";
import type { ItemSaveOptions } from "./use-item-save";
import styles from "./work-part.module.css";

/**
 * The props of a part that shows a stored job.
 */
interface StoredJobProps {
  /** The stored job. */
  readonly job: JobResponseDto;
}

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

const jobKind: ItemKind<JobResponseDto, JobFormValues, JobField> = {
  place: libraryKinds.job,
  fields: jobFields,
  newTitle: "job.new",
  editTitle: "job.edit",
  isHeaded: true,
  valuesOf: jobFormValues,
  isSame: isSameJob,
  requestOf: toJobRequest,
  check: checkJob,
  savedText: (job) => <JobText job={job} />,
  useErrorText: () => {
    const { fieldErrorText } = useLibraryTexts();
    return (field, error) => fieldErrorText(field, error);
  },
  useFields: () => {
    const companyRef: RefObject<HTMLInputElement | null> = useRef(null);
    const descriptionRef: RefObject<HTMLInputElement | null> = useRef(null);
    const inputs = { company: companyRef, description: descriptionRef };
    return { inputs, draw: (state) => <JobFields inputs={inputs} {...state} /> };
  },
  useCalls: () => {
    const editJob = useEditJob();
    return {
      edit: (values, { id, version }) => editJob({ jobId: id, data: { version, ...toJobRequest(values) } }),
    };
  },
};

/**
 * The form of a stored job: the company and the description. Its roles are items of their own and stay as they are. A
 * new job has {@link NewJobForm}.
 *
 * @param props - The page and the name of the form, with the id of the job.
 * @returns The form.
 */
export const JobForm = (props: OpenItemProps) => <KindForm {...props} kind={jobKind} />;

/**
 * A job that was just made, with the role that was made with it.
 */
interface MadeJob extends JobResponseDto {
  /** The first role. */
  readonly role: RoleResponseDto;
}

const isSameRequest = <Part extends NewJobRequest | NewJobRequest["role"]>(one: Part, other: Part): boolean =>
  JSON.stringify(one) === JSON.stringify(other);

const madeJobOf = (job: JobResponseDto, role: RoleResponseDto | undefined): MadeJob | undefined =>
  role && { ...job, role };

const madeJobValues = (job: MadeJob | undefined): NewJobFormValues =>
  job === undefined ? newJobFormValues() : { ...jobFormValues(job), role: roleFormValues(job.role) };

const isSameMadeJob = (values: NewJobFormValues, job: MadeJob | undefined): boolean =>
  isSameJob(values, job) && areSameRoleValues(values.role, madeJobValues(job).role);

/**
 * Puts `role.` in front of the fields that an edit of the role names, as the fields of this form are called.
 */
const withRoleFields = (error: unknown): unknown => {
  if (!(error instanceof ApiHttpError) || error.problem?.errors == null) {
    return error;
  }
  const errors = error.problem.errors.map((named) => ({ ...named, field: `role.${named.field}` }));
  return new ApiHttpError(error.status, { ...error.problem, errors }, { cause: error });
};

/**
 * Gives the two requests of the form of a new job. The add makes the job with its role. When the form stays after it,
 * the job and the role are two items with a version each, so the save is an edit of the one that was changed since.
 * When both were, the job is edited first and then the role, and the form knows of the stored job before the second
 * request.
 */
const useSaveMadeJob = ({
  page,
}: OpenItemProps): Pick<ItemSaveOptions<MadeJob, NewJobFormValues, NewJobField>, "add" | "edit"> => {
  const addJob = useAddJob();
  const editJob = useEditJob();
  const editRole = useEditRole();

  const add = async (values: NewJobFormValues): Promise<LibraryChange<MadeJob>> => {
    const change = await addJob({ data: { libraryId: page.library.libraryId, ...toNewJobRequest(values) } });
    const item = madeJobOf(change.item, change.item.roles[0]);
    if (item === undefined) {
      throw new Error("The server stored a job without a role.");
    }
    return { ...change, item };
  };
  const saveRole = async (role: NewJobFormValues["role"], job: MadeJob): Promise<LibraryChange<MadeJob>> => {
    const { id: roleId, version } = job.role;
    const change = await editRole({ roleId, data: { version, ...toRoleRequest(role) } }).catch((error: unknown) => {
      throw withRoleFields(error);
    });
    return { ...change, item: { ...job, role: change.item } };
  };

  const edit = async (
    values: NewJobFormValues,
    shown: MadeJob,
    onStored: (job: MadeJob) => void,
  ): Promise<LibraryChange<MadeJob>> => {
    const [typed, stored] = [toNewJobRequest(values), toNewJobRequest(madeJobValues(shown))];
    const isRoleSame = isSameRequest(typed.role, stored.role);
    if (!isRoleSame && isSameRequest({ ...typed, role: stored.role }, stored)) {
      return saveRole(values.role, shown);
    }
    const change = await editJob({ jobId: shown.id, data: { version: shown.version, ...toJobRequest(values) } });
    const job = { ...change.item, role: shown.role };
    if (isRoleSame) {
      return { ...change, item: job };
    }
    onStored(job);
    return saveRole(values.role, job);
  };

  return { add, edit };
};

/**
 * The form of a new job: its company, its description and its first role, which are saved in one step, because a job
 * always has a role. After it focus goes to the company, because the next step is under it. A form that stays, because
 * the user typed on while the job was saved, keeps all its fields and edits the job and its first role.
 *
 * @param props - The page and the name of the form.
 * @returns The form.
 */
export const NewJobForm = ({ page, part }: OpenItemProps) => {
  const { t } = useTranslation("library");
  const { fieldErrorText } = useLibraryTexts();
  const requests = useSaveMadeJob({ page, part });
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
    find: ({ jobs }, made) => {
      const job = jobs.find(({ id }) => id === made?.id);
      return (
        job &&
        madeJobOf(
          job,
          job.roles.find(({ id }) => id === made?.role.id),
        )
      );
    },
    valuesOf: madeJobValues,
    isSame: isSameMadeJob,
    requestOf: toNewJobRequest,
    savedText: (job) => (
      <>
        <JobText job={job} />
        <RoleText role={job.role} />
      </>
    ),
    check: checkNewJob,
    errorText: (field, error, { role }) => fieldErrorText(field, error, role),
    ...requests,
    savedPlace: ({ id }) => (part.spot === "add" ? { spot: "heading", kind: "job", id } : part),
  });

  return (
    <ItemForm title={t(part.spot === "add" ? "job.new" : "job.edit")} form={form}>
      <NewJobFields inputs={inputs} {...fields} />
    </ItemForm>
  );
};
