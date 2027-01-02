import { useCallback, useEffect, useImperativeHandle, useRef, useState } from "react";
import type { RefObject } from "react";
import { ScreenReaderText } from "@/shared/ui";

/**
 * Puts a finished text, in the active language, into the announcement region. An empty text empties it.
 */
type Announce = (text: string) => void;

/**
 * The props of {@link AnnouncementRegion}.
 */
export interface AnnouncementRegionProps {
  /** Takes the function that changes the text of the region; it holds nothing while the region is not on the page. */
  readonly announceRef: RefObject<Announce | null>;

  /**
   * Tells whether a press on an element of the document empties the region. The page says which presses those are: the
   * ones that can end with a text, so a text that comes twice is read twice.
   */
  readonly emptiesOn: (target: Element) => boolean;
}

/**
 * What {@link useAnnouncement} gives the page.
 */
export interface Announcement extends Pick<AnnouncementRegionProps, "announceRef"> {
  /** Puts a text into the region. The function is the same at every render, and does nothing without the region. */
  readonly announce: Announce;
}

/**
 * The announcement region of a page: a text for screen readers only that says how a change ended which the
 * page itself shows. It stands directly after the title in every state of the page, because a region is read only
 * when it was there before its text. It is a `status`, so it is polite and read whole.
 *
 * It keeps its text itself, so a text does not draw the page again, which can hold many items. It is empty at
 * first, and the next press that the page names with `emptiesOn` empties it again, also one by Enter in a form.
 *
 * @param props - The ref that gives the page the function for a text, and the presses that empty the region.
 * @returns The hidden region.
 */
export const AnnouncementRegion = ({ announceRef, emptiesOn }: AnnouncementRegionProps) => {
  const [text, setText] = useState("");

  useImperativeHandle(announceRef, () => setText, []);

  useEffect(() => {
    const emptyOnPress = ({ target }: MouseEvent): void => {
      if (target instanceof Element && emptiesOn(target)) {
        setText("");
      }
    };

    document.addEventListener("click", emptyOnPress, { capture: true });
    return () => {
      document.removeEventListener("click", emptyOnPress, { capture: true });
    };
  }, [emptiesOn]);

  return <ScreenReaderText role="status">{text}</ScreenReaderText>;
};

/**
 * Connects a page with its {@link AnnouncementRegion}.
 *
 * @returns The ref for the region, and the function that puts a text into it.
 */
export const useAnnouncement = (): Announcement => {
  const announceRef = useRef<Announce>(null);
  const announce = useCallback<Announce>((text) => {
    announceRef.current?.(text);
  }, []);

  return { announceRef, announce };
};
