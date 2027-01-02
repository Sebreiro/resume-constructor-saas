import type { ItemRows } from "./library-index";
import { indexOfLibrary, inOrder, isShown } from "./library-index";
import type {
  LibraryCertification,
  LibraryContact,
  LibraryDetails,
  LibraryEducation,
  LibraryInput,
  LibraryItem,
  LibraryJob,
  LibraryLanguage,
  LibraryOwnItem,
  LibraryProject,
  LibraryRole,
  LibraryRun,
  LibrarySkill,
  ResolvedCertification,
  ResolvedContact,
  ResolvedEducation,
  ResolvedHead,
  ResolvedJob,
  ResolvedLanguage,
  ResolvedOwnItem,
  ResolvedProject,
  ResolvedResume,
  ResolvedRole,
  ResolvedRun,
  ResolvedSection,
  ResolvedSkill,
  ResolvedText,
  ResumeInput,
} from "./resume-types";

/**
 * Takes the items out of a list of the library that the resume does not show, and puts the others into the order of
 * the resume.
 */
type ShownOf = <Item extends LibraryItem>(items: readonly Item[]) => readonly Item[];

/**
 * The members of an object that always have a value, and the others as members that can be missing.
 */
type WithoutMissing<Values> = {
  readonly [Name in keyof Values as Values[Name] extends NonNullable<Values[Name]> ? Name : never]: Values[Name];
} & {
  readonly [Name in keyof Values as Values[Name] extends NonNullable<Values[Name]> ? never : Name]?: NonNullable<
    Values[Name]
  >;
};

/**
 * Leaves out every member without a value. It is the one place where null of the library becomes a missing member.
 *
 * @param values - The members; the ones with null or undefined are left out.
 * @returns The members that have a value, in the same order.
 */
function withoutMissing<Values extends object>(values: Values): WithoutMissing<Values>;
function withoutMissing(values: object): object {
  return Object.fromEntries(
    Object.entries<unknown>({ ...values }).filter(([, value]) => value !== null && value !== undefined),
  );
}

const toRun = ({ text, bold, link }: LibraryRun): ResolvedRun => withoutMissing({ text, bold, link });

const toText = ({ id, runs }: { readonly id: string; readonly runs: readonly LibraryRun[] }): ResolvedText => ({
  id,
  runs: runs.map(toRun),
});

const toContact = ({ id, type, value, label }: LibraryContact): ResolvedContact =>
  withoutMissing({ id, type, value, label });

const toRole = ({ id, title, start, end, location, bullets }: LibraryRole, shownOf: ShownOf): ResolvedRole =>
  withoutMissing({ id, title, location, start, end, bullets: shownOf(bullets).map(toText) });

const toJob = ({ id, company, description, roles }: LibraryJob, shownOf: ShownOf): ResolvedJob =>
  withoutMissing({ id, company, description, roles: shownOf(roles).map((role) => toRole(role, shownOf)) });

const detailsOf = ({ start, end, runs }: LibraryDetails) => ({ start, end, runs: runs?.map(toRun) });

const toEducation = (entry: LibraryEducation): ResolvedEducation => {
  const { id, qualification, institution, location } = entry;
  return withoutMissing({ id, qualification, institution, location, ...detailsOf(entry) });
};

const toSkill = ({ id, name }: LibrarySkill): ResolvedSkill => ({ id, name });

const toLanguage = ({ id, name, level }: LibraryLanguage): ResolvedLanguage => ({ id, name, level });

const toProject = ({ id, name, link, ...rest }: LibraryProject): ResolvedProject =>
  withoutMissing({ id, name, link, ...detailsOf(rest) });

const toCertification = (entry: LibraryCertification): ResolvedCertification => {
  const { id, name, issuer, issued, expires, link } = entry;
  return withoutMissing({ id, name, link, issuer, issued, expires });
};

const toOwnItem = ({ id, title, subtitle, ...rest }: LibraryOwnItem): ResolvedOwnItem =>
  withoutMissing({ id, title, subtitle, ...detailsOf(rest) });

const headOf = ({ profile, contacts }: LibraryInput, shownOf: ShownOf): ResolvedHead =>
  withoutMissing({
    name: profile?.fullName,
    location: profile?.location,
    contacts: shownOf(contacts).map(toContact),
  });

/**
 * Gives every section of a library with what the resume shows of it, in the order of the library page.
 */
const everySection = (library: LibraryInput, shownOf: ShownOf): readonly ResolvedSection[] => [
  { kind: "Summaries", items: shownOf(library.summaries).map(toText) },
  { kind: "WorkExperience", items: shownOf(library.jobs).map((job) => toJob(job, shownOf)) },
  { kind: "Education", items: shownOf(library.education).map(toEducation) },
  {
    kind: "Skills",
    items: shownOf(library.skillGroups).map(({ id, name, skills }) => ({
      id,
      name,
      skills: shownOf(skills).map(toSkill),
    })),
  },
  { kind: "Languages", items: shownOf(library.spokenLanguages).map(toLanguage) },
  { kind: "Projects", items: shownOf(library.projects).map(toProject) },
  { kind: "Certifications", items: shownOf(library.certifications).map(toCertification) },
  ...shownOf(library.customSections).map(({ id, title, items }) => ({
    kind: "Own" as const,
    id,
    title,
    items: shownOf(items).map(toOwnItem),
  })),
];

const shownBy = (library: LibraryInput, rows: ItemRows): ShownOf => {
  const index = indexOfLibrary(library);
  return (items) => {
    const shown = items.filter(({ id }) => {
      const indexed = index.get(id);
      return indexed !== undefined && isShown(rows, indexed);
    });
    return inOrder(shown, ({ id }) => rows.get(id)?.position);
  };
};

/**
 * Says what a resume shows and in which order. It is the only place that knows it: the preview, the files and
 * everything that compares resumes read this value. The same two inputs always give the same value, in whatever order
 * the rows of the resume come, and neither input is changed.
 *
 * @param library - The library of this moment, as the server answers it.
 * @param resume - The stored resume: which items it shows, and the places it gives them.
 * @returns The content of the resume, as plain JSON.
 */
export const resolveResume = (library: LibraryInput, resume: ResumeInput): ResolvedResume => {
  const rows: ItemRows = new Map(resume.items.map((row) => [row.itemId, row]));
  const places = new Map(resume.sections.map(({ section, position }) => [section, position]));
  const shownOf = shownBy(library, rows);
  const sections = everySection(library, shownOf).filter(({ items }) => items.length > 0);
  return {
    format: 1,
    head: headOf(library, shownOf),
    sections: inOrder(sections, (section) =>
      section.kind === "Own" ? rows.get(section.id)?.position : places.get(section.kind),
    ),
  };
};
