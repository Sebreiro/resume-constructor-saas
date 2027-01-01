import { useDeleteJob, useOrderRoles } from "@/api";
import type { JobResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { AddItem } from "./add-item";
import { DeleteQuestion } from "./delete-question";
import cardStyles from "./item-card.module.css";
import { HeadedItem } from "./headed-item";
import { JobDetails, JobForm } from "./job-form";
import { RoleForm } from "./role-form";
import { RoleItem } from "./role-item";
import { useItemOrder } from "./use-item-order";
import type { ListedItemProps } from "./use-item-order";
import styles from "./work-part.module.css";

/**
 * The props of {@link JobCard}.
 */
export interface JobCardProps extends ListedItemProps {
  /** The stored job. */
  readonly job: JobResponseDto;
}

/**
 * Gives the question before the delete of a job, which says how many roles and bullets go with it, as the page shows
 * them. A job without a bullet names its roles only.
 */
const useJobQuestion = ({ company: name, roles }: JobResponseDto): string => {
  const { t } = useTranslation("library");
  const bulletCount = roles.reduce((sum, { bullets }) => sum + bullets.length, 0);
  const counted = { name, roles: t("count.roles", { count: roles.length }) };

  return bulletCount === 0
    ? t("delete.job", counted)
    : t("delete.jobWithBullets", { ...counted, bullets: t("count.bullets", { count: bulletCount }) });
};

/**
 * The job itself: its company and its description with its actions, or its form in their place.
 */
const JobItem = ({ page, job, moves }: JobCardProps) => {
  const { t } = useTranslation("library");
  const deleteJob = useDeleteJob();
  const question = useJobQuestion(job);
  const item = { kind: "job", id: job.id } as const;

  return (
    <HeadedItem
      page={page}
      item={item}
      level={3}
      name={job.company}
      details={<JobDetails job={job} />}
      moves={moves}
      canDelete
      form={<JobForm page={page} part={{ ...item, spot: "edit" }} job={job} />}
      question={
        <DeleteQuestion
          page={page}
          part={{ ...item, spot: "delete" }}
          version={job.version}
          question={question}
          confirm={t("delete.confirmJob")}
          remove={(version) => deleteJob({ jobId: job.id, params: { version } })}
        />
      }
    />
  );
};

/**
 * The roles of a job in the order of the user, a line above each, and after them "Add a role" or the form of a new one.
 */
const RoleList = ({ page, job: { id: jobId, roles: stored } }: Omit<JobCardProps, "moves">) => {
  const { t } = useTranslation("library");
  const orderRoles = useOrderRoles();
  const addRole = { spot: "add", kind: "role", id: jobId } as const;
  const { items: roles, movesOf } = useItemOrder({
    page,
    list: addRole,
    items: stored,
    send: (ids) => orderRoles({ jobId, data: { ids: [...ids] } }),
    announcementOf: ({ title }, position, total) => t("announce.moved", { name: title, position, total }),
  });

  return (
    <>
      {roles.map((role) => (
        <RoleItem key={role.id} page={page} role={role} isOnlyRole={roles.length === 1} moves={movesOf(role)} />
      ))}
      <div className={styles["section"]}>
        <AddItem
          page={page}
          part={addRole}
          text={t("role.add")}
          ownerNameId={page.focus.idOf({ spot: "heading", kind: "job", id: jobId })}
        >
          <RoleForm page={page} part={addRole} />
        </AddItem>
      </div>
    </>
  );
};

/**
 * One job of the work experience as a card, a group named by the company: the job itself, and under it its roles in the
 * order of the user. The roles stay while the form of the job is open.
 *
 * @param props - The page, the job and its moves.
 * @returns The card.
 */
export const JobCard = (props: JobCardProps) => {
  const { page, job } = props;

  return (
    <div className={cardStyles["card"]} role="group" aria-label={job.company}>
      <JobItem {...props} />
      <RoleList page={page} job={job} />
    </div>
  );
};
