import { useOrderJobs } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { AddItem } from "./add-item";
import { JobCard } from "./job-card";
import { NewJobForm } from "./job-form";
import { useItemOrder } from "./use-item-order";
import type { PagePartProps } from "./use-item-save";
import type { OpenPart } from "./use-open-part";

const addJob: OpenPart = { spot: "add", kind: "job" };

/**
 * What stands under the heading "Work experience": one card for each job in the order of the user, and after them "Add
 * a job", or the form of a new job with its first role in the place of that button.
 *
 * @param props - The page.
 * @returns The cards, and the button or the form.
 */
export const WorkPart = ({ page }: PagePartProps) => {
  const { t } = useTranslation("library");
  const orderJobs = useOrderJobs();
  const { items: jobs, movesOf } = useItemOrder({
    page,
    list: addJob,
    items: page.library.jobs,
    send: (ids) => orderJobs({ data: { ids: [...ids] } }),
    announcementOf: ({ company }, position, total) => t("announce.moved", { name: company, position, total }),
  });

  return (
    <>
      {jobs.map((job) => (
        <JobCard key={job.id} page={page} job={job} moves={movesOf(job)} />
      ))}
      <AddItem page={page} part={addJob} text={t("work.add")}>
        <NewJobForm page={page} part={addJob} />
      </AddItem>
    </>
  );
};
