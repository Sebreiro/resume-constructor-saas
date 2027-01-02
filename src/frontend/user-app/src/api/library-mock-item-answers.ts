import { AddBulletRequestDto } from "./generated/model/add-bullet-request-dto.zod";
import { AddCertificationRequestDto } from "./generated/model/add-certification-request-dto.zod";
import { AddContactRequestDto } from "./generated/model/add-contact-request-dto.zod";
import { AddCustomItemRequestDto } from "./generated/model/add-custom-item-request-dto.zod";
import { AddCustomSectionRequestDto } from "./generated/model/add-custom-section-request-dto.zod";
import { AddEducationRequestDto } from "./generated/model/add-education-request-dto.zod";
import { AddJobRequestDto } from "./generated/model/add-job-request-dto.zod";
import { AddProjectRequestDto } from "./generated/model/add-project-request-dto.zod";
import { AddSkillGroupRequestDto } from "./generated/model/add-skill-group-request-dto.zod";
import { AddSkillRequestDto } from "./generated/model/add-skill-request-dto.zod";
import { AddSpokenLanguageRequestDto } from "./generated/model/add-spoken-language-request-dto.zod";
import { AddSummaryRequestDto } from "./generated/model/add-summary-request-dto.zod";
import type { BulletResponseDto } from "./generated/model/bullet-response-dto.zod";
import type { CertificationResponseDto } from "./generated/model/certification-response-dto.zod";
import type { ContactResponseDto } from "./generated/model/contact-response-dto.zod";
import type { CustomItemResponseDto } from "./generated/model/custom-item-response-dto.zod";
import type { CustomSectionResponseDto } from "./generated/model/custom-section-response-dto.zod";
import { EditBulletRequestDto } from "./generated/model/edit-bullet-request-dto.zod";
import { EditCertificationRequestDto } from "./generated/model/edit-certification-request-dto.zod";
import { EditContactRequestDto } from "./generated/model/edit-contact-request-dto.zod";
import { EditCustomItemRequestDto } from "./generated/model/edit-custom-item-request-dto.zod";
import { EditCustomSectionRequestDto } from "./generated/model/edit-custom-section-request-dto.zod";
import { EditEducationRequestDto } from "./generated/model/edit-education-request-dto.zod";
import { EditJobRequestDto } from "./generated/model/edit-job-request-dto.zod";
import { EditProjectRequestDto } from "./generated/model/edit-project-request-dto.zod";
import { EditRoleRequestDto } from "./generated/model/edit-role-request-dto.zod";
import { EditSkillGroupRequestDto } from "./generated/model/edit-skill-group-request-dto.zod";
import { EditSkillRequestDto } from "./generated/model/edit-skill-request-dto.zod";
import { EditSpokenLanguageRequestDto } from "./generated/model/edit-spoken-language-request-dto.zod";
import { EditSummaryRequestDto } from "./generated/model/edit-summary-request-dto.zod";
import type { EducationResponseDto } from "./generated/model/education-response-dto.zod";
import type { JobResponseDto } from "./generated/model/job-response-dto.zod";
import type { LibraryResponseDto } from "./generated/model/library-response-dto.zod";
import type { ProjectResponseDto } from "./generated/model/project-response-dto.zod";
import { RoleRequestDto } from "./generated/model/role-request-dto.zod";
import type { RoleResponseDto } from "./generated/model/role-response-dto.zod";
import { SaveProfileRequestDto } from "./generated/model/save-profile-request-dto.zod";
import type { SkillGroupResponseDto } from "./generated/model/skill-group-response-dto.zod";
import type { SkillResponseDto } from "./generated/model/skill-response-dto.zod";
import type { SpokenLanguageResponseDto } from "./generated/model/spoken-language-response-dto.zod";
import type { SummaryResponseDto } from "./generated/model/summary-response-dto.zod";
import { callsOf, newRow, textOf } from "./library-mock-kind";
import type { KindCalls, LibraryCall, LibraryRequest, ListChange, StoredRow } from "./library-mock-kind";
import { mockLimits, readItem } from "./library-mock-values";
import type { ValueReader } from "./library-mock-values";

