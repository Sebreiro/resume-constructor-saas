import { useEffect, useLayoutEffect, useRef, useState } from "react";
import type { ResumeChangeState } from "@/api";
import { useTranslation } from "@/shared/i18n";
import type { ResumeChoices, ResumePress } from "@/shared/resume";
import { useChoiceTexts } from "./choice-texts";
import { pressTexts } from "./press-texts";
import type { PressText } from "./press-texts";
import type { SaveState } from "./save-bar";

/**
 * How long a text waits after the last press, in milliseconds.
 */
const pause = 500;

/**
 * How many texts are said at once. Older ones are left out.
 */
const mostTexts = 3;

/**
 * A finished text with the thing that it is about.
 */
export interface WaitingText {
  /** What the text is about. A later press about the same thing makes it untrue. */
  readonly about: string;

  /** The text, in the active language. */
  readonly text: string;
}

/**
 * What {@link useJoinedAnnouncements} gives.
 */
export interface JoinedAnnouncements {
  /**
   * Takes the texts of one press. It empties the region and starts the half second again. What waits stays, but for
   * the texts about the same things as the new ones and about the things in `outdated`.
   */
  readonly add: (texts: readonly WaitingText[], outdated?: readonly string[]) => void;

  /** Takes everything that waits away. What the region says already stays. */
  readonly drop: () => void;
}

const joinTexts = (announce: (text: string) => void): JoinedAnnouncements => {
  let waiting: readonly WaitingText[] = [];
  let timer: ReturnType<typeof setTimeout> | undefined;

  const drop = (): void => {
    clearTimeout(timer);
    waiting = [];
  };

  return {
    add: (texts, outdated = []) => {
      const untrue = new Set([...outdated, ...texts.map(({ about }) => about)]);
      const next = [...waiting.filter(({ about }) => !untrue.has(about)), ...texts].slice(-mostTexts);
      drop();
      waiting = next;
      announce("");
      if (waiting.length > 0) {
        timer = setTimeout(() => {
          announce(waiting.map(({ text }) => text).join(" "));
          waiting = [];
        }, pause);
      }
    },
    drop,
  };
};

/**
 * Says what quick presses did in one go: half a second after the last of them, at most the last three texts, joined by
 * a space. So a screen reader is not flooded, and no text is said that a later press made untrue.
 *
 * @param announce - Puts a text into the announcement region. The first one that is given is used.
 * @returns The two functions, the same ones at each drawing. Nothing is said after the component has left.
 */
export const useJoinedAnnouncements = (announce: (text: string) => void): JoinedAnnouncements => {
  const [announcements] = useState(() => joinTexts(announce));

  useEffect(() => announcements.drop, [announcements]);

  return announcements;
};

/**
 * The state of the queue with the way its rest is to be read: after a drop the rest is no sign that the changes were
 * stored.
 */
export type SaveOutcome = SaveState & Pick<ResumeChangeState, "isDropped">;

/**
 * The options of {@link usePressAnnouncements}.
 */
export interface PressAnnouncementsOptions {
  /** The choices of this drawing. */
  readonly choices: ResumeChoices;

  /** The state of the queue. */
  readonly save: SaveOutcome;

  /** Where the texts wait. */
  readonly announcements: JoinedAnnouncements;
}

/**
 * The word that everything is saved. Every press makes it untrue.
 */
const savedText = "saved";

const pressedThing = (press: ResumePress): readonly string[] =>
  press.kind === "tick" ? [press.itemId, savedText] : [savedText];

/**
 * Says what each press did beside the press itself, once the choices show it. So a press that changes nothing leaves
 * the region alone. It also says when "Try again" went well, and drops what waits when a change went back: the alert of
 * the bar says at once what holds then.
 *
 * @param options - The choices, the state of the queue, and where the texts wait.
 * @returns The function that takes each press, before it changes the choices.
 */
export const usePressAnnouncements = ({
  choices,
  save: { phase, isDropped },
  announcements,
}: PressAnnouncementsOptions): ((press: ResumePress) => void) => {
  const { t } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");
  const texts = useChoiceTexts();
  const pressesRef = useRef<readonly ResumePress[]>([]);
  const beforeRef = useRef({ choices, phase });
  const textOf = (said: PressText): string =>
    said.key === "library:announce.moved" ? libraryText("announce.moved", said.values) : t(said.key, said.values);

  useLayoutEffect(() => {
    const before = beforeRef.current;
    beforeRef.current = { choices, phase };
    if (before.choices !== choices) {
      pressesRef.current.forEach((press) => {
        const said = pressTexts(before.choices, choices, press, texts);
        announcements.add(
          said.map((one) => ({ about: one.about, text: textOf(one) })),
          pressedThing(press),
        );
      });
      pressesRef.current = [];
    }
    if (before.phase !== phase && ["failed", "readingAgain", "refused"].includes(phase)) {
      announcements.drop();
    }
    if (before.phase === "retrying" && phase === "rest" && !isDropped) {
      announcements.add([{ about: savedText, text: t("save.saved") }]);
    }
  });

  useEffect(() => announcements.drop, [announcements]);

  return (press) => {
    pressesRef.current = [...pressesRef.current, press];
  };
};
