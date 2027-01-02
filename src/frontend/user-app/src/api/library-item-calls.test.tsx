import { QueryClient, QueryClientProvider, QueryObserver } from "@tanstack/react-query";
import type { PropsWithChildren } from "react";
import { expect, onTestFinished, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import {
  useAddCertification,
  useAddEducation,
  useAddProject,
  useAddSpokenLanguage,
  useAddSummary,
  useDeleteCertification,
  useDeleteEducation,
  useDeleteProject,
  useDeleteSpokenLanguage,
  useDeleteSummary,
  useEditCertification,
  useEditEducation,
  useEditProject,
  useEditSpokenLanguage,
  useEditSummary,
  useOrderCertifications,
  useOrderEducation,
  useOrderProjects,
  useOrderSpokenLanguages,
  useOrderSummaries,
} from "./library-flat-calls";
import {
  useAddCustomItem,
  useAddCustomSection,
  useAddSkill,
  useAddSkillGroup,
  useDeleteCustomItem,
  useDeleteCustomSection,
  useDeleteSkill,
  useDeleteSkillGroup,
  useEditCustomItem,
  useEditCustomSection,
  useEditSkill,
  useEditSkillGroup,
  useOrderCustomItems,
  useOrderCustomSections,
  useOrderSkillGroups,
  useOrderSkills,
} from "./library-grouped-calls";
import { libraryReads, mockFilledLibrary, sentLibraryRequests } from "./library-mock-scenarios";
import type { LibraryOperationName } from "./library-mock-scenarios";
import type { LibraryChange } from "./library-call";
import { libraryQueryOptions } from "./library-query";
import type { LibraryResponseDto } from "./library-query";
import { applyAccountMock, applyLibraryMock } from "./mock-worker";

const { queryKey: libraryKey } = libraryQueryOptions();

const { libraryId } = mockFilledLibrary;

/**
 * A stored item, as far as every kind has the same members.
 */
interface StoredItem {
  readonly id: string;
  readonly version: number;
  readonly createdAt: string;
}

/**
 * The four calls of a kind with the values of the test. Each one gets only what the test learns while it runs.
 */
interface TestedCalls {
  readonly add: () => Promise<LibraryChange<StoredItem>>;
  readonly edit: (id: string, version: number) => Promise<LibraryChange<StoredItem>>;
  readonly order: (ids: string[]) => Promise<unknown>;
  readonly remove: (id: string, version: number) => Promise<LibraryChange>;
}

/**
 * One kind in the table of the test.
 */
interface KindRow {
  /** The operations in the order add, edit, order, delete. */
  readonly operations: readonly [
    LibraryOperationName,
    LibraryOperationName,
    LibraryOperationName,
    LibraryOperationName,
  ];

  /** The id in the path of the add and of the order; left out for a kind with a list of its own. */
  readonly parentId?: string;

  /** Finds the list of the kind in a library; the one under the parent for a kind that has one. */
  readonly listIn: (library: LibraryResponseDto) => readonly StoredItem[];

  /** The values of the add. */
  readonly added: object;

  /** The values of the edit, which leave out every value that may be missing. */
  readonly edited: object;

  /** What the server answers for a value the edit leaves out. */
  readonly removed: object;

  /** The hooks of the kind. */
  readonly useCalls: () => TestedCalls;
}

const skillGroupId = mockFilledLibrary.skillGroups[0]?.id ?? "";

const customSectionId = mockFilledLibrary.customSections[0]?.id ?? "";

const summary = { label: "For museums", runs: [{ text: "Restores old maps", bold: true }] };

const summaryEdit = { runs: [{ text: "Restores maps", bold: false }] };

const education = {
  qualification: "Course in Sailing",
  institution: "Harbour School",
  location: "Faro",
  start: "2017",
  end: "2018-06",
  runs: [{ text: "Crossed a bay", bold: false }],
};

const educationEdit = { qualification: "Course in Rowing", institution: "Harbour School" };

const language = { name: "Esperanto", level: "C1" } as const;

const languageEdit = { name: "Esperanto", level: "Native" } as const;

const project = {
  name: "Tide table",
  link: "https://tide.example.test",
  start: "2023-01",
  end: "2023-04",
  runs: [{ text: "Prints on one page", bold: false }],
};

const projectEdit = { name: "Tide chart" };

const certification = {
  name: "Radio licence",
  issuer: "Harbour Office",
  issued: "2021",
  expires: "2031",
  link: "https://radio.example.test",
};

const certificationEdit = { name: "Radio permit" };

const skillGroup = { name: "Boats" };

const skillGroupEdit = { name: "Small boats" };

const skill = { name: "Knots" };

const skillEdit = { name: "Splicing" };

const section = { title: "Talks given" };

const sectionEdit = { title: "Talks and walks" };

const item = {
  title: "Harbour festival",
  subtitle: "Stage team",
  start: "2015-07",
  end: "2015-08",
  runs: [{ text: "Lit the pier", bold: false }],
};

const itemEdit = { title: "Harbour day" };

const rows: readonly KindRow[] = [
  {
    operations: ["addSummary", "editSummary", "orderSummaries", "deleteSummary"],
    listIn: ({ summaries }) => summaries,
    added: summary,
    edited: summaryEdit,
    removed: { label: null },
    useCalls: () => {
      const [add, edit, order, remove] = [useAddSummary(), useEditSummary(), useOrderSummaries(), useDeleteSummary()];
      return {
        add: () => add({ data: { libraryId, ...summary } }),
        edit: (summaryId, version) => edit({ summaryId, data: { version, ...summaryEdit } }),
        order: (ids) => order({ data: { ids } }),
        remove: (summaryId, version) => remove({ summaryId, params: { version } }),
      };
    },
  },
  {
    operations: ["addEducation", "editEducation", "orderEducation", "deleteEducation"],
    listIn: ({ education }) => education,
    added: education,
    edited: educationEdit,
    removed: { location: null, start: null, end: null, runs: null },
    useCalls: () => {
      const [add, edit, order, remove] = [
        useAddEducation(),
        useEditEducation(),
        useOrderEducation(),
        useDeleteEducation(),
      ];
      return {
        add: () => add({ data: { libraryId, ...education } }),
        edit: (educationId, version) => edit({ educationId, data: { version, ...educationEdit } }),
        order: (ids) => order({ data: { ids } }),
        remove: (educationId, version) => remove({ educationId, params: { version } }),
      };
    },
  },
  {
    operations: ["addSpokenLanguage", "editSpokenLanguage", "orderSpokenLanguages", "deleteSpokenLanguage"],
    listIn: ({ spokenLanguages }) => spokenLanguages,
    added: language,
    edited: languageEdit,
    removed: {},
    useCalls: () => {
      const [add, edit, order, remove] = [
        useAddSpokenLanguage(),
        useEditSpokenLanguage(),
        useOrderSpokenLanguages(),
        useDeleteSpokenLanguage(),
      ];
      return {
        add: () => add({ data: { libraryId, ...language } }),
        edit: (spokenLanguageId, version) => edit({ spokenLanguageId, data: { version, ...languageEdit } }),
        order: (ids) => order({ data: { ids } }),
        remove: (spokenLanguageId, version) => remove({ spokenLanguageId, params: { version } }),
      };
    },
  },
  {
    operations: ["addProject", "editProject", "orderProjects", "deleteProject"],
    listIn: ({ projects }) => projects,
    added: project,
    edited: projectEdit,
    removed: { link: null, start: null, end: null, runs: null },
    useCalls: () => {
      const [add, edit, order, remove] = [useAddProject(), useEditProject(), useOrderProjects(), useDeleteProject()];
      return {
        add: () => add({ data: { libraryId, ...project } }),
        edit: (projectId, version) => edit({ projectId, data: { version, ...projectEdit } }),
        order: (ids) => order({ data: { ids } }),
        remove: (projectId, version) => remove({ projectId, params: { version } }),
      };
    },
  },
  {
    operations: ["addCertification", "editCertification", "orderCertifications", "deleteCertification"],
    listIn: ({ certifications }) => certifications,
    added: certification,
    edited: certificationEdit,
    removed: { issuer: null, issued: null, expires: null, link: null },
    useCalls: () => {
      const [add, edit, order, remove] = [
        useAddCertification(),
        useEditCertification(),
        useOrderCertifications(),
        useDeleteCertification(),
      ];
      return {
        add: () => add({ data: { libraryId, ...certification } }),
        edit: (certificationId, version) => edit({ certificationId, data: { version, ...certificationEdit } }),
        order: (ids) => order({ data: { ids } }),
        remove: (certificationId, version) => remove({ certificationId, params: { version } }),
      };
    },
  },
  {
    operations: ["addSkillGroup", "editSkillGroup", "orderSkillGroups", "deleteSkillGroup"],
    listIn: ({ skillGroups }) => skillGroups,
    added: skillGroup,
    edited: skillGroupEdit,
    removed: { skills: [] },
    useCalls: () => {
      const [add, edit, order, remove] = [
        useAddSkillGroup(),
        useEditSkillGroup(),
        useOrderSkillGroups(),
        useDeleteSkillGroup(),
      ];
      return {
        add: () => add({ data: { libraryId, ...skillGroup } }),
        edit: (skillGroupId, version) => edit({ skillGroupId, data: { version, ...skillGroupEdit } }),
        order: (ids) => order({ data: { ids } }),
        remove: (skillGroupId, version) => remove({ skillGroupId, params: { version } }),
      };
    },
  },
  {
    operations: ["addSkill", "editSkill", "orderSkills", "deleteSkill"],
    parentId: skillGroupId,
    listIn: ({ skillGroups }) => skillGroups[0]?.skills ?? [],
    added: skill,
    edited: skillEdit,
    removed: {},
    useCalls: () => {
      const [add, edit, order, remove] = [useAddSkill(), useEditSkill(), useOrderSkills(), useDeleteSkill()];
      return {
        add: () => add({ skillGroupId, data: skill }),
        edit: (skillId, version) => edit({ skillId, data: { version, ...skillEdit } }),
        order: (ids) => order({ skillGroupId, data: { ids } }),
        remove: (skillId, version) => remove({ skillId, params: { version } }),
      };
    },
  },
  {
    operations: ["addCustomSection", "editCustomSection", "orderCustomSections", "deleteCustomSection"],
    listIn: ({ customSections }) => customSections,
    added: section,
    edited: sectionEdit,
    removed: { items: [] },
    useCalls: () => {
      const [add, edit, order, remove] = [
        useAddCustomSection(),
        useEditCustomSection(),
        useOrderCustomSections(),
        useDeleteCustomSection(),
      ];
      return {
        add: () => add({ data: { libraryId, ...section } }),
        edit: (customSectionId, version) => edit({ customSectionId, data: { version, ...sectionEdit } }),
        order: (ids) => order({ data: { ids } }),
        remove: (customSectionId, version) => remove({ customSectionId, params: { version } }),
      };
    },
  },
  {
    operations: ["addCustomItem", "editCustomItem", "orderCustomItems", "deleteCustomItem"],
    parentId: customSectionId,
    listIn: ({ customSections }) => customSections[0]?.items ?? [],
    added: item,
    edited: itemEdit,
    removed: { subtitle: null, start: null, end: null, runs: null },
    useCalls: () => {
      const [add, edit, order, remove] = [
        useAddCustomItem(),
        useEditCustomItem(),
        useOrderCustomItems(),
        useDeleteCustomItem(),
      ];
      return {
        add: () => add({ customSectionId, data: item }),
        edit: (customItemId, version) => edit({ customItemId, data: { version, ...itemEdit } }),
        order: (ids) => order({ customSectionId, data: { ids } }),
        remove: (customItemId, version) => remove({ customItemId, params: { version } }),
      };
    },
  },
];

const cases = rows.map((row) => ({ name: row.operations[0].slice("add".length), ...row }));

/**
 * Renders the calls of a kind for a signed-in user, with a page that shows the filled library.
 *
 * @param row - The kind.
 * @returns The calls, the list of the kind on the page, and how many requests for the library came after its first one.
 */
const renderCalls = async ({ useCalls, listIn }: KindRow) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary });
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  onTestFinished(new QueryObserver(client, libraryQueryOptions()).subscribe(() => undefined));
  await expect.poll(() => client.getQueryData(libraryKey)).toBeDefined();
  const readsBefore = libraryReads();
  const wrapper = (props: PropsWithChildren) => <QueryClientProvider client={client} {...props} />;
  const { result } = await renderHook(useCalls, { wrapper });

  return {
    calls: result.current,
    listNow: () => listIn(client.getQueryData(libraryKey) ?? mockFilledLibrary),
    readsAgain: () => libraryReads() - readsBefore,
  };
};