/**
 * The kinds of item the mock knows, as the operations of the contract name one item and a whole list. Every operation
 * of a kind follows from the two names: `addContact`, `editContact`, `deleteContact` and `orderContacts`.
 */
export const libraryMockKindNames = [
  ["Contact", "Contacts"],
  ["Job", "Jobs"],
  ["Role", "Roles"],
  ["Bullet", "Bullets"],
  ["Summary", "Summaries"],
  ["Education", "Education"],
  ["SkillGroup", "SkillGroups"],
  ["Skill", "Skills"],
  ["SpokenLanguage", "SpokenLanguages"],
  ["Project", "Projects"],
  ["Certification", "Certifications"],
  ["CustomSection", "CustomSections"],
  ["CustomItem", "CustomItems"],
] as const;

type KindName = (typeof libraryMockKindNames)[number][0];

type ListName = (typeof libraryMockKindNames)[number][1];

/**
 * For component tests only. The calls of the library API a mock can answer, by the names of their operations.
 */
export type LibraryOperationName = "saveProfile" | `${"add" | "edit" | "delete"}${KindName}` | `order${ListName}`;

/**
 * For component tests only. A call the app sent to the library API.
 */
export interface SentLibraryRequest extends LibraryRequest {
  /** The operation. */
  readonly operation: LibraryOperationName;
}

/**
 * Reads the label of a contact. Only a contact of the type "Other" has one, and it must have one.
 */
const labelOf = (read: ValueReader, { type, label }: Pick<AddContactRequestDto, "type" | "label">): string | null => {
  if (type === "Other") {
    return read.line("label", label);
  }
  if (read.optionalLine("label", label) !== null) {
    read.refuse("label", "Invalid");
  }
  return null;
};

const roleOf = (
  row: StoredRow,
  read: ValueReader,
  { title, start, end, location }: RoleRequestDto,
  bullets: BulletResponseDto[] = [],
): RoleResponseDto => {
  const values = { title: read.line("title", title), start: read.line("start", start) };
  const [, last] = read.dates(["start", "end"], values.start, end);
  return {
    ...row,
    ...values,
    end: last,
    location: read.optionalLine("location", location),
    bullets,
  };
};

const changeJobs = (library: LibraryResponseDto, change: ListChange<JobResponseDto>): LibraryResponseDto => ({
  ...library,
  jobs: change(library.jobs),
});

const changeSkillGroups = (library: LibraryResponseDto, change: ListChange<SkillGroupResponseDto>) => ({
  ...library,
  skillGroups: change(library.skillGroups),
});

const changeSections = (library: LibraryResponseDto, change: ListChange<CustomSectionResponseDto>) => ({
  ...library,
  customSections: change(library.customSections),
});

/**
 * Reads what an education entry, a project and an item of an own section share: two dates and a text, each of which may
 * be missing.
 */
const datedTextOf = (read: ValueReader, request: Pick<AddCustomItemRequestDto, "start" | "end" | "runs">) => {
  const [start, end] = read.dates(["start", "end"], request.start, request.end);
  return { start, end, runs: read.optionalText(request.runs) };
};

/**
 * The calls of each kind. A kind with a list of its own changes that list of the library; a kind under another one
 * changes the list of each of its parents.
 */
