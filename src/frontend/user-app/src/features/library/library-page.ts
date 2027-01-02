import type { LibraryResponseDto } from "@/api";
import type { OpenPart, OpenPartState } from "@/shared/page-parts";
import type { ItemPlace, LibraryFocus, LibraryPlace } from "./use-library-focus";
import type { ListMoves } from "./use-list-moves";

/**
 * What is open on the library page: a form or the question before a delete, by the place of the button that opened it.
 */
export type LibraryOpenPart = OpenPart<LibraryPlace>;

/**
 * The one open form or question of the library page, and what opens, holds and closes it.
 */
export type LibraryOpenPartState = OpenPartState<LibraryPlace>;

/**
 * What every part of the library page works with: the library, the one open thing, the focus and the announcements. It
 * is another object at each drawing of the page. A list hands it on to its items through `pageAt` and `pageAround`, so
 * that an item is drawn again only when something of the page is at it.
 */
export interface LibraryPage {
  /** The library on the page. While a form is open it holds the item of the form, or what a new item belongs to. */
  readonly library: LibraryResponseDto;

  /** Whether the library that was read last holds that no longer. It waits until the form is closed. */
  readonly isPartGone: boolean;

  /** The one form or question that is open. */
  readonly openPart: LibraryOpenPartState;

  /** The place on the page where the open form stands; nothing while no form is open. */
  readonly formAt: LibraryPlace | undefined;

  /** The places that take keyboard focus. */
  readonly focus: LibraryFocus;

  /** The moves of every list. */
  readonly moves: ListMoves;

  /**
   * The stored items that something of the page is at or in: the open form or question, the text of a move, and a list
   * that moves. It names the item itself and every item around it.
   */
  readonly itemsInUse: readonly ItemPlace[];

  /**
   * The page for every other item: nothing is open on it and nothing moves. It is the same object at each drawing, and
   * what it does is done by the page of now. Its `library` is for a press only, because what is drawn with this page
   * is not drawn again when the library changes.
   */
  readonly atRest: LibraryPage;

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
  readonly part: LibraryOpenPart;
}
