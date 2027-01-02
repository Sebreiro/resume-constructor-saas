import type { QueryClient } from "@tanstack/react-query";
import { useQueryClient } from "@tanstack/react-query";
import { useSyncExternalStore } from "react";
import { ApiHttpError } from "./errors";
import { orderResumeItems, orderResumeSections, showResumeItems } from "./generated/endpoints/resumes/resumes";
import type { ResumeResponseDto } from "./generated/model/resume-response-dto.zod";
import type { ResumeChange, ResumeChangeState } from "./resume-change-steps";
import { createResumeChanges } from "./resume-changes";
import type { ResumeChanges } from "./resume-changes";
import { newerResume, resumeQueryOptions } from "./resume-query";
import { isSessionLostError, markSessionStale } from "./session-query";

export type { ResumeChange, ResumeChangePhase, ResumeChangeState } from "./resume-change-steps";
export type { ResumeChanges } from "./resume-changes";

/**
 * Sends one change of a resume to the route of its kind.
 */
const send = (resumeId: string, change: ResumeChange): Promise<ResumeResponseDto> => {
  switch (change.kind) {
    case "shown":
      return showResumeItems(resumeId, { isShown: change.isShown, itemIds: [...change.itemIds] });
    case "itemOrder":
      return orderResumeItems(resumeId, { itemIds: [...change.itemIds] });
    case "sectionOrder":
      return orderResumeSections(resumeId, { sections: [...change.sections] });
  }
};

/**
 * Tells whether an error means that a change can never be stored: the resume, an item or a list is not what the page
 * shows any more. Every other error can be another one the next time.
 */
const isRefusal = (error: unknown): boolean =>
  error instanceof ApiHttpError && (error.status === 404 || error.status === 409);

/**
 * Stores the answer of a resume for its page, and for the next time the page opens. An older answer than the one in
 * the cache is not stored. The query is made first when there is none, so the answer stays as long as a read would.
 *
 * @param queryClient - The query client of the app.
 * @param answer - The whole resume, as the server answered it.
 * @returns The resume that is in the cache now.
 */
const accept = (queryClient: QueryClient, answer: ResumeResponseDto): ResumeResponseDto => {
  const options = resumeQueryOptions(answer.id);
  const held = queryClient.getQueryData(options.queryKey);
  const newer = newerResume(held, answer);
  if (newer === held) {
    return held;
  }
  queryClient.getQueryCache().build(queryClient, queryClient.defaultQueryOptions(options));
  return queryClient.setQueryData(options.queryKey, newer) ?? newer;
};

const queues = new WeakMap<QueryClient, ResumeChanges>();

const makeQueue = (queryClient: QueryClient): ResumeChanges =>
  createResumeChanges<ResumeResponseDto>({
    send,
    accept: (answer) => {
      accept(queryClient, answer);
    },
    isRefusal,
    onLost: (error) => {
      if (isSessionLostError(error)) {
        void markSessionStale(queryClient);
      }
    },
  });

/**
 * Gives the queue of the changes of all resumes. It belongs to the query client and not to a page, so the sending goes
 * on when a page is left. Each answer goes into the cache of {@link resumeQueryOptions}, unless a newer one is there,
 * and never a guess: what a page shows before the answer it makes itself from the changes that wait.
 *
 * A change that is answered with a lost session marks the session stale, as every other call does.
 *
 * @param queryClient - The query client of the app.
 * @returns The queue, the same one each time.
 */
export const resumeChangesOf = (queryClient: QueryClient): ResumeChanges => {
  const queue = queues.get(queryClient) ?? makeQueue(queryClient);
  queues.set(queryClient, queue);
  return queue;
};

/**
 * Follows what the queue does for one resume: what waits, what was not stored, and the phase.
 *
 * @param resumeId - The id of the resume.
 * @returns The state, the same object until something of this resume changed.
 */
export const useResumeChangeState = (resumeId: string): ResumeChangeState => {
  const { subscribe, stateOf } = resumeChangesOf(useQueryClient());
  return useSyncExternalStore(subscribe, () => stateOf(resumeId));
};
