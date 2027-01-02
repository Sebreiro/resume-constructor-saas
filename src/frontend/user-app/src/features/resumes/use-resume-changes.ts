import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useMemo, useRef } from "react";
import type { RefObject } from "react";
import { resumeChangesOf, useResumeChangeState } from "@/api";
import type { ResumeChange as SentChange, ResumeChangeState, ResumeResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { useKnownParts, useNewest } from "@/shared/page-parts";
import { applyChange, changesOf, choicesOf, resolveResume } from "@/shared/resume";
import type { ResolvedResume, ResumeChange, ResumeChoices, ResumePress } from "@/shared/resume";
import type { StoredAnswers } from "./use-composer-load";

/**
 * A resume as the page shows it before the server has answered every press.
 */
export interface ShownResume {
  /** The last answer with the changes that wait on top of it. */
  readonly resume: ResumeResponseDto;

  /** Every item of the library as a choice for it. */
  readonly choices: ResumeChoices;

  /** What it shows. */
  readonly content: ResolvedResume;
}

/**
 * What {@link useResumeChanges} gets.
 */
export interface ResumeChangesOptions {
  /** The id of the resume. */
  readonly resumeId: string;

  /** The last answers of the server. */
  readonly stored: StoredAnswers;

  /** Says a finished text, see `ComposerFrame`. */
  readonly announceRef: RefObject<((text: string) => void) | null>;
}

/**
 * Writes a change of the queue as the resolver reads it. The contract says of a place that either member may be there,
 * and the resolver that exactly one is.
 */
const toShown = (change: SentChange): ResumeChange =>
  change.kind === "sectionOrder"
    ? {
        kind: change.kind,
        sections: change.sections.map(({ section, itemId }) =>
          section === undefined ? { itemId: itemId ?? "" } : { section },
        ),
      }
    : change;

const shownOf = (
  { library, resume: answer }: StoredAnswers,
  waiting: readonly SentChange[],
): ShownResume | undefined => {
  if (library === undefined || answer === undefined) {
    return undefined;
  }
  const resume = waiting.map(toShown).reduce(applyChange, answer);
  return { resume, choices: choicesOf(library, resume), content: resolveResume(library, resume) };
};

/**
 * What the page was drawn from.
 */
interface Drawn {
  readonly stored: StoredAnswers;
  readonly shown: ShownResume | undefined;
  readonly save: ResumeChangeState;
}

const isOnlyAnswered = (before: ResumeChangeState, now: ResumeChangeState): boolean =>
  now.waiting.every((change) => before.waiting.includes(change));

/**
 * Tells whether an answer brought something that the page did not show. What a press did is no such thing, and after a
 * refusal the bar says it already.
 */
const isNews = (before: Drawn, now: Drawn): boolean => {
  const isAnswer = before.stored.library !== now.stored.library || before.stored.resume !== now.stored.resume;
  const isToldByBar = before.save.error !== undefined && !["failed", "refused"].includes(before.save.phase);
  return (
    isAnswer &&
    !isToldByBar &&
    isOnlyAnswered(before.save, now.save) &&
    before.shown !== undefined &&
    (before.shown.choices !== now.shown?.choices ||
      before.shown.content !== now.shown.content ||
      before.shown.resume.name !== now.shown.resume.name)
  );
};

/**
 * The one place of the composer where a press enters and where the new value comes out. What the page shows is the last
 * answer of the server with every change that waits on top of it, in the order of the presses, so a press is on the
 * page before its answer. A press counts from what the page shows. It is turned into changes once, and the queue sends
 * them.
 *
 * It gives the resume and, beside it, what the resolver makes of it, so another part of the app can use either.
 *
 * It says through the announcement region when a press took changes along that had failed, and when an answer brought
 * something from another tab or device.
 *
 * @param options - The id, the answers of the server, and the way to say a text.
 * @returns What the page shows, which is undefined while an answer is missing, the state of the queue, and the
 * functions of the page.
 */
export const useResumeChanges = ({ resumeId, stored, announceRef }: ResumeChangesOptions) => {
  const { t } = useTranslation("resumes");
  const queue = resumeChangesOf(useQueryClient());
  const save = useResumeChangeState(resumeId);
  const library = useKnownParts(stored.library);
  const { resume: answer } = stored;
  const shown = useKnownParts(
    useMemo(() => shownOf({ library, resume: answer }, save.waiting), [library, answer, save.waiting]),
  );
  const drawn: Drawn = { stored, shown, save };
  const drawnRef = useRef(drawn);

  useEffect(() => {
    if (isNews(drawnRef.current, drawn)) {
      announceRef.current?.(t("announce.elsewhere"));
    }
    drawnRef.current = drawn;
  });

  const onPress = useNewest((press: ResumePress): void => {
    const changes = library && shown ? changesOf(library, shown.resume, press) : [];
    if (queue.press(resumeId, changes)) {
      announceRef.current?.(t("announce.sentAgain"));
    }
  });

  return {
    shown,
    save,
    onPress,
    onTryAgain: () => {
      queue.tryAgain(resumeId);
    },
    onClose: () => {
      queue.close(resumeId);
    },
  };
};
