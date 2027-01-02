import { useQueries, useQuery, useQueryClient } from "@tanstack/react-query";
import type { InferDataFromTag, QueryKey } from "@tanstack/react-query";
import { useEffect, useRef, useState } from "react";
import { dropUserData, markSessionStale, sessionQueryOptions } from "@/api";
import { useKeptFailure } from "@/shared/forms";
import { focusPageTitle } from "@/shared/ui";
import { isFocusWith } from "./focus-place";
import type { PageLoading } from "./load-block";

/**
 * A request of a page: the options of a query, as `queryOptions` makes them.
 */
export interface PageRequest {
  /** The key of the query, which also knows the type of its answer. */
  readonly queryKey: QueryKey;

  /** Is `false` while the page does not need the answer. The request is not sent then, and the page does not wait. */
  readonly enabled?: unknown;
}

/**
 * The requests of a page, at least one.
 */
export type PageRequests = readonly [PageRequest, ...PageRequest[]];

/**
 * The answers of a list of requests, in the order of the list. A request whose `enabled` the page sets itself can have
 * none.
 *
 * @typeParam Requests - The requests.
 */
export type PageAnswers<Requests extends PageRequests> = {
  readonly [Index in keyof Requests]:
    | InferDataFromTag<unknown, Requests[Index]["queryKey"]>
    | (Requests[Index] extends { readonly enabled: unknown } ? undefined : never);
};

/**
 * One answer of a list of requests; nothing while it is not there.
 *
 * @typeParam Requests - The requests.
 */
export type PageAnswer<Requests extends PageRequests> = PageAnswers<Requests>[number] | undefined;

/**
 * What a page gives {@link usePageLoad}.
 *
 * @typeParam Requests - The requests.
 */
export interface PageLoadOptions<Requests extends PageRequests> {
  /**
   * What the page waits for after the session. The answer of the first request names the account, and it holds what the
   * page changes, if it changes something: a stored change that could not be read again makes that answer old.
   */
  readonly requests: Requests;

  /**
   * Reads the account an answer belongs to, by the id of its library. It gives nothing for an answer that names none
   * and for one that is not there.
   */
  readonly accountIdOf: (answer: PageAnswer<Requests>) => string | undefined;

  /**
   * Is called when the page is shown and takes focus to a place of the address, as the function of `useSectionAddress`
   * does. It answers whether the address has such a place, so the title does not take focus.
   * It is the same function at each drawing.
   */
  readonly openAtSection?: () => boolean;
}

/**
 * What {@link usePageLoad} gives the page.
 *
 * @typeParam Requests - The requests.
 */
export interface PageLoad<Requests extends PageRequests> {
  /** The answers, once everything the page waits for is there and while none is known to be old. */
  readonly answers: PageAnswers<Requests> | undefined;

  /** What the load block gets; nothing when a visitor has the page open, for whom nothing is loaded. */
  readonly load: PageLoading | undefined;

  /**
   * Takes that a change was stored and the first request could not be read after it. The answer in the cache at that
   * time is the old one, and not the one of the press: another read may have come between. One of another account is
   * not old.
   */
  readonly onSavedNotRead: () => void;
}

/**
 * Asks the session and then the requests of the page, and keeps the answers of one account from the page of another
 * one. The page belongs to the account it got first. An answer that names another one means that another tab of the
 * browser signed in to another account. Then every answer with data of a user is dropped, and the session is asked
 * again; until it has answered, the page counts as not signed in and asks for nothing else. After that the page
 * belongs to the account it gets next. Two first answers that name two accounts count as such a change too.
 *
 * The requests are sent only when the session answer says signed in, so a visitor never triggers one. An answer gets
 * its type from the key of its query, because `useQueries` knows none for a list of any length.
 *
 * @returns The session, whether the page may ask, the answers of its requests, and whether they are of its account.
 */
