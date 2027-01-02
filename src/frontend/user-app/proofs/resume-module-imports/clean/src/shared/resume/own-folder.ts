import type { Job } from "./neighbour";
import { companyOf } from "./neighbour";

export type { Job } from "./neighbour";

/**
 * Reads a property that has the name of an object of the browser, which is no use of that object.
 *
 * @param job - The job.
 * @returns The company and the place.
 */
export const jobLine = (job: Job): string => `${companyOf(job)}, ${job.location}`;
