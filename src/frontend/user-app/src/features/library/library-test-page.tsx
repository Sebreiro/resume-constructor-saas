import { useQuery } from "@tanstack/react-query";
import type { ReactElement, ReactNode } from "react";
import { expect, onTestFinished, vi } from "vitest";
import { page } from "vitest/browser";
import type { Locator } from "vitest/browser";
import {
  ApiHttpError,
  applyAccountMock,
  applyLibraryMock,
  libraryQueryOptions,
  mockCreatedAt,
  mockEmptyLibrary,
} from "@/api";
import type {
  BulletResponseDto,
  ContactResponseDto,
  JobResponseDto,
  LibraryMock,
  LibraryResponseDto,
  ProblemCode,
  RoleResponseDto,
} from "@/api";
import { setLanguage } from "@/shared/i18n";
import { AnnouncementRegion, useAnnouncement } from "@/shared/page-parts";
import { renderScreen } from "@/shared/testing";
import { itemFormCases } from "./item-form-cases";
import type { ItemFormKind } from "./item-form-cases";
import { LibraryScreen, isAnyButton } from "./library-screen";
import type { LibraryPage } from "./library-page";
import type { LibrarySection } from "./library-sections";
import { sectionCases } from "./section-cases";
import type { ListSection } from "./section-cases";
import { useLibraryPage } from "./use-library-page";

/**
 * The headings of a loaded library in the order of the page, each with its level and its text in the two languages.
 */
const headingTexts = [
  ["H2", "Profile", "Perfil"],
  ["H3", "Contacts", "Contactos"],
  ["H2", "Summaries", "Resúmenes"],
  ["H2", "Work experience", "Experiencia laboral"],
  ["H2", "Education", "Formación"],
  ["H2", "Skills", "Habilidades"],
  ["H2", "Languages", "Idiomas"],
  ["H2", "Projects", "Proyectos"],
  ["H2", "Certifications", "Certificaciones"],
  ["H2", "Your own sections", "Secciones propias"],
] as const;

/**
 * The headings a loaded library always has, whatever it holds: in each language the level and the text of each one, in
 * the order of the page, as {@link headingsIn} reads them.
 */
export const sectionHeadings = {
  en: headingTexts.map(([level, text]) => [level, text]),
  es: headingTexts.map(([level, , text]) => [level, text]),
};

/**
 * Reads the headings of the sections and of the parts inside them, and none of an item.
 *
 * @param container - The element of the page.
 * @returns The level and the text of each heading, in the order of the page.
 */
export const headingsIn = (container: Element) =>
  [...container.querySelectorAll("section > h2, section > h3")].map(({ tagName, textContent }) => [
    tagName,
    textContent,
  ]);

/**
 * Makes the id of an item of {@link testItem}.
 *
 * @param number - The number of the item, from 1 to 99,999; no two items of a test share it.
 * @returns The id.
 */
export const testItemId = (number: number): string =>
  `01980000-0000-7000-8000-0000009${String(number).padStart(5, "0")}`;

/**
 * Makes a stored item of any kind from the values that only its kind has.
 *
 * @typeParam Values - The values.
 * @param number - The number of the item, which makes its id: see {@link testItemId}.
 * @param values - The values.
 * @returns The item in its first version.
 */
export const testItem = <Values extends object>(number: number, values: Values) => ({
  id: testItemId(number),
  version: 1,
  createdAt: mockCreatedAt,
  ...values,
});

/**
 * One stored item for the list of each section beside the contacts and the jobs, in the order of the page. The group of
 * skills holds one skill and the own section one item. Their ids are those of the numbers 1 to 9.
 */
export const sectionLists = {
  summaries: [testItem(1, { label: "Backend roles", runs: [{ text: "Builds quiet systems", bold: false }] })],
  education: [testItem(2, { qualification: "Diploma in Testing", institution: "Example University" })],
  skillGroups: [testItem(3, { name: "Example tools", skills: [testItem(4, { name: "Sample editor" })] })],
  spokenLanguages: [testItem(5, { name: "Esperanto", level: "C1" })],
  projects: [testItem(6, { name: "Example planner" })],
  certifications: [testItem(7, { name: "Example certificate" })],
  customSections: [testItem(8, { title: "Volunteering", items: [testItem(9, { title: "Example festival" })] })],
} satisfies Partial<LibraryResponseDto>;

