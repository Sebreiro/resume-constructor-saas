import { expect, test } from "vitest";
import { mockFilledLibrary } from "@/api";
import type { LibraryResponseDto } from "@/api";
import { headingNear } from "./library-rows";

const contactId = "01980000-0000-7000-8000-000000000011";

const jobId = "01980000-0000-7000-8000-000000000021";

const roleId = "01980000-0000-7000-8000-000000000031";

const bulletId = "01980000-0000-7000-8000-000000000041";

const withoutContacts: LibraryResponseDto = { ...mockFilledLibrary, contacts: [] };

const withoutJobs: LibraryResponseDto = { ...mockFilledLibrary, jobs: [] };

const withoutRoles: LibraryResponseDto = {
  ...mockFilledLibrary,
  jobs: mockFilledLibrary.jobs.map((job) => ({ ...job, roles: [] })),
};

const withoutBullets: LibraryResponseDto = {
  ...mockFilledLibrary,
  jobs: mockFilledLibrary.jobs.map((job) => ({ ...job, roles: job.roles.map((role) => ({ ...role, bullets: [] })) })),
};

const [contacts, work] = [{ kind: "contact" }, { kind: "job" }] as const;

const [job, role] = [
  { kind: "job", id: jobId },
  { kind: "role", id: roleId },
] as const;

test.for([
  {
    gone: "a contact",
    part: { spot: "edit", kind: "contact", id: contactId },
    now: withoutContacts,
    heading: contacts,
  },
  { gone: "a job", part: { spot: "edit", kind: "job", id: jobId }, now: withoutJobs, heading: work },
  { gone: "a role", part: { spot: "edit", kind: "role", id: roleId }, now: withoutRoles, heading: job },
  { gone: "a role with its job", part: { spot: "edit", kind: "role", id: roleId }, now: withoutJobs, heading: work },
  { gone: "the job of a new role", part: { spot: "add", kind: "role", id: jobId }, now: withoutJobs, heading: work },
  { gone: "a bullet", part: { spot: "edit", kind: "bullet", id: bulletId }, now: withoutBullets, heading: role },
  {
    gone: "a bullet with its role",
    part: { spot: "edit", kind: "bullet", id: bulletId },
    now: withoutRoles,
    heading: job,
  },
  {
    gone: "a bullet with its job",
    part: { spot: "edit", kind: "bullet", id: bulletId },
    now: withoutJobs,
    heading: work,
  },
  {
    gone: "the role of a new bullet",
    part: { spot: "add", kind: "bullet", id: roleId },
    now: withoutRoles,
    heading: job,
  },
  {
    gone: "a new contact that no page showed",
    part: { spot: "add", kind: "contact" },
    now: withoutContacts,
    heading: contacts,
  },
  { gone: "a deleted role", part: { spot: "delete", kind: "role", id: roleId }, now: withoutRoles, heading: job },
] as const)("focus goes to the nearest heading that is left: $gone", ({ part, now, heading }) => {
  expect(headingNear(mockFilledLibrary, now, part)).toEqual({ spot: "heading", id: undefined, ...heading });
});
