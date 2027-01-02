import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useId, useState } from "react";
import { markSessionStale, resumesQueryOptions, sessionQueryOptions } from "@/api";
import type { ResumesResponseDto } from "@/api";
import { isFocusWith, useOpenPart } from "@/shared/page-parts";
import type { OpenPart, OpenPartState } from "@/shared/page-parts";
import { focusPageTitle } from "@/shared/ui";

/**
 * A place of the page of the resumes: a resume by its id, or the one that is not made yet.
 */
export interface ResumePlace {
  /** The id of the resume, or {@link newResumeId}. */
  readonly id: string;
}

/**
 * The name of the place of a new resume. No id of a resume is like it.
 */
export const newResumeId = "new";

/**
 * A button of the page that opens a form or a question, by what it opens. It takes focus again when that closes.
 */
export type ResumeButtonPlace = OpenPart<ResumePlace>;

/**
 * What every part of the page of the resumes works with.
 */
export interface ResumesPage {
  /** The list as the page shows it. */
  readonly list: ResumesResponseDto;

  /** Whether the resume of the open form is not in the list any more. The page still shows it, so the form stays. */
  readonly isPartGone: boolean;

  /** What is open on the page. */
  readonly openPart: OpenPartState<ResumePlace>;

  /** Gives the element id of a button. */
  readonly idOf: (place: ResumeButtonPlace) => string;

  /**
   * Closes what is open, says a text when there is one, and lets the buttons work. Focus goes to a button, or to the
   * title of the page when there is no such button. It moves only when it was in what closes, or was lost: a user who
   * went to another place of the page stays there.
   */
  readonly closeTo: (place: ResumeButtonPlace | undefined, text?: string) => void;

  /** Takes that a change was stored and the list could not be read after it. */
  readonly onSavedNotRead: () => void;

  /** Tells whether the list in the cache is still the one of the account of this page. */
  readonly isOwnList: () => boolean;

  /**
   * Asks the session again after something was not found, and tells whether the browser is still signed in to the same
   * account: in another one nothing of this page can be found. A session that cannot be read counts as the same.
   */
  readonly isSameAccount: () => Promise<boolean>;
}

/**
 * Where keyboard focus goes after the next drawing: an element by its id, or the title of the page.
 */
interface FocusTarget {
  readonly id: string | undefined;
}

/**
 * Moves keyboard focus once the page was drawn again, so a button may come with that drawing. WebKit scrolls to an
 * element that took focus only later, and not at all when the page got shorter meanwhile, so the scroll is asked for.
 */
const useFocusAfterDrawing = (): ((target: FocusTarget) => void) => {
  const [target, setTarget] = useState<FocusTarget>();

  useEffect(() => {
    if (target === undefined) {
      return;
    }
    const button = document.getElementById(target.id ?? "");
    button?.focus();
    button?.scrollIntoView({ block: "nearest" });
    if (button === null) {
      focusPageTitle();
    }
  }, [target]);

  return setTarget;
};

/**
 * Builds what every part of the page works with, from the list that was read. What is open on the page is kept here, so
 * it leaves with the list.
 *
 * A list that no longer holds the resume of the open form is not shown while that form is open: the page keeps the last
 * one that held it, so the form keeps its place, and the form is told.
 *
 * The cache is asked for the list at each drawing, because a part of the page can draw itself again before the page is
 * told of a read. So the end of a change and the list after it are one step.
 *
 * @param drawn - The list the page was drawn with.
 * @param answers - The functions that take what a change ended with.
 * @returns The page for its parts.
 */
export const useResumesPage = (
  drawn: ResumesResponseDto,
  { announce, onSavedNotRead }: Pick<ResumesPage, "onSavedNotRead"> & { readonly announce: (text: string) => void },
): ResumesPage => {
  const queryClient = useQueryClient();
  const pageId = useId();
  const moveFocus = useFocusAfterDrawing();
  const openPart = useOpenPart<ResumePlace>();
  const readNow = () => queryClient.getQueryData(resumesQueryOptions().queryKey);
  const isOwnList = (): boolean => readNow()?.libraryId === drawn.libraryId;
  const accountNow = () => queryClient.getQueryData(sessionQueryOptions().queryKey)?.email;
  const answer = (isOwnList() ? readNow() : undefined) ?? drawn;
  const [last, setLast] = useState(answer);
  const { part } = openPart;
  const isPartGone = part?.spot === "edit" && !answer.resumes.some(({ id }) => id === part.id);
  const list = isPartGone ? last : answer;

  if (list !== last) {
    setLast(list);
  }

  const idOf = ({ spot, id }: ResumeButtonPlace): string => [pageId, spot, id].join("-");

  return {
    list,
    isPartGone,
    openPart,
    idOf,
    closeTo: (place, text = "") => {
      const isWithPart = isFocusWith(openPart.formRef.current?.element() ?? null);
      announce(text);
      openPart.setIsWaiting(false);
      openPart.close();
      if (isWithPart) {
        moveFocus({ id: place && idOf(place) });
      }
    },
    onSavedNotRead,
    isOwnList,
    isSameAccount: async () => {
      const account = accountNow();
      await markSessionStale(queryClient);
      return accountNow() === account;
    },
  };
};
