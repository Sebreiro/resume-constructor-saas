import type { RefusingAnswer } from "./account-mock-scenarios";
import type { ApiFieldError } from "./errors";
import { CreateResumeRequestDto } from "./generated/model/create-resume-request-dto.zod";
import { FixedSection } from "./generated/model/fixed-section.zod";
import type { LibraryResponseDto } from "./generated/model/library-response-dto.zod";
import { OrderResumeItemsRequestDto } from "./generated/model/order-resume-items-request-dto.zod";
import { OrderSectionsRequestDto } from "./generated/model/order-sections-request-dto.zod";
import { RenameResumeRequestDto } from "./generated/model/rename-resume-request-dto.zod";
import type { ResumeItemResponseDto } from "./generated/model/resume-item-response-dto.zod";
import type { ResumeResponseDto } from "./generated/model/resume-response-dto.zod";
import type { SectionPlaceRequestDto } from "./generated/model/section-place-request-dto.zod";
import { ShowItemsRequestDto } from "./generated/model/show-items-request-dto.zod";
import { newRow } from "./library-mock-kind";
import type { LibraryRequest } from "./library-mock-kind";
import { mockLimits, readItem } from "./library-mock-values";

/**
 * The bounds of the server for a resume. They are copies of the constants of `ResumeLimits` in the backend project
 * `ResumeConstructor.Core.Domain`.
 */
const limits = { resumes: 200, itemsInTick: 500, sectionsInOrder: 207 } as const;

/**
 * What the mocked server holds for the session of a request.
 */
export interface MockedResumes {
  /** The id of the library of the account. */
  readonly libraryId: string;

  /** The library; nothing while the mock names a failure for its route, and then no id of an item is checked. */
  readonly library: LibraryResponseDto | undefined;

  /** The resumes, the newest first. */
  readonly resumes: readonly ResumeResponseDto[];
}

/**
 * What a request to a route of the resumes says: its body, the id of the resume in its path and the version in its
 * query, each only when the request has it.
 */
export type ResumeRequest = LibraryRequest;

/**
 * How a request ends: with the refusal of the server, or with the body of its answer, which a deletion has not. A
 * change also gives the resumes after it.
 */
export type ResumeRequestEnd =
  { readonly refusal: RefusingAnswer } | { readonly answer?: object; readonly resumes?: readonly ResumeResponseDto[] };

type ResumeRequestCall = (server: MockedResumes, sent: ResumeRequest) => ResumeRequestEnd;

interface LibraryList {
  readonly isOfOwnSections: boolean;
  readonly ids: readonly string[];
}

const isItem = (value: unknown): value is { readonly id: string } =>
  typeof value === "object" && value !== null && "id" in value;

/**
 * Lists every list of items in a library, also the ones inside an item, each with the ids of its items.
 */
const listsIn = (parent: object): readonly LibraryList[] =>
  Object.entries(parent).flatMap(([member, value]: [string, unknown]) => {
    const items: readonly unknown[] = Array.isArray(value) ? value : [];
    const stored = items.filter(isItem);
    return [
      { isOfOwnSections: member === "customSections", ids: stored.map(({ id }) => id) },
      ...stored.flatMap(listsIn),
    ];
  });

/**
 * Tells why the server takes no list of a request, before it compares the list with what is stored.
 */
const listErrorsOf = (
  field: string,
  entries: readonly unknown[],
  limit: number,
): readonly ApiFieldError[] | undefined => {
  if (entries.length > limit) {
    return [{ field, code: "TooLong", limit }];
  }
  return entries.length === 0 || new Set(entries).size < entries.length ? [{ field, code: "Invalid" }] : undefined;
};

const isWhole = (named: readonly string[], list: readonly string[]): boolean =>
  named.length === list.length && list.every((id) => named.includes(id));

/**
 * Changes one resume. A change without an effect gives the stored resume and raises nothing.
 *
 * @param server - What the server holds.
 * @param id - The id of the resume.
 * @param change - Gives the resume after the change, with the same revision, or a refusal.
 * @returns The end of the request.
 */
const changed = (
  server: MockedResumes,
  id: string | undefined,
  change: (resume: ResumeResponseDto) => ResumeResponseDto | RefusingAnswer,
): ResumeRequestEnd => {
  const stored = server.resumes.find((resume) => resume.id === id);
  const after = stored === undefined ? "NotFound" : change(stored);
  if (typeof after !== "object" || !("revision" in after)) {
    return { refusal: after };
  }
  const answer = JSON.stringify(after) === JSON.stringify(stored) ? after : { ...after, revision: after.revision + 1 };
  return { answer, resumes: server.resumes.map((resume) => (resume.id === id ? answer : resume)) };
};

/**
 * Writes something into the rows of the named items, and makes a row for an item that has none.
 */
const withRows = (
  resume: ResumeResponseDto,
  itemIds: readonly string[],
  valueOf: (itemId: string) => Partial<ResumeItemResponseDto>,
): ResumeResponseDto => {
  const known = new Set(resume.items.map(({ itemId }) => itemId));
  const rows = [...resume.items, ...itemIds.filter((id) => !known.has(id)).map((itemId) => ({ itemId }))];
  const named = new Set(itemIds);
  return { ...resume, items: rows.map((row) => (named.has(row.itemId) ? { ...row, ...valueOf(row.itemId) } : row)) };
};