/**
 * An e-mail address of the library. It has the id of the one in the filled library of the mock.
 */
export const testEmail: ContactResponseDto = {
  id: "01980000-0000-7000-8000-000000000011",
  version: 1,
  createdAt: mockCreatedAt,
  type: "Email",
  value: "ada@example.test",
};

/**
 * A phone number of the library.
 */
export const testPhone: ContactResponseDto = {
  id: "01980000-0000-7000-8000-000000000013",
  version: 1,
  createdAt: mockCreatedAt,
  type: "Phone",
  value: "+351 900 000 000",
};

/**
 * Makes a phone number as a contact.
 *
 * @param number - The last figure of its id.
 * @param value - The phone number, or a text in its place.
 * @returns The contact.
 */
export const testContact = (number: number, value: string): ContactResponseDto => ({
  id: `01980000-0000-7000-8000-00000000000${String(number)}`,
  version: 1,
  createdAt: mockCreatedAt,
  type: "Phone",
  value,
});

/**
 * Makes a stored bullet.
 *
 * @param number - The number of the bullet, from 1 to 999, which makes its id; no two bullets of a test share it.
 * @param text - Its text.
 * @returns The bullet.
 */
export const testBullet = (number: number, text: string): BulletResponseDto => ({
  id: `01980000-0000-7000-8000-000000004${String(number).padStart(3, "0")}`,
  version: 1,
  createdAt: mockCreatedAt,
  runs: [{ text, bold: false, link: null }],
});

/**
 * Makes a stored role that the person still holds, without a location and without bullets.
 *
 * @param number - The number of the role, from 1 to 999, which makes its id; no two roles of a test share it.
 * @param title - Its title.
 * @param values - The values that are others.
 * @returns The role.
 */
export const testRole = (number: number, title: string, values: Partial<RoleResponseDto> = {}): RoleResponseDto => ({
  id: `01980000-0000-7000-8000-000000003${String(number).padStart(3, "0")}`,
  version: 1,
  createdAt: mockCreatedAt,
  title,
  start: "2021-03",
  end: null,
  location: null,
  bullets: [],
  ...values,
});

/**
 * A role the person still holds.
 */
export const seniorRole = testRole(1, "Senior engineer", { location: "Lisbon" });

/**
 * A role that has ended.
 */
export const juniorRole = testRole(2, "Engineer", { start: "2019", end: "2021-02" });

/**
 * Makes a stored job without a description.
 *
 * @param number - The number of the job, from 1 to 999, which makes its id; no two jobs of a test share it.
 * @param company - Its company.
 * @param roles - Its roles.
 * @returns The job.
 */
export const testJob = (number: number, company: string, ...roles: readonly RoleResponseDto[]): JobResponseDto => ({
  id: `01980000-0000-7000-8000-000000002${String(number).padStart(3, "0")}`,
  version: 1,
  createdAt: mockCreatedAt,
  company,
  description: null,
  roles: [...roles],
});

/**
 * Makes a library of the signed-in user that holds what it is given and nothing else.
 *
 * @param lists - The lists by their names in the library, such as `summaries`, and the profile.
 * @returns The library, with every other list empty.
 */
export const libraryWith = (lists: Partial<Omit<LibraryResponseDto, "libraryId">>): LibraryResponseDto => ({
  ...mockEmptyLibrary,
  ...lists,
});

/**
 * Makes a library of the signed-in user that holds only jobs.
 *
 * @param jobs - The jobs.
 * @returns The library.
 */
export const withJobs = (...jobs: readonly JobResponseDto[]): LibraryResponseDto => libraryWith({ jobs: [...jobs] });

/**
 * Makes a library whose one job "Example Works" has the one role "Senior engineer".
 *
 * @param bullets - The bullets of the role.
 * @returns The library.
 */
