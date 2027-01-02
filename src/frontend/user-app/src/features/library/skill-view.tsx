import styles from "./skills-section.module.css";

/**
 * The props of {@link SkillView}.
 */
export interface SkillViewProps {
  /** The name of the skill. */
  readonly name: string;
}

/**
 * A skill as it is read: its name on a line of its own, which wraps anywhere. The list around it draws the point.
 *
 * @param props - The name.
 * @returns The line.
 */
export const SkillView = ({ name }: SkillViewProps) => (
  <p className={styles["skill"]} dir="auto">
    {name}
  </p>
);
