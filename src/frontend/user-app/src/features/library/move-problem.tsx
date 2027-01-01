import { toRequestDisplayState } from "@/api";
import { toFormProblem, useProblemProps } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { FormMessage } from "@/shared/ui";
import { useLibraryTexts } from "./library-texts";
import type { LibraryPage } from "./use-item-save";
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
 */
const ProblemAlert = ({ reason, alertKey }: Omit<KnownProblem, "place">) => {
  const { t } = useTranslation("library");
  const { problemText } = useLibraryTexts();
  const problemProps = useProblemProps();
  const shown =
    reason === "listChanged"
      ? { text: t("conflict.listChanged") }
      : toFormProblem(toRequestDisplayState(reason, "failed"), { fields: [], problemText });

  return shown === undefined ? null : <FormMessage problem={problemProps(shown, alertKey)} />;
};

/**
 * The text of a move that did not go well, as an alert with the trace id line when there is one. Every item has one as
 * its last part, so the text stands under its action row, its open form or its question, and so has every heading of a
 * list, for an item that is gone. It shows the text only where the page says it belongs; anywhere else, and at rest, it
 * holds nothing, also no live region.
 *
 * @param props - The page and the place.
 * @returns The alert, or nothing.
 */
export const MoveProblem = ({ page, place }: MoveProblemProps) => {
  const { problem } = page.moves;

  return problem !== undefined && isSamePlace(problem.place, place) ? (
    <ProblemAlert reason={problem.reason} alertKey={problem.alertKey} />
  ) : null;
};