export const withBullets = (...bullets: readonly BulletResponseDto[]): LibraryResponseDto =>
  withJobs(testJob(1, "Example Works", testRole(1, "Senior engineer", { bullets: [...bullets] })));

/**
 * The library of {@link withBullets} after another tab put another role in the place of its one.
 */
export const otherRole = withJobs(testJob(1, "Example Works", testRole(2, "Engineer")));

/**
 * The text of a move that was refused because the list has other items by now.
 */
export const listChangedText =
  "This list was changed in another tab or on another device. It is now shown as it is saved. " +
  "Move the item again if you still want to.";

/**
 * The text of the delete of a role that is the only one of its job.
 */
export const lastRoleText =
  "This is the only role of the job, so it cannot be deleted. Delete the whole job, or add another role first.";

/**
 * The error of a text on one line that is longer than 200 characters.
 */
export const tooLongText = "This can have 200 characters at most.";

/**
 * The error of a text with a character that no text may hold.
 */
export const wrongCharacterText =
  "This text holds a character that cannot be saved. Delete the text and type it again.";

/**
 * The languages of the app, each with the text of "Edit", which tells a test that the page is in the language.
 */
export const languageRows = [
  { language: "en", edit: "Edit" },
  { language: "es", edit: "Editar" },
] as const;

/**
 * Shows the page in a language and waits until it does. At least one "Edit" stands on the page.
 *
 * @param row - The language.
 */
export const showLanguage = async ({ language, edit }: (typeof languageRows)[number]): Promise<void> => {
  await setLanguage(language);
  await expect.element(page.getByText(edit, { exact: true }).first()).toBeVisible();
};

/**
 * Measures the free space between two parts of the page that stand one under the other.
 *
 * @param upper - The upper part.
 * @param lower - The lower part.
 * @returns The distance in whole pixels.
 */
export const gapBetween = (upper: Locator, lower: Locator): number =>
  Math.round(lower.element().getBoundingClientRect().top - upper.element().getBoundingClientRect().bottom);

/**
 * Finds the right edge of what stands in a part of the page, for a test that looks for a text that runs out of it.
 *
 * @param part - The part.
 * @returns The place of the right edge that is furthest to the right, in pixels. It is endless for a part that is not
 * there or is empty, so a test that measures nothing fails.
 */
export const rightmostIn = (part: Element | null | undefined): number => {
  const edges = [...(part?.querySelectorAll("*") ?? [])].map((inner) => inner.getBoundingClientRect().right);
  return edges.length === 0 ? Infinity : Math.max(...edges);
};

/**
 * The width a page of 320 pixels leaves for the library, in pixels: a component test draws the library without the
 * gutters of 24 pixels beside it.
 */
export const phoneWidth = 320 - 2 * 24;

/**
 * Gives the page another size until the test ends.
 *
 * @param width - The width in pixels.
 */
export const resizePage = async (width: number): Promise<void> => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(width, 800);
};

/**
 * Finds a heading by its whole text.
 *
 * @param name - The text.
 * @returns The heading.
 */
export const heading = (name: string): Locator => page.getByRole("heading", { name, exact: true });

/**
 * Finds a button by its whole name: its text, and then the item it belongs to.
 *
 * @param name - The name.
 * @returns The button.
 */
export const button = (name: string): Locator => page.getByRole("button", { name, exact: true });

/**
 * Finds a field of the open form by its label. Only one form is open at a time.
 *
 * @param label - The whole text of the label.
 * @returns The field.
 */
export const formField = (label: string): Locator => page.getByRole("form").getByLabelText(label, { exact: true });

/**
 * Makes the error of a refused change, for a test that stands in for the call.
 *
 * @param code - The problem code of the answer.
 * @returns The error.
 */
export const refusalOf = (code: ProblemCode): ApiHttpError =>
  new ApiHttpError(409, { title: "Refused", status: 409, code });

/**
 * The props of {@link LibraryTestPage}.
 */
