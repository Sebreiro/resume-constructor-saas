import { useDateTexts } from "./date-texts";
import { levelOf, useLevelText } from "./language-levels";
import { DatedTextLines } from "./stored-lines";
import type { StoredDatedText, StoredDates } from "./stored-lines";
import { StoredLink } from "./stored-link";
import styles from "./stored-lines.module.css";

/**
 * The props of {@link JobDetails}.
 */
export interface JobDetailsProps {
  /** The job. */
  readonly job: {
    /** Its description in one line. */
    readonly description?: string | null | undefined;
  };
}

/**
 * What stands under the company of a job: its description in one line, when it has one.
 *
 * @param props - The job.
 * @returns The line, or nothing.
 */
export const JobDetails = ({ job: { description } }: JobDetailsProps) =>
  description ? (
    <p className={styles["line"]} dir="auto">
      {description}
    </p>
  ) : null;

/**
 * The props of {@link RoleDetails}.
 */
export interface RoleDetailsProps {
  /** The role. */
  readonly role: StoredDates & {
    /** The place of work. */
    readonly location?: string | null | undefined;
  };
}

/**
 * What stands under the title of a role: its dates, and its location when it has one.
 *
 * @param props - The role.
 * @returns The lines.
 */
export const RoleDetails = ({ role: { start, end, location } }: RoleDetailsProps) => {
  const { rangeText } = useDateTexts();

  return (
    <>
      <p className={styles["line"]}>{rangeText(start, end)}</p>
      {location ? (
        <p className={styles["location"]} dir="auto">
          {location}
        </p>
      ) : null}
    </>
  );
};

/**
 * The props of {@link EducationDetails}.
 */
export interface EducationDetailsProps {
  /** The entry. */
  readonly education: StoredDatedText & {
    /** The school or the university. */
    readonly institution: string;

    /** Where it is. */
    readonly location?: string | null | undefined;
  };
}

/**
 * What stands under the qualification of an education entry: the institution, then the dates, the location and the
 * details, each only when it is given.
 *
 * @param props - The entry.
 * @returns The lines.
 */
export const EducationDetails = ({ education }: EducationDetailsProps) => (
  <>
    <p className={styles["line"]} dir="auto">
      {education.institution}
    </p>
    <DatedTextLines item={education}>
      {education.location ? (
        <p className={styles["location"]} dir="auto">
          {education.location}
        </p>
      ) : null}
    </DatedTextLines>
  </>
);

/**
 * The props of {@link LanguageLevelText}.
 */
export interface LanguageLevelTextProps {
  /** The level, by its name in the contract. */
  readonly level: string;
}

/**
 * The level of a language in the words of the select. A level the app does not know would be left out, and its name not
 * shown, but the page never gets one: the schema of the answer refuses it first, and then the library does not load.
 *
 * @param props - The level.
 * @returns The line, or nothing.
 */
export const LanguageLevelText = ({ level }: LanguageLevelTextProps) => {
  const textOf = useLevelText();
  const known = levelOf(level);

  return known === undefined ? null : <p className={styles["line"]}>{textOf(known)}</p>;
};

/**
 * The props of {@link ProjectDetails}.
 */
export interface ProjectDetailsProps {
  /** The project. */
  readonly project: StoredDatedText & {
    /** The address of its page. */
    readonly link?: string | null | undefined;
  };
}

/**
 * What stands under the name of a project: the dates, the link in a new tab and the description, each only when it is
 * given. An address that is not allowed as a link is plain text.
 *
 * @param props - The project.
 * @returns The lines; nothing for a project with a name alone.
 */
export const ProjectDetails = ({ project }: ProjectDetailsProps) => (
  <DatedTextLines item={project}>
    {project.link ? (
      <p className={styles["line"]} dir="auto">
        <StoredLink address={project.link} />
      </p>
    ) : null}
  </DatedTextLines>
);

/**
 * The props of {@link CertificationLines}. Each value may be missing: then it is left out or null.
 */
export interface CertificationLinesProps {
  /** Who issued it. */
  readonly issuer: string | null | undefined;

  /** The written form of the date it was issued on. */
  readonly issued: string | null | undefined;

  /** The written form of the last date it is valid on. */
  readonly expires: string | null | undefined;

  /** The address of its page. */
  readonly link: string | null | undefined;
}

/**
 * What stands under the name of a certification, each only when it is given: who issued it, when, until when it is
 * valid, and its link. An address that is not safe is plain text.
 *
 * @param props - The values.
 * @returns The lines.
 */
export const CertificationLines = ({ issuer, issued, expires, link }: CertificationLinesProps) => {
  const { issuedText, validUntilText } = useDateTexts();

  return (
    <>
      {issuer == null ? null : (
        <p className={styles["line"]} dir="auto">
          {issuer}
        </p>
      )}
      {issued == null ? null : <p className={styles["line"]}>{issuedText(issued)}</p>}
      {expires == null ? null : <p className={styles["line"]}>{validUntilText(expires)}</p>}
      {link == null ? null : (
        <p className={styles["line"]} dir="auto">
          <StoredLink address={link} />
        </p>
      )}
    </>
  );
};

/**
 * What an item of an own section says under its title. Each part may be missing: then it is left out or null.
 */
export interface OwnItemLines extends StoredDatedText {
  /** The organization or the place. */
  readonly subtitle?: string | null | undefined;
}

/**
 * The props of {@link OwnItemView}.
 */
export interface OwnItemViewProps {
  /** The values of the item. */
  readonly item: OwnItemLines;
}

/**
 * An item of an own section as it is read under its title: the organization or the place, the dates and the
 * description, each only when it is given. An item with a title alone shows nothing here.
 *
 * @param props - The item.
 * @returns The lines.
 */
export const OwnItemView = ({ item }: OwnItemViewProps) => (
  <>
    {item.subtitle ? (
      <p className={styles["line"]} dir="auto">
        {item.subtitle}
      </p>
    ) : null}
    <DatedTextLines item={item} />
  </>
);
