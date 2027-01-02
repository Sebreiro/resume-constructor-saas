import type { LibraryResponseDto } from "@/api";
import type { LibraryFocus, LibraryPlace } from "./use-library-focus";
import type { ListMoves } from "./use-list-moves";
import type { OpenPart, OpenPartState } from "./use-open-part";

/**
 * What every part of the library page works with: the library, the one open thing, the focus and the announcements.
 */
export interface LibraryPage {
  /** The library on the page. While a form is open it holds the item of the form, or what a new item belongs to. */
  readonly library: LibraryResponseDto;

  /** Whether the library that was read last holds that no longer. It waits until the form is closed. */
  readonly isPartGone: boolean;

  /** The one form or question that is open. */
  readonly openPart: OpenPartState;

  /** The place on the page where the open form stands; nothing while no form is open. */
  readonly formAt: LibraryPlace | undefined;

  /** The places that take keyboard focus. */
  readonly focus: LibraryFocus;

  /** The moves of every list. */
  readonly moves: ListMoves;

  /** Puts a finished text into the announcement region. */
  readonly announce: (text: string) => void;

  /** Says that a change was stored and the library could not be read after it, so the page shows no library. */
  readonly onSavedNotRead: () => void;
}

/**
 * What every part of the page is given.
 */
export interface PagePartProps {
  /** The library page. */
  readonly page: LibraryPage;
}

/**
 * What every form and every question of the page is given.
 */
export interface OpenItemProps extends PagePartProps {
  /** The form or the question, by the name of the button that opened it. */
  readonly part: OpenPart;
}

/**
 * What the form of an item that belongs to another one is given: a role of a job, a bullet of a role.
 */
export interface OwnedItemProps extends OpenItemProps {
  /** The form, with the id of the item, or for a new item with the one of what it belongs to. */
  readonly part: OpenPart & { readonly id: string };
}
