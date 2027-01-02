import type { ItemRows } from "./library-index";
import { indexOfLibrary, inOrder, isShown } from "./library-index";
import type {
  LibraryBullet,
  LibraryInput,
  LibraryJob,
  LibraryRole,
  LibraryRun,
  ResolvedHead,
  ResolvedJob,
  ResolvedResume,
  ResolvedRole,
  ResolvedRun,
  ResolvedSection,
  ResolvedText,
  ResumeInput,
} from "./resume-types";

/**
 * Takes the items out of a list that the resume does not show, and puts the others into the order of the resume.
 */
type ShownOf = <Item extends { readonly id: string }>(items: readonly Item[]) => readonly Item[];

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

const toText = ({ id, runs }: LibraryBullet): ResolvedText => ({ id, runs: runs.map(toRun) });

const toRole = ({ id, title, start, end, location, bullets }: LibraryRole, shownOf: ShownOf): ResolvedRole =>
  withoutMissing({ id, title, start, end, location, bullets: shownOf(bullets).map(toText) });

const toJob = ({ id, company, description, roles }: LibraryJob, shownOf: ShownOf): ResolvedJob =>
  withoutMissing({ id, company, description, roles: shownOf(roles).map((role) => toRole(role, shownOf)) });

const headOf = ({ profile }: LibraryInput): ResolvedHead =>
  withoutMissing({ name: profile?.fullName, location: profile?.location, contacts: [] });

const sectionsOf = (library: LibraryInput, shownOf: ShownOf): readonly ResolvedSection[] => {
  const sections: readonly ResolvedSection[] = [
    { kind: "WorkExperience", items: shownOf(library.jobs).map((job) => toJob(job, shownOf)) },
  ];
  return sections.filter(({ items }) => items.length > 0);
};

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
  return { format: 1, head: headOf(library), sections: sectionsOf(library, shownBy(library, rows)) };
};