const withPlaces = (resume: ResumeResponseDto, itemIds: readonly string[], order: readonly string[] = itemIds) =>
  withRows(resume, itemIds, (itemId) => ({ position: order.indexOf(itemId) + 1 }));

const showItems: ResumeRequestCall = (server, { id, body }) => {
  const { isShown, itemIds } = ShowItemsRequestDto.parse(body);
  const errors = listErrorsOf("itemIds", itemIds, limits.itemsInTick);
  if (errors !== undefined) {
    return { refusal: errors };
  }
  const known = server.library && new Set(listsIn(server.library).flatMap(({ ids }) => ids));
  return changed(server, id, (resume) =>
    known === undefined || itemIds.every((itemId) => known.has(itemId))
      ? withRows(resume, itemIds, () => ({ isShown }))
      : "NotFound",
  );
};

const orderItems: ResumeRequestCall = (server, { id, body }) => {
  const { itemIds } = OrderResumeItemsRequestDto.parse(body);
  const errors = listErrorsOf("itemIds", itemIds, mockLimits.itemsInList);
  if (errors !== undefined) {
    return { refusal: errors };
  }
  const lists = server.library && listsIn(server.library).filter(({ isOfOwnSections }) => !isOfOwnSections);
  return changed(server, id, (resume) => {
    if (lists?.some(({ ids }) => isWhole(itemIds, ids)) ?? true) {
      return withPlaces(resume, itemIds);
    }
    return itemIds.every((itemId) => lists?.some(({ ids }) => ids.includes(itemId))) ? "OrderChanged" : "NotFound";
  });
};

const nameOfPlace = ({ section, itemId }: SectionPlaceRequestDto): string =>
  (section === undefined) === (typeof itemId !== "string") ? "" : (section ?? itemId ?? "");

const orderSections: ResumeRequestCall = (server, { id, body }) => {
  const places = OrderSectionsRequestDto.parse(body).sections.map(nameOfPlace);
  const errors = listErrorsOf("sections", places, limits.sectionsInOrder);
  if (errors !== undefined || places.includes("")) {
    return { refusal: errors ?? [{ field: "sections", code: "Invalid" }] };
  }
  const fixed = FixedSection.options;
  const ownPlaces = places.filter((place) => !fixed.some((section) => section === place));
  const own = server.library && listsIn(server.library).find(({ isOfOwnSections }) => isOfOwnSections)?.ids;
  return changed(server, id, (resume) => {
    if (own !== undefined && !ownPlaces.every((place) => own.includes(place))) {
      return "NotFound";
    }
    return isWhole(places, [...fixed, ...(own ?? ownPlaces)])
      ? {
          ...withPlaces(resume, ownPlaces, places),
          sections: fixed.map((section) => ({ section, position: places.indexOf(section) + 1 })),
        }
      : "OrderChanged";
  });
};

const readName = (name: string | null | undefined) => readItem((read) => read.line("name", name));

const create: ResumeRequestCall = ({ libraryId, resumes }, { body }) => {
  const request = CreateResumeRequestDto.parse(body);
  const name = readName(request.name);
  if ("refusal" in name) {
    return name;
  }
  if (request.libraryId !== libraryId) {
    return { refusal: "NotFound" };
  }
  const answer: ResumeResponseDto = { ...newRow(), name: name.item, revision: 1, items: [], sections: [] };
  return resumes.length >= limits.resumes ? { refusal: "ListFull" } : { answer, resumes: [answer, ...resumes] };
};

const rename: ResumeRequestCall = (server, { id, body }) => {
  const request = RenameResumeRequestDto.parse(body);
  const name = readName(request.name);
  if ("refusal" in name) {
    return name;
  }
  return changed(server, id, (resume) => {
    if (resume.version !== request.version) {
      return "ItemChanged";
    }
    return resume.name === name.item ? resume : { ...resume, name: name.item, version: resume.version + 1 };
  });
};

const remove: ResumeRequestCall = ({ resumes }, { id, version }) => {
  const stored = resumes.find((resume) => resume.id === id);
  if (stored === undefined) {
    return { refusal: "NotFound" };
  }
  return stored.version === version
    ? { resumes: resumes.filter((resume) => resume !== stored) }
    : { refusal: "ItemChanged" };
};

const list: ResumeRequestCall = ({ libraryId, resumes }) => ({
  answer: {
    libraryId,
    resumes: resumes.map(({ id, name, version, createdAt }) => ({ id, name, version, createdAt })),
  },
});

const read: ResumeRequestCall = ({ resumes }, { id }) => {
  const answer = resumes.find((resume) => resume.id === id);
  return answer === undefined ? { refusal: "NotFound" } : { answer };
};

/**
 * For component tests only. What each route of the resumes does on the mocked server, by the name of its operation.
 * They refuse what the server refuses, in its order: first the values of the request, then a resume or an item that is
 * not there, then what does not fit what is stored.
 */
export const resumeMockCalls = {
  listResumes: list,
  createResume: create,
  getResume: read,
  renameResume: rename,
  deleteResume: remove,
  showResumeItems: showItems,
  orderResumeItems: orderItems,
  orderResumeSections: orderSections,
} as const satisfies Readonly<Record<string, ResumeRequestCall>>;