export interface LibraryTestPageProps {
  /** Draws the parts of the test with what every part of the page works with. */
  readonly children: (page: LibraryPage) => ReactNode;
}

const TestParts = ({ library, children }: LibraryTestPageProps & { readonly library: LibraryResponseDto }) => {
  const { announceRef, announce } = useAnnouncement();

  return (
    <>
      <AnnouncementRegion announceRef={announceRef} emptiesOn={isAnyButton} />
      {children(useLibraryPage(library, { announce, onSavedNotRead: vi.fn() }))}
    </>
  );
};

/**
 * A library page with the parts of a test, for a kind of item the real page does not show yet. It has the announcement
 * region, and shows nothing until the library is there.
 *
 * @param props - The parts.
 * @returns The page.
 */
export const LibraryTestPage = ({ children }: LibraryTestPageProps) => {
  const { data } = useQuery(libraryQueryOptions());

  return data === undefined ? null : <TestParts library={data}>{children}</TestParts>;
};

/**
 * Renders a page of the library for a signed-in user.
 *
 * @param ui - The page.
 * @param mock - The state of the library API.
 * @returns What `renderScreen` gives.
 */
export const renderWithLibrary = async (ui: ReactElement, mock: LibraryMock) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock(mock);
  return renderScreen(ui, { path: "/library" });
};

/**
 * Renders the library page of a signed-in user and waits until the library is on it.
 *
 * @param mock - The state of the library API.
 * @returns The query client, the element of the page, and the readers of the texts of a section by its id, of the
 * names of the jobs and of the roles in the order of the page, and of the announcement region.
 */
export const renderLibraryScreen = async (mock: LibraryMock) => {
  const { screen, queryClient } = await renderWithLibrary(<LibraryScreen />, mock);
  await expect.element(heading("Contacts")).toBeVisible();
  const textsIn = (section: LibrarySection["id"], selector: string) =>
    [...screen.container.querySelectorAll(`#${section} ${selector}`)].map((part) => part.textContent);

  return {
    queryClient,
    container: screen.container,
    textsIn,
    jobsNow: () => textsIn("experience", "[role='group'] h3"),
    rolesNow: () => textsIn("experience", "h4"),
    announced: () => screen.container.querySelector("[role='status']")?.textContent,
  };
};

/**
 * Renders the library page with the library of {@link withBullets}.
 *
 * @param bullets - The bullets.
 * @returns What {@link renderLibraryScreen} gives, and the reader of the texts of the bullets.
 */
export const renderBullets = async (...bullets: readonly BulletResponseDto[]) => {
  const rendered = await renderLibraryScreen({ library: withBullets(...bullets) });
  return { ...rendered, bulletsNow: () => rendered.textsIn("experience", "[role='group'] li p[dir]") };
};

/**
 * The cases every form of the library passes, for a form that stands on the library page itself.
 *
 * @param kind - The form, without its page.
 */
export const formCases = (kind: Omit<ItemFormKind, "page">): void => {
  itemFormCases({ ...kind, page: <LibraryScreen /> });
};

/**
 * What a kind of item gives {@link kindCases}: its two forms and its list, each without the page it stands on.
 *
 * @typeParam Item - A stored item of the kind.
 */
export interface KindCases<Item> {
  /** The form of a stored item. */
  readonly edit: Omit<ItemFormKind, "page">;

  /** The form of a new item. */
  readonly add: Omit<ItemFormKind, "page">;

  /** The list. */
  readonly list: Omit<ListSection<Item>, "page">;
}

/**
 * The cases every kind of item passes, on the library page itself: those of a form for a stored item and for a new one,
 * and those of a list. The test file of a kind calls it once, at its top level.
 *
 * @typeParam Item - A stored item of the kind.
 * @param kind - The two forms and the list.
 */
export const kindCases = <Item extends { readonly id: string; readonly version: number }>({
  edit,
  add,
  list,
}: KindCases<Item>): void => {
  formCases(edit);
  formCases(add);
  sectionCases({ ...list, page: <LibraryScreen /> });
};