const useOwnAnswers = <Requests extends PageRequests>({ requests, accountIdOf }: PageLoadOptions<Requests>) => {
  const queryClient = useQueryClient();
  const session = useQuery(sessionQueryOptions());
  const [accountId, setAccountId] = useState<string>();
  const [oldAnswerAt, setOldAnswerAt] = useState<number>();
  const isSignedIn = session.data?.state === "SignedIn" && session.dataUpdatedAt !== oldAnswerAt;
  const isNeeded = requests.map(({ enabled }) => isSignedIn && enabled !== false);
  const results = useQueries({
    queries: requests.map((request, index) => ({ ...request, enabled: isNeeded[index] === true })),
  });
  const needed = results.filter((_, index) => isNeeded[index]);
  const answers = results.map(({ data }, index) => (isNeeded[index] ? data : undefined)) as PageAnswer<Requests>[];
  const ids = answers.map((answer) => accountIdOf(answer));
  const answeredId = accountId ?? ids.find((id) => id !== undefined);
  const isAnother = ids.some((id) => id !== undefined && id !== answeredId);

  if (isAnother) {
    setOldAnswerAt(session.dataUpdatedAt);
    setAccountId(undefined);
  } else if (accountId !== answeredId) {
    setAccountId(answeredId);
  }

  useEffect(() => {
    if (oldAnswerAt !== undefined) {
      dropUserData(queryClient);
      void markSessionStale(queryClient);
    }
  }, [oldAnswerAt, queryClient]);

  const isOwn = isSignedIn && !isAnother;
  return { session, isSignedIn, results, needed, answers: answers as PageAnswers<Requests>, accountId, isOwn };
};

/**
 * Loads what a page of a signed-in user needs: the session, and for a signed-in answer the requests of the page
 * together. Everything counts as one load, with one failure: the failure stays while it is asked again, through a wait
 * for the session and the one for the requests after it. An answer whose last read failed is not given out, because it
 * may be old, and neither is one from before a change that was stored.
 *
 * "Try again" asks only what failed. When everything is there after it, keyboard focus goes to the title of the page,
 * because the button has left; a first load moves no focus. A read that failed after a stored change says so until it
 * was read, however often that is tried again. Focus also goes to the title when what the page showed leaves it,
 * because an open form or a button that had it is gone. An address with a section has a place of its own for the first
 * load of a visit: see `useSectionAddress`. Focus that the user put into something else, such as the header, is left
 * there.
 *
 * @typeParam Requests - The requests.
 * @param options - The requests, how an answer names its account, and what opens the page at a section.
 * @returns The answers and what the load block gets.
 */
export const usePageLoad = <const Requests extends PageRequests>(
  options: PageLoadOptions<Requests>,
): PageLoad<Requests> => {
  const { requests, accountIdOf, openAtSection } = options;
  const queryClient = useQueryClient();
  const { session, isSignedIn, results, needed, answers, accountId, isOwn } = useOwnAnswers(options);
  const [savedAfter, setSavedAfter] = useState<number>();
  const waitsForTitleRef = useRef(false);
  const wasShownRef = useRef(false);

  const asked = isSignedIn ? needed : [session];
  const isAsking = asked.some(({ fetchStatus }) => fetchStatus !== "idle");
  const failure = useKeptFailure(asked.find(({ error }) => error !== null)?.error ?? null, isAsking);
  const isChangeSaved = savedAfter !== undefined && savedAfter === results[0]?.dataUpdatedAt;
  const isShown = isOwn && !isChangeSaved && needed.every(({ isSuccess }) => isSuccess);

  useEffect(() => {
    const isAtSection = isShown && openAtSection?.() === true;
    const needsTitle = isShown ? waitsForTitleRef.current : wasShownRef.current;
    if (needsTitle && !isAtSection && isFocusWith()) {
      focusPageTitle();
    }
    waitsForTitleRef.current &&= !isShown;
    wasShownRef.current = isShown;
  }, [isShown, openAtSection]);

  const onTryAgain = (): void => {
    if (isAsking) {
      return;
    }
    waitsForTitleRef.current = true;
    asked.filter(({ isError }) => isError).forEach(({ refetch }) => void refetch({ cancelRefetch: false }));
  };

  const failedTimes = results.reduce((sum, { errorUpdateCount }) => sum + errorUpdateCount, session.errorUpdateCount);

  return {
    answers: isShown ? answers : undefined,
    load:
      session.data?.state === "SignedOut" ? undefined : { failure, failedTimes, isAsking, onTryAgain, isChangeSaved },
    onSavedNotRead: () => {
      const now = queryClient.getQueryState<PageAnswers<Requests>[0]>(requests[0].queryKey);
      if (accountId !== undefined && accountIdOf(now?.data) === accountId) {
        setSavedAfter(now?.dataUpdatedAt);
      }
    },
  };
};
