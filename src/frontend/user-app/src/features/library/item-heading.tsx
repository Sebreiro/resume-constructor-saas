import type { LibraryPage } from "./use-item-save";
import type { ItemPlace } from "./use-library-focus";
import { MoveProblem } from "./move-problem";
import styles from "./item-heading.module.css";

/**
 * The props of {@link ItemHeading}.
 */
export interface ItemHeadingProps {
  /** The library page. */
  readonly page: LibraryPage;

  /** The level of the heading. */
  readonly level: 2 | 3 | 4;

  /** What the heading names: an item with its id, or a list of the page by the kind of its items. */
  readonly item: ItemPlace;

  /** The text of the heading. */
  readonly text: string;
}

const headingTags = { 2: "h2", 3: "h3", 4: "h4" } as const;

/**
 * The heading of a part of the library page or of an item that holds a list. It takes focus after something has left
 * its list, and is no stop of the Tab key. The text of a move whose item has left stands directly under it. Its element
 * id is the one of its place, so a part and a button can be named by it.
 *
 * @param props - The page, the level, what the heading names and its text.
 * @returns The heading, and the text of a move when there is one for it.
 */
export const ItemHeading = ({ page, level, item, text }: ItemHeadingProps) => {
  const Heading = headingTags[level];
  const place = { ...item, spot: "heading" } as const;

  return (
    <>
      <Heading id={page.focus.idOf(place)} className={styles["heading"]} tabIndex={-1} dir="auto">
        {text}
      </Heading>
      <MoveProblem page={page} place={place} />
    </>
  );
};
