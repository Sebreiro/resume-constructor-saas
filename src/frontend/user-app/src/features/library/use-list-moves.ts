import { useQueryClient } from "@tanstack/react-query";
import { useLayoutEffect, useRef, useState } from "react";
import { ApiHttpError, libraryQueryOptions, readStoredLibrary, toRequestDisplayState } from "@/api";
import type { LibraryResponseDto } from "@/api";
import { useIsOnPage } from "@/shared/forms";
import { keepFormInPlace } from "./keep-form-in-place";
import { headingNear, headingsAround, isIn } from "./library-rows";
import type { ItemPlace, LibraryFocus, LibraryPlace } from "./use-library-focus";
import type { OpenPartState } from "./use-open-part";

/**
 * A list whose items can be moved, and the call that stores their order.
 */
export interface MovableList {
  /** The list, by the place of its add button: it names the kind of the items and what they belong to. */
  readonly list: LibraryPlace;

  /** Sends the ids of the whole list in the new order, and rejects when the server did not store it. */
  readonly send: (ids: readonly string[]) => Promise<unknown>;
}

/**
 * One press on a move button: what it asks for, and what the kind of the item gives for it.
 */
export interface ItemMove extends MovableList {
  /** The moved item. */
  readonly item: ItemPlace;

  /** The pressed button. */
  readonly button: LibraryPlace;

  /** The ids of the whole list in the new order. */
  readonly ids: readonly string[];

  /** The finished text of the new place. */
  readonly announcement: string;
}

/**
 * Why a move shows a text: the list was changed elsewhere, or the error of a request that failed.
 */
export type MoveReason = "listChanged" | Error;

/**
 * The text of the last move that did not go well.
 */
export interface MoveProblem {
  /** Where the text stands: at the item, or at the nearest heading that is left. */
  readonly place: LibraryPlace;

  /** Why there is one. */
  readonly reason: MoveReason;

  /** A number that is another one for every text, so the same text twice is read twice. */
  readonly alertKey: number;
}

/**
 * What {@link useListMoves} gives the page.
 */
export interface ListMoves {
  /** Gives the order that is held over the stored one of a list; nothing when the stored one is shown. */
  readonly heldOrder: (list: LibraryPlace) => readonly string[] | undefined;

  /** Tells whether a move of a list runs. */
  readonly isRunning: (list: LibraryPlace) => boolean;

  /** Starts a move. While a move of the same list runs it does nothing. */
  readonly start: (move: ItemMove) => void;

  /** The text of the last move; nothing while there is none to show. */
  readonly problem: MoveProblem | undefined;

  /** The lists that have a held order or a move that runs. One that has both is named twice. */
  readonly lists: readonly LibraryPlace[];
}

/**
 * What {@link useListMoves} needs of the page.
 */
export interface ListMovesOptions {
  /** The answer with the library that was read last, as it came: each read gives another object. */
  readonly answer: LibraryResponseDto;

  /** The library on the page. */
  readonly shown: LibraryResponseDto;

  /** Whether the one that was read last holds the item of the open form no longer, so the page shows an older one. */
  readonly isPartGone: boolean;

  /** What is open. */
  readonly openPart: OpenPartState;

  /** The places that take focus. */
  readonly focus: LibraryFocus;

  /** Puts a finished text into the announcement region. */
  readonly announce: (text: string) => void;
}

/**
 * The text of a move as it is kept. Its place is worked out at each render.
 */
interface KeptProblem {
  readonly reason: MoveReason;
  readonly alertKey: number;
  readonly list: string;
  readonly item: ItemPlace;
  /** The library at the press, which tells what is around an item that is gone. */
  readonly before: LibraryResponseDto;
}

/**
 * The order that is held over the stored one of a list.
 */
interface HeldOrder {
  readonly list: LibraryPlace;
  readonly ids: readonly string[];
}

/**
 * The end of a move, which the page takes in one step: the order, the text, the place of an open form and focus.
 */
interface MoveEnding {
  /** The answer the page had read before this end; the step waits for another one. Nothing for a step at once. */
  readonly after: LibraryResponseDto | undefined;
  /** The order that is held no longer. */
  readonly release: readonly string[];
  /** Whether the server stored the order, so it also stands while the page cannot show the new library. */
  readonly isStored: boolean;
  /** The text. */
  readonly problem: KeptProblem | undefined;
  /** Puts the open form and focus back once the page was drawn. */
  readonly settle: () => void;
}

