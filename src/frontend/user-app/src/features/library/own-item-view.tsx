import { DatedTextLines } from "@/shared/library-view";
import type { StoredDatedText } from "@/shared/library-view";
import styles from "./item-text.module.css";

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
