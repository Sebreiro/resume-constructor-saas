import { toRequestDisplayState } from "@/api";
import { toFormProblem, useProblemProps } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { useAnswerInSight } from "@/shared/page-parts";
import { FormMessage } from "@/shared/ui";
import { useLibraryTexts } from "./library-texts";
import type { LibraryPage } from "./library-page";
import { isSamePlace } from "./use-library-focus";
import type { LibraryPlace } from "./use-library-focus";
import type { MoveProblem as KnownProblem } from "./use-list-moves";

/**
 * The props of {@link MoveProblem}.
 */
export interface MoveProblemProps {
  /** The library page. */
  readonly page: LibraryPage;

  /** Where the part stands: under an item, by the place of its "Edit", or under a heading. */
  readonly place: LibraryPlace;
}

/**
 * The alert itself, with what only a text needs, so every other item of a long list does not ask for it.
 * A user who waits for the answer has focus on a button of the move, or on the heading that took it when the item left.
 */
const ProblemAlert = ({ page, place, reason, alertKey }: KnownProblem & Pick<MoveProblemProps, "page">) => {
  const { t } = useTranslation("library");
  const { problemText } = useLibraryTexts();
  const problemProps = useProblemProps();
  const shown =
    reason === "listChanged"
      ? { text: t("conflict.listChanged") }
      : toFormProblem(toRequestDisplayState(reason, "failed"), { fields: [], problemText });
  const message = shown === undefined ? {} : { problem: problemProps(shown, alertKey) };
  const answerRef = useAnswerInSight<HTMLDivElement>(message, page.openPart.part !== undefined, () =>
    ([place.spot, "moveUp", "moveDown"] as const).map((spot) =>
      document.getElementById(page.focus.idOf({ ...place, spot })),
    ),
  );

  return (
    shown && (
      <div ref={answerRef}>
        <FormMessage {...message} />
      </div>
    )
  );
};

/**
 * The text of a move that did not go well, as an alert with the trace id line when there is one. Every item has one as
 * its last part, so the text stands under its action row, its open form or its question, and so has every heading of a
 * list, for an item that is gone. It shows the text only where the page says it belongs; anywhere else, and at rest, it
 * holds nothing, also no live region. The text comes into the window, except while a form or a question is open: that
 * one keeps its place on the screen.
 *
 * @param props - The page and the place.
 * @returns The alert, or nothing.
 */
export const MoveProblem = ({ page, place }: MoveProblemProps) => {
  const { problem } = page.moves;

  return problem !== undefined && isSamePlace(problem.place, place) ? (
    <ProblemAlert page={page} place={place} reason={problem.reason} alertKey={problem.alertKey} />
  ) : null;
};