/**
 * Everything the page keeps of its moves.
 */
interface MovesState {
  /** The held orders, by the id of the place of their list. */
  readonly held: ReadonlyMap<string, HeldOrder>;
  /** The lists whose move runs, by the id of their place. */
  readonly running: ReadonlyMap<string, LibraryPlace>;
  readonly endings: readonly MoveEnding[];
  readonly problem: KeptProblem | undefined;
  /** What is open, by the id of its place; a question that is asked for again stays the same one. */
  readonly part: string | undefined;
  readonly settle: () => void;
}

/**
 * What a move ended with, for the one function that makes an end of it.
 */
interface MoveResult extends Partial<Pick<MoveEnding, "after" | "isStored">> {
  /** Why the page shows a text; nothing when it shows none. */
  readonly reason?: MoveReason;
}

const nothing = (): void => undefined;

const atRest: MovesState = {
  held: new Map(),
  running: new Map(),
  endings: [],
  problem: undefined,
  part: undefined,
  settle: nothing,
};

/**
 * Brings the moves up to date with what the page shows now. A text leaves when something opened or closed after it
 * came. An end whose library is there is taken: its order is released, and its text comes. While the page keeps an
 * older library for the sake of an open form, a stored order stays held, and a list that was changed says nothing of
 * its own.
 *
 * @param state - What the page kept until now.
 * @param answer - The answer with the library that was read last.
 * @param isKept - Whether the page shows an older one.
 * @param part - What is open, by the id of its place.
 * @returns The state for this render: the same one when nothing is new.
 */
const upToDate = (
  state: MovesState,
  answer: LibraryResponseDto,
  isKept: boolean,
  part: string | undefined,
): MovesState => {
  const isReady = ({ after, isStored }: MoveEnding): boolean => answer !== after && !(isStored && isKept);
  const ready = state.endings.filter(isReady);
  if (ready.length === 0 && part === state.part) {
    return state;
  }
  const released = new Set(ready.map(({ release }) => release));
  const problems = ready.flatMap(({ problem }) => problem ?? []);
  const shown = problems.filter(({ reason }) => !(isKept && reason === "listChanged"));
  return {
    ...state,
    part,
    endings: state.endings.filter((ending) => !isReady(ending)),
    held: new Map([...state.held].filter(([, { ids }]) => !released.has(ids))),
    problem: shown.at(-1) ?? (part === state.part ? state.problem : undefined),
    settle:
      ready.length === 0
        ? state.settle
        : () => {
            ready.forEach(({ settle }) => {
              settle();
            });
          },
  };
};

const isListChanged = (error: unknown): boolean =>
  error instanceof ApiHttpError && (error.code === "OrderChanged" || error.code === "NotFound");

const toError = (error: unknown): Error => (error instanceof Error ? error : new Error("The move failed."));

/**
 * Changes what the page keeps of its moves.
 */
type ChangeMoves = (next: (state: MovesState) => MovesState) => void;

/**
 * Gives the two functions that end a move: one that lets the buttons of its list work again, and one that hands the
 * page the step of its end. Focus is put on the pressed button again only when it was still there, and on the nearest
 * heading when it was lost with the button.
 *
 * @param options - What the page gives.
 * @param change - Changes what the page keeps of its moves.
 * @returns The two functions.
 */
const useMoveEnds = ({ shown, openPart, focus }: ListMovesOptions, change: ChangeMoves) => {
  const textsRef = useRef(0);

  const endWith = (move: ItemMove, { after, isStored = false, reason }: MoveResult): void => {
    const { item, button, ids: release } = move;
    const keepForm = keepFormInPlace(openPart.formRef.current?.element());
    const keepFocus = focus.keep(button, headingsAround(shown, { ...item, spot: "edit" }));
    textsRef.current += 1;
    const kept = { alertKey: textsRef.current, list: focus.idOf(move.list), item, before: shown };
    const settle = (): void => {
      keepForm();
      keepFocus();
    };
    const ending = { after, release, isStored, settle, problem: reason && { ...kept, reason } };
    change((state) => ({ ...state, endings: [...state.endings, ending] }));
  };

  return { endWith };
};

