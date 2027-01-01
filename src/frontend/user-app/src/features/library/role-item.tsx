import type { RoleResponseDto } from "@/api";
import { useDateTexts } from "./date-texts";
import { ItemHeading } from "./item-heading";
import type { LibraryPage } from "./use-item-save";
import styles from "./work-part.module.css";

/**
 * The props of {@link RoleItem}.
 */
export interface RoleItemProps {
  /** The library page. */
  readonly page: LibraryPage;

  /** The stored role. */
  readonly role: RoleResponseDto;
}

/**
 * One role of a job, a group named by its title: the title, the dates and the location when there is one.
 *
 * @param props - The page and the role.
 * @returns The group.
 */
export const RoleItem = ({ page, role }: RoleItemProps) => {
  const { rangeText } = useDateTexts();

  return (
    <div className={styles["section"]} role="group" aria-label={role.title}>
      <ItemHeading page={page} level={4} item={{ kind: "role", id: role.id }} text={role.title} />
      <p className={styles["line"]}>{rangeText(role.start, role.end)}</p>
      {role.location ? (
        <p className={styles["location"]} dir="auto">
          {role.location}
        </p>
      ) : null}
    </div>
  );
};