export const libraryMockCalls = {
  Contact: /* @__PURE__ */ callsOf<ContactResponseDto, AddContactRequestDto, EditContactRequestDto>({
    change: (library, change) => ({ ...library, contacts: change(library.contacts) }),
    add: AddContactRequestDto,
    edit: EditContactRequestDto,
    itemOf: (row, read, { type, value, label }) => ({
      ...row,
      type,
      value: read.line("value", value, type === "Phone" ? mockLimits.phone : mockLimits.link),
      label: labelOf(read, { type, label }),
    }),
  }),
  Job: /* @__PURE__ */ callsOf<JobResponseDto, AddJobRequestDto, EditJobRequestDto>({
    change: changeJobs,
    add: AddJobRequestDto,
    edit: EditJobRequestDto,
    itemOf: (row, read, request, stored) => ({
      ...row,
      company: read.line("company", request.company),
      description: read.optionalLine("description", request.description, mockLimits.description),
      roles: "role" in request ? [roleOf(newRow(), read.inside("role"), request.role)] : (stored?.roles ?? []),
    }),
  }),
  Role: /* @__PURE__ */ callsOf<RoleResponseDto, RoleRequestDto, EditRoleRequestDto>({
    change: (library, change) =>
      changeJobs(library, (jobs) => jobs.map((job) => ({ ...job, roles: change(job.roles, job.id) }))),
    add: RoleRequestDto,
    edit: EditRoleRequestDto,
    itemOf: (row, read, request, stored) => roleOf(row, read, request, stored?.bullets),
  }),
  Bullet: /* @__PURE__ */ callsOf<BulletResponseDto, AddBulletRequestDto, EditBulletRequestDto>({
    change: (library, change) =>
      changeJobs(library, (jobs) =>
        jobs.map((job) => ({
          ...job,
          roles: job.roles.map((role) => ({ ...role, bullets: change(role.bullets, role.id) })),
        })),
      ),
    add: AddBulletRequestDto,
    edit: EditBulletRequestDto,
    itemOf: (row, read, { runs }) => ({ ...row, runs: read.text(runs) }),
  }),
  Summary: /* @__PURE__ */ callsOf<SummaryResponseDto, AddSummaryRequestDto, EditSummaryRequestDto>({
    change: (library, change) => ({ ...library, summaries: change(library.summaries) }),
    add: AddSummaryRequestDto,
    edit: EditSummaryRequestDto,
    itemOf: (row, read, { label, runs }) => ({
      ...row,
      runs: read.text(runs),
      label: read.optionalLine("label", label),
    }),
  }),
  Education: /* @__PURE__ */ callsOf<EducationResponseDto, AddEducationRequestDto, EditEducationRequestDto>({
    change: (library, change) => ({ ...library, education: change(library.education) }),
    add: AddEducationRequestDto,
    edit: EditEducationRequestDto,
    itemOf: (row, read, request) => ({
      ...row,
      qualification: read.line("qualification", request.qualification),
      institution: read.line("institution", request.institution),
      location: read.optionalLine("location", request.location),
      ...datedTextOf(read, request),
    }),
  }),
  SkillGroup: /* @__PURE__ */ callsOf<SkillGroupResponseDto, AddSkillGroupRequestDto, EditSkillGroupRequestDto>({
    change: changeSkillGroups,
    add: AddSkillGroupRequestDto,
    edit: EditSkillGroupRequestDto,
    itemOf: (row, read, { name }, stored) => ({ ...row, name: read.line("name", name), skills: stored?.skills ?? [] }),
  }),
  Skill: /* @__PURE__ */ callsOf<SkillResponseDto, AddSkillRequestDto, EditSkillRequestDto>({
    change: (library, change) =>
      changeSkillGroups(library, (groups) =>
        groups.map((group) => ({ ...group, skills: change(group.skills, group.id) })),
      ),
    add: AddSkillRequestDto,
    edit: EditSkillRequestDto,
    itemOf: (row, read, { name }) => ({ ...row, name: read.line("name", name) }),
  }),
  SpokenLanguage: /* @__PURE__ */ callsOf<
    SpokenLanguageResponseDto,
    AddSpokenLanguageRequestDto,
    EditSpokenLanguageRequestDto
  >({
    change: (library, change) => ({ ...library, spokenLanguages: change(library.spokenLanguages) }),
    add: AddSpokenLanguageRequestDto,
    edit: EditSpokenLanguageRequestDto,
    itemOf: (row, read, { name, level }) => {
      const line = read.line("name", name);
      if (level === undefined) {
        read.refuse("level", "Invalid");
      }
      return { ...row, name: line, level: level ?? "A1" };
    },
  }),
  Project: /* @__PURE__ */ callsOf<ProjectResponseDto, AddProjectRequestDto, EditProjectRequestDto>({
    change: (library, change) => ({ ...library, projects: change(library.projects) }),
    add: AddProjectRequestDto,
    edit: EditProjectRequestDto,
    itemOf: (row, read, request) => ({
      ...row,
      name: read.line("name", request.name),
      link: read.optionalLine("link", request.link, mockLimits.link),
      ...datedTextOf(read, request),
    }),
  }),
  Certification: /* @__PURE__ */ callsOf<
    CertificationResponseDto,
    AddCertificationRequestDto,
    EditCertificationRequestDto
  >({
    change: (library, change) => ({ ...library, certifications: change(library.certifications) }),
    add: AddCertificationRequestDto,
    edit: EditCertificationRequestDto,
    itemOf: (row, read, { name, issuer, issued, expires, link }) => {
      const values = { name: read.line("name", name), issuer: read.optionalLine("issuer", issuer) };
      const [first, last] = read.dates(["issued", "expires"], issued, expires);
      return {
        ...row,
        ...values,
        issued: first,
        expires: last,
        link: read.optionalLine("link", link, mockLimits.link),
      };
    },
  }),
  CustomSection: /* @__PURE__ */ callsOf<
    CustomSectionResponseDto,
    AddCustomSectionRequestDto,
    EditCustomSectionRequestDto
  >({
    change: changeSections,
    add: AddCustomSectionRequestDto,
    edit: EditCustomSectionRequestDto,
    itemOf: (row, read, { title }, stored) => ({
      ...row,
      title: read.line("title", title),
      items: stored?.items ?? [],
    }),
  }),
  CustomItem: /* @__PURE__ */ callsOf<CustomItemResponseDto, AddCustomItemRequestDto, EditCustomItemRequestDto>({
    change: (library, change) =>
      changeSections(library, (sections) =>
        sections.map((section) => ({ ...section, items: change(section.items, section.id) })),
      ),
    add: AddCustomItemRequestDto,
    edit: EditCustomItemRequestDto,
    itemOf: (row, read, request) => ({
      ...row,
      title: read.line("title", request.title),
      subtitle: read.optionalLine("subtitle", request.subtitle),
      ...datedTextOf(read, request),
    }),
  }),
} satisfies Readonly<Record<KindName, KindCalls>>;