test.for(cases)("$name: adds one at the end, edits it, sends the order and deletes one", async (row) => {
  const { calls, listNow, readsAgain } = await renderCalls(row);
  const stored = row.listIn(mockFilledLibrary);
  const [first] = stored;
  const inPath = row.parentId === undefined ? {} : { id: row.parentId };

  const { item: added } = await calls.add();
  const afterAdd = listNow();
  const { item: edited } = await calls.edit(added.id, 1);
  const ids = [added.id, ...stored.map(({ id }) => id)];
  await calls.order(ids);
  const readsAfterOrder = readsAgain();
  await calls.remove(first?.id ?? "", 1);

  const rowOfAdded = { id: added.id, createdAt: added.createdAt };
  expect(added).toMatchObject({ version: 1, ...row.added });
  expect(afterAdd).toEqual([...stored, added]);
  expect(edited).toEqual({ ...rowOfAdded, version: 2, ...row.removed, ...row.edited });
  expect(listNow()).toEqual([edited, ...stored.slice(1)]);
  const [add, edit, order, remove] = row.operations;
  expect(sentLibraryRequests()).toEqual([
    { operation: add, ...inPath, body: { ...(row.parentId === undefined ? { libraryId } : {}), ...row.added } },
    { operation: edit, id: added.id, body: { version: 1, ...row.edited } },
    { operation: order, ...inPath, body: { ids } },
    { operation: remove, id: first?.id, version: 1 },
  ]);
  expect([readsAfterOrder, readsAgain()]).toEqual([2, 3]);
});

test.for(cases)("$name: an older version is refused, sent once, and the stored item stays", async (row) => {
  const { calls, listNow, readsAgain } = await renderCalls(row);
  const [first] = row.listIn(mockFilledLibrary);
  const refusal = { status: 409, code: "ItemChanged" };

  await expect(calls.edit(first?.id ?? "", 7)).rejects.toMatchObject(refusal);
  await expect(calls.remove(first?.id ?? "", 7)).rejects.toMatchObject(refusal);

  expect(listNow()).toEqual(row.listIn(mockFilledLibrary));
  expect(sentLibraryRequests().map(({ operation }) => operation)).toEqual([row.operations[1], row.operations[3]]);
  expect(readsAgain()).toBe(0);
});
