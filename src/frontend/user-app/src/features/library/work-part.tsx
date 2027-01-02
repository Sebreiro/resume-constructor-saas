import { ItemSection } from "./item-section";
import { jobList } from "./job-card";
import type { PagePartProps } from "./library-page";

/**
 * What stands under the heading "Work experience": one card for each job in the order of the user, and after them "Add
 * a job", or the form of a new job with its first role in the place of that button.
 *
 * @param props - The page.
 * @returns The cards, and the button or the form.
 */
export const WorkPart = ({ page }: PagePartProps) => (
  <ItemSection page={page} kind={jobList} items={page.library.jobs} />
);
