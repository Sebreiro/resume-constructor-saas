import { useState } from "react";
import { ScreenReaderText } from "@/shared/ui";

/**
 * The props of {@link AnnouncementRegion}.
 */
export interface AnnouncementRegionProps {
  /** The text to read out, in the active language; an empty text at rest. */
  readonly text: string;
}

/**
 * What {@link useAnnouncement} gives the page.
 */
export interface Announcement {
  /** The text of the region. */
  readonly text: string;

  /** Puts a finished text into the region; an empty text empties it. The function is the same at every render. */
  readonly announce: (text: string) => void;
}

/**
 * The announcement region of the library page: a text for screen readers only that says how a change ended which the
 * page itself shows. It stands directly after the title in every state of the page, because a region is read only
 * when it was there before its text. It is polite and read whole, as a `status` is.
 *
 * @param props - The text.
 * @returns The hidden region.
 */
export const AnnouncementRegion = ({ text }: AnnouncementRegionProps) => (
  <ScreenReaderText aria-live="polite" aria-atomic="true">
    {text}
  </ScreenReaderText>
);

/**
 * Keeps the text of the announcement region.
 *
 * @returns The text, and the function that changes it.
 */
export const useAnnouncement = (): Announcement => {
  const [text, setText] = useState("");

  return { text, announce: setText };
};
