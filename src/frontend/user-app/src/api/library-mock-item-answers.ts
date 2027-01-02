import { AddBulletRequestDto } from "./generated/model/add-bullet-request-dto.zod";
import { AddContactRequestDto } from "./generated/model/add-contact-request-dto.zod";
import { AddJobRequestDto } from "./generated/model/add-job-request-dto.zod";
import { AddSpokenLanguageRequestDto } from "./generated/model/add-spoken-language-request-dto.zod";
import type { BulletResponseDto } from "./generated/model/bullet-response-dto.zod";
import type { ContactResponseDto } from "./generated/model/contact-response-dto.zod";
import { EditBulletRequestDto } from "./generated/model/edit-bullet-request-dto.zod";
import { EditContactRequestDto } from "./generated/model/edit-contact-request-dto.zod";
import { EditJobRequestDto } from "./generated/model/edit-job-request-dto.zod";
import { EditRoleRequestDto } from "./generated/model/edit-role-request-dto.zod";
import { EditSpokenLanguageRequestDto } from "./generated/model/edit-spoken-language-request-dto.zod";
import type { JobResponseDto } from "./generated/model/job-response-dto.zod";
import type { LibraryResponseDto } from "./generated/model/library-response-dto.zod";
import { RoleRequestDto } from "./generated/model/role-request-dto.zod";
import type { RoleResponseDto } from "./generated/model/role-response-dto.zod";
import { SaveProfileRequestDto } from "./generated/model/save-profile-request-dto.zod";
import type { SpokenLanguageResponseDto } from "./generated/model/spoken-language-response-dto.zod";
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
  ["SpokenLanguage", "SpokenLanguages"],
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
