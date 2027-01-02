/**
 * A job of a library.
 */
export interface Job {
  readonly company: string;
  readonly location: string;
}

/**
 * Names the company of a job.
 *
 * @param job - The job.
 * @returns The company.
 */
export const companyOf = ({ company }: Job): string => company;
