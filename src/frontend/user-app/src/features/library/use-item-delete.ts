import { useQueryClient } from "@tanstack/react-query";
import { ApiHttpError, readStoredLibrary, toRequestDisplayState } from "@/api";
import type { LibraryChange, LibraryResponseDto, ProblemCode } from "@/api";
import { useFormRequest } from "@/shared/forms";
import type { FormRequest } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { isIn } from "./library-rows";
import { useLibraryTexts } from "./library-texts";
import type { LibraryPage } from "./use-item-save";
import type { OpenPart } from "./use-open-part";

/**
 * What the delete question tells {@link useItemDelete} of its item.
 */
export interface ItemDeleteOptions {
  /** The library page. */
  readonly page: LibraryPage;

  /** The question, by the name of the button that opened it. */
  readonly part: OpenPart;

  /** The version of the item as the page shows it now. */
  readonly version: number;

  /** Sends the deletion with that version, and resolves once the library was read again. */
  readonly remove: (version: number) => Promise<LibraryChange>;
}

/**
 * What {@link useItemDelete} gives the question.
 */
export interface ItemDelete extends Pick<FormRequest<never, never>, "message" | "isSending"> {
  /** Whether the last deletion was refused because the item is the only role of its job. */
  readonly isLastRole: boolean;

  /** Deletes the item. While a deletion runs it does nothing. */
  readonly onDelete: () => void;
}

/**
 * The refusals that say something about the item, so the library is read before anything is said.
 */
const itemRefusals: readonly (ProblemCode | undefined)[] = ["ItemChanged", "NotFound", "LastRole"];

/**
 * Tells whether a library is the one of the page and holds the item no longer.
 */
const isGoneFrom = (library: LibraryResponseDto, { page, part }: ItemDeleteOptions): boolean =>
  library.libraryId === page.library.libraryId && !isIn(library, part);

/**
 * Gives the function that sends a deletion and finds out what a refusal means. It resolves with whether the item was
 * deleted in the library of the page, and rejects with the error the question shows.
 *
 * @param options - The page, the question and the call.
 * @returns The function.
 */
const useSend = (options: ItemDeleteOptions): (() => Promise<boolean>) => {
  const { page, version, remove } = options;
  const { t } = useTranslation("library");
  const queryClient = useQueryClient();

  const readBehind = async (): Promise<void> => {
    const library = await readStoredLibrary(queryClient).catch(() => undefined);
    if (library !== undefined && isGoneFrom(library, options)) {
      page.announce(t("announce.deleted"));
    }
  };
  const afterRefusal = async (error: unknown): Promise<boolean> => {
    if (error instanceof ApiHttpError && itemRefusals.includes(error.code)) {
      const library = await readStoredLibrary(queryClient);
      if (library.libraryId !== page.library.libraryId || !isIn(library, options.part)) {
        return isGoneFrom(library, options);
      }
    } else if (toRequestDisplayState(error, "failed").kind !== "problem") {
      void readBehind();
    }
    throw error;
  };

  return () =>
    remove(version).then((change) => {
      if (change.kind === "savedNotRead") {
        page.onSavedNotRead();
        return false;
      }
      return isGoneFrom(change.library, options);
    }, afterRefusal);
};

/**
 * The one way an item of the library is deleted, for every kind of item. The red button sends the version of the item
 * as the page shows it. While the deletion runs every button of the page waits. After it the library is read again, and
 * the question leaves with the item: the page closes a question whose item is gone, and gives focus to the heading of
 * the list. Then the deletion is announced.
 *
 * - The item was changed elsewhere: the page shows it as it is now and the question asks once more. The next press
 *   sends the version just read.
 * - The item is gone already: what the user wanted is so, and it ends as a good deletion.
 * - The only role of a job: the question says what to do instead.
 * - Every failure, a failed read after a refusal too: the question stays with the text of it, and the red button is the
 *   retry. After a deletion without an answer the library is read behind the question, which leaves when the item does.
 *
 * When the library that was read belongs to another account nothing is said: the page drops everything.
 *
 * @param options - The page, the question, the version and the call.
 * @returns The message of the question, whether a deletion runs, and the function of the red button.
 */
export const useItemDelete = (options: ItemDeleteOptions): ItemDelete => {
  const { page } = options;
  const { t } = useTranslation("library");
  const { problemText } = useLibraryTexts();
  const sendDelete = useSend(options);
  const ownTexts: Readonly<Partial<Record<ProblemCode, string>>> = {
    ItemChanged: t("conflict.deleteChanged"),
    LastRole: t("problem.lastRole"),
  };
  const { send, isSending, message, claim } = useFormRequest<never, never>({
    fields: [],
    problemText: (code) => ownTexts[code] ?? problemText(code),
    progressText: t("form.deleting"),
    successText: () => "",
  });

  const run = async (): Promise<void> => {
    page.openPart.setIsWaiting(true);
    const outcome = await send(sendDelete);
    if (outcome === undefined) {
      return;
    }
    page.openPart.setIsWaiting(false);
    if (outcome.kind === "ok" && outcome.data) {
      page.announce(t("announce.deleted"));
    }
  };

  return {
    message,
    isSending,
    isLastRole: claim === "LastRole",
    onDelete: () => {
      if (!page.openPart.isWaiting) {
        void run();
      }
    },
  };
};
