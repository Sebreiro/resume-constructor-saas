import { memo } from "react";
import type { ReactNode } from "react";
import { FormattedText } from "@/shared/formatted-text";
import {
  CertificationLines,
  EducationDetails,
  JobDetails,
  LanguageLevelText,
  OwnItemView,
  ProjectDetails,
  RoleDetails,
  toTextRuns,
} from "@/shared/library-view";
import type { ResolvedJob, ResolvedRole, ResolvedSection, ResolvedSkillGroup } from "@/shared/resume";
import styles from "./resume-content.module.css";

/**
 * The name of a kind of section.
 */
export type SectionKind = ResolvedSection["kind"];

/**
 * The item of each kind of section.
 */
export type SectionItems = {
  readonly [Kind in SectionKind]: Extract<ResolvedSection, { readonly kind: Kind }>["items"][number];
};

/**
 * The props of {@link ContentItem}.
 *
 * @typeParam Kind - The kind of the section the item stands in.
 */
export interface ContentItemProps<Kind extends SectionKind> {
  /** The kind of its section, which says what the item is. */
  readonly kind: Kind;

  /** The item. */
  readonly item: SectionItems[Kind];
}

const nameLine = (name: string): ReactNode => (
  <h5 className={styles["heading"]} dir="auto">
    {name}
  </h5>
);

const RoleLines = ({ role }: { readonly role: ResolvedRole }) => (
  <div className={styles["role"]} data-place={role.id}>
    <h6 className={styles["heading"]} dir="auto">
      {role.title}
    </h6>
    <RoleDetails role={role} />
    {role.bullets.length === 0 ? null : (
      <ul className={styles["points"]}>
        {role.bullets.map(({ id, runs }) => (
          <li key={id} data-place={id}>
            <FormattedText runs={toTextRuns(runs)} />
          </li>
        ))}
      </ul>
    )}
  </div>
);

const JobLines = ({ job }: { readonly job: ResolvedJob }) => (
  <>
    {nameLine(job.company)}
    <JobDetails job={job} />
    {job.roles.map((role) => (
      <RoleLines key={role.id} role={role} />
    ))}
  </>
);

const SkillGroupLines = ({ group }: { readonly group: ResolvedSkillGroup }) => (
  <>
    {nameLine(group.name)}
    <ul className={styles["points"]}>
      {group.skills.map(({ id, name }) => (
        <li key={id} data-place={id}>
          <span dir="auto">{name}</span>
        </li>
      ))}
    </ul>
  </>
);

/**
 * What an item of each kind of section says. A kind without an entry does not compile.
 */
const linesOf: { readonly [Kind in SectionKind]: (item: SectionItems[Kind]) => ReactNode } = {
  Summaries: ({ runs }) => <FormattedText runs={toTextRuns(runs)} />,
  WorkExperience: (job) => <JobLines job={job} />,
  Education: (education) => (
    <>
      {nameLine(education.qualification)}
      <EducationDetails education={education} />
    </>
  ),
  Skills: (group) => <SkillGroupLines group={group} />,
  Languages: ({ name, level }) => (
    <>
      {nameLine(name)}
      <LanguageLevelText level={level} />
    </>
  ),
  Projects: (project) => (
    <>
      {nameLine(project.name)}
      <ProjectDetails project={project} />
    </>
  ),
  Certifications: ({ name, issuer, issued, expires, link }) => (
    <>
      {nameLine(name)}
      <CertificationLines issuer={issuer} issued={issued} expires={expires} link={link} />
    </>
  ),
  Own: (item) => (
    <>
      {nameLine(item.title)}
      <OwnItemView item={item} />
    </>
  ),
};

const DrawnItem = <Kind extends SectionKind>({ kind, item }: ContentItemProps<Kind>) => (
  <div className={styles["item"]} data-place={item.id}>
    {linesOf[kind](item)}
  </div>
);

/**
 * One item of a section of the content with everything that stands under it: its name as a heading, when its kind has
 * one, and the lines the library page shows too. A part without a value is left out. The item is drawn again only when
 * it gets another object, so a change of one item leaves the others as they are when the rest of the value is shared.
 *
 * The item and each part under it carry their id in `data-place`, by which the area around them finds what has changed.
 *
 * @param props - The kind of the section and the item.
 * @returns The lines.
 */
export const ContentItem = memo(DrawnItem) as typeof DrawnItem;
