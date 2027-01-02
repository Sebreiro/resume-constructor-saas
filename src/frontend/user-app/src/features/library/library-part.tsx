import type { ReactNode } from "react";
import { ItemHeading } from "./item-heading";
import type { LibraryPage } from "./library-page";
import styles from "./library-screen.module.css";
import type { LibrarySection } from "./library-sections";
import type { LibraryItemKind } from "./use-library-focus";

/**
 * The props of {@link LibraryPart}.
 */
export interface LibraryPartProps {
  /** The library page. */
  readonly page: LibraryPage;

  /** The name of the part in the address of the page; left out for a part inside a section, which has no address. */
  readonly id?: LibrarySection["id"];

  /** What the part holds: its heading is the place of that kind, and a name can be joined from it. */
  readonly kind: LibraryItemKind;

  /** The text of the heading, which names the part. */
  readonly heading: string;

  /** The text that stands under the heading while the part has nothing to show; nothing when the part has something. */
  readonly empty: string | undefined;

  /** What stands under the heading and the text. */
  readonly children?: ReactNode;
}

/**
 * One part of the library page, named by its heading, with the text of an empty part 16 px under it. A section of the
 * page has an address and a heading of level 2, and a part inside a section has one of level 3. The element with the id
 * of the address is the section, because the heading has an id of its own, by which it takes focus.
 *
 * @param props - The page, the address, the kind and the text of the heading, the text of an empty part, and what the
 * part holds.
 * @returns The section.
 */
export const LibraryPart = ({ page, id, kind, heading, empty, children }: LibraryPartProps) => (
  <section id={id} className={styles["part"]} aria-labelledby={page.focus.idOf({ spot: "heading", kind })}>
    <ItemHeading page={page} level={id === undefined ? 3 : 2} item={{ kind }} text={heading} />
    {empty === undefined ? null : <p className={styles["empty"]}>{empty}</p>}
    {children}
  </section>
);
