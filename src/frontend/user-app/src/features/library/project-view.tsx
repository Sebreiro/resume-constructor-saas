import type { ProjectResponseDto } from "@/api";
import { DatedTextLines } from "./dated-text";
import { StoredLink } from "./web-link";
import styles from "./item-text.module.css";

/**
 * The props of a part that shows a stored project.
 */
interface StoredProjectProps {
  /** The stored project. */
  readonly project: ProjectResponseDto;
}

/**
 * What stands under the name of a project: the dates, the link in a new tab and the description, each only when it is
 * given. An address that is not allowed as a link is plain text.
 *
 * @param props - The project.
 * @returns The lines; nothing for a project with a name alone.
 */
export const ProjectDetails = ({ project }: StoredProjectProps) => (
  <DatedTextLines item={project}>
    {project.link ? (
      <p className={styles["line"]} dir="auto">
        <StoredLink address={project.link} />
      </p>
    ) : null}
  </DatedTextLines>
);

/**
 * A stored project as its whole text, for a place where its name is no heading.
 *
 * @param props - The project.
 * @returns The name and the lines under it.
 */
export const ProjectText = ({ project }: StoredProjectProps) => (
  <div>
    <p className={styles["name"]} dir="auto">
      {project.name}
    </p>
    <ProjectDetails project={project} />
  </div>
);