/**
 * Gives the function that runs a move, from the press to its end.
 *
 * - Stored: the library is read again and the new place is announced. When that read fails the page keeps the order it
 *   shows, which is the stored one.
 * - Refused, because the list has other items by now or is gone: the library is read again, and the page shows the
 *   stored order and the text in one step. When that read fails, the old order comes back with the text of that
 *   failure.
 * - Every other end: the old order comes back with the text of the failure. After a request without an answer the
 *   server may have stored the order all the same, so the library is read again behind the page.
 *
 * A library of another account says nothing: the page drops everything with it.
 *
 * @param options - What the page gives.
 * @param change - Changes what the page keeps of its moves.
 * @returns The function. The next move of the list can start once its promise has settled.
 */
const useMoveRun = (options: ListMovesOptions, change: ChangeMoves): ((move: ItemMove) => Promise<void>) => {
  const { shown, announce } = options;
  const queryClient = useQueryClient();
  const isOnPage = useIsOnPage();
  const { endWith } = useMoveEnds(options, change);
  const libraryNow = () => queryClient.getQueryData(libraryQueryOptions().queryKey);
  const readFor = (move: ItemMove, result: MoveResult): Promise<LibraryResponseDto> =>
    readStoredLibrary(queryClient, () => {
      endWith(move, { ...result, after: libraryNow() });
    });

  const onStored = async (move: ItemMove): Promise<void> => {
    const library = await readFor(move, { isStored: true }).catch(() => undefined);
    if (library === undefined) {
      endWith(move, { isStored: true, after: libraryNow() });
    }
    if (isOnPage() && (library === undefined || library.libraryId === shown.libraryId)) {
      announce(move.announcement);
    }
  };
  const onRefused = async (move: ItemMove, error: unknown): Promise<void> => {
    const failWith = (reason: unknown): void => {
      endWith(move, { reason: toError(reason) });
    };
    if (isListChanged(error)) {
      await readFor(move, { reason: "listChanged" }).catch(failWith);
      return;
    }
    failWith(error);
    if (toRequestDisplayState(error, "failed").kind !== "problem") {
      void readFor(move, {}).catch(nothing);
    }
  };

  return (move) =>
    move.send(move.ids).then(
      () => onStored(move),
      (error: unknown) => onRefused(move, error),
    );
};

/**
 * Keeps the moves of every list of the library page. They are kept here and not in a list, because a move can outlive
 * its list: the job or the role it belongs to may be gone when the answer comes.
 *
 * The pressed order is held over the one of the cache, which never gets a guessed order, until the library was read
 * again. The text of a move stands at its item, or at the nearest heading that is left. It leaves with the next move of
 * the same list, and when something opens or closes after it came. What an end changes above an open form or question
 * moves that form nowhere on the screen.
 *
 * @param options - The libraries, what is open, the focus and the announcements.
 * @returns The held orders, the lists whose buttons wait, the function that starts a move, the text of the last one,
 * and the lists a move is about now.
 */
export const useListMoves = (options: ListMovesOptions): ListMoves => {
  const { answer, shown, isPartGone, openPart, focus } = options;
  const [kept, setKept] = useState<MovesState>(atRest);
  const runningRef = useRef(new Set<string>());
  const run = useMoveRun(options, setKept);
  const state = upToDate(kept, answer, isPartGone, openPart.part && focus.idOf(openPart.part));
  const { held, running, problem, settle } = state;

  if (state !== kept) {
    setKept(state);
  }

  useLayoutEffect(() => {
    settle();
  }, [settle]);

  const start = (move: ItemMove): void => {
    const list = focus.idOf(move.list);
    if (runningRef.current.has(list)) {
      return;
    }
    runningRef.current.add(list);
    setKept((before) => ({
      ...before,
      held: new Map(before.held).set(list, { list: move.list, ids: move.ids }),
      running: new Map(before.running).set(list, move.list),
      problem: before.problem?.list === list ? undefined : before.problem,
    }));
    focus.moveTo(move.button);
    void run(move).finally(() => {
      runningRef.current.delete(list);
      setKept((before) => ({ ...before, running: new Map([...before.running].filter(([other]) => other !== list)) }));
    });
  };
  const placeOf = ({ item, before }: KeptProblem): LibraryPlace => {
    const own: LibraryPlace = { ...item, spot: "edit" };
    return isIn(shown, own) ? own : headingNear(before, shown, own);
  };

  return {
    heldOrder: (list) => held.get(focus.idOf(list))?.ids,
    isRunning: (list) => running.has(focus.idOf(list)),
    start,
    problem: problem && { place: placeOf(problem), reason: problem.reason, alertKey: problem.alertKey },
    lists: [...[...held.values()].map(({ list }) => list), ...running.values()],
  };
};
