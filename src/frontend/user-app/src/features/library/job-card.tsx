import { useDeleteJob, useOrderJobs } from "@/api";
import type { JobResponseDto } from "@/api";
import { isolatedName, useTranslation } from "@/shared/i18n";
import { JobDetails } from "@/shared/library-view";
import { ItemSection } from "./item-section";
import type { ListKind } from "./list-kind";
import { roleList } from "./role-item";

/**
 * Gives the question before the delete of a job, which says how many roles and bullets go with it, as the page shows
 * them. A job without a bullet names its roles only.
 */
const useJobQuestion = (): ((job: JobResponseDto) => string) => {
  const { t } = useTranslation("library");

  return ({ company, roles }) => {
    const bulletCount = roles.reduce((sum, { bullets }) => sum + bullets.length, 0);
    const counted = { name: isolatedName(company), roles: t("count.roles", { count: roles.length }) };
    return bulletCount === 0
      ? t("delete.job", counted)
      : t("delete.jobWithBullets", { ...counted, bullets: t("count.bullets", { count: bulletCount }) });
  };
};

/**
 * The jobs of the work experience. Each one is a card, a group named by the company: the company and the description,
 * and under them its roles.
 */
export const jobList: ListKind<JobResponseDto> = {
  kind: "job",
  look: "group",
  textOf: (job) => <JobDetails job={job} />,
  listOf: (page, { id, company: name, roles }) => (
    <ItemSection page={page} kind={roleList} items={roles} owner={{ id, name }} />
  ),
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("work.add"),
      nameOf: ({ company }) => company,
      questionOf: useJobQuestion(),
      confirmText: t("delete.confirmJob"),
    };
  },
  useListCalls: () => {
    const [deleteJob, orderJobs] = [useDeleteJob(), useOrderJobs()];
    return {
      remove: (jobId, params) => deleteJob({ jobId, params }),
      order: (data) => orderJobs({ data }),
    };
  },
};
