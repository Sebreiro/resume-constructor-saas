import type { ProjectResponseDto } from "@/api";
import { ProjectDetails } from "@/shared/library-view";
import styles from "./item-text.module.css";

/**
 * The props of a part that shows a stored project.
 */
interface StoredProjectProps {
  /** The stored project. */
  readonly project: ProjectResponseDto;
}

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