/**
 * Tells whether a change gives a library more items than the server lets it hold, those of every kind together.
 */
export const isOverfull = (before: LibraryResponseDto, after: LibraryResponseDto): boolean => {
  const [countBefore = 0, countAfter = 0] = [before, after].map((library) =>
    Object.values(libraryMockCalls).reduce((count, { countIn }) => count + countIn(library), 0),
  );
  return countAfter > mockLimits.itemsInLibrary && countAfter > countBefore;
};

/**
 * Saves the profile. A library without one is at no version, and the call names none then.
 */
export const saveMockedProfile: LibraryCall = (library, { body }) => {
  const { libraryId, fullName, location, version } = SaveProfileRequestDto.parse(body);
  const checked = readItem((read) => ({
    version: (version ?? 0) + 1,
    fullName: read.line("fullName", fullName),
    location: read.optionalLine("location", location),
  }));
  if ("refusal" in checked || library === undefined) {
    return checked;
  }
  if (library.libraryId !== libraryId) {
    return { refusal: "NotFound" };
  }
  const { item } = checked;
  const { profile } = library;
  if ((profile?.version ?? undefined) !== (version ?? undefined)) {
    return { refusal: "ItemChanged" };
  }
  return profile && textOf({ ...profile, ...item, version }) === textOf(profile)
    ? { item: profile, library }
    : { item, library: { ...library, profile: item } };
};
