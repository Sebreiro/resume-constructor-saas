import { queryOptions } from "@tanstack/react-query";
import { getResume, listResumes } from "./generated/endpoints/resumes/resumes";
import type { ResumeResponseDto } from "./generated/model/resume-response-dto.zod";
import { userDataKey } from "./user-data";

export type { ResumeListItemResponseDto } from "./generated/model/resume-list-item-response-dto.zod";
export type { ResumeResponseDto } from "./generated/model/resume-response-dto.zod";
export type { ResumesResponseDto } from "./generated/model/resumes-response-dto.zod";

/**
 * How long the list of the resumes stays in the cache after its page was left, in milliseconds.
 */
const listKeptFor = 60_000;

/**
 * What both queries have in common: an answer is stale at once, so each page that opens asks anew, and a query never
 * asks by itself while its page is open.
 */
const askedByItsPage = { staleTime: 0, refetchOnWindowFocus: false, refetchOnReconnect: false, retry: false } as const;

/**
 * Of two answers about one resume, gives the one that the server made last. Of two with the same revision that is the
 * one that was read later, because a change without an effect raises nothing.
 *
 * @param held - The answer the app has, when it has one.
 * @param answer - The one that came now.
 * @returns The newer one.
 */
export const newerResume = (held: ResumeResponseDto | undefined, answer: ResumeResponseDto): ResumeResponseDto =>
  held !== undefined && held.revision > answer.revision ? held : answer;

/**
 * The query options for the `listResumes` operation, for `useQuery(resumesQueryOptions())`: the name, the version and
 * the moment of each resume of the signed-in user, the newest first. The key starts with {@link userDataKey}, so the
 * list leaves the cache with its account.
 *
 * The list stays for one minute after its page was left, so the page of a resume that is opened from it knows the name
 * at once. It is stale by then, so a page of the list waits for an answer that came after it was opened.
 *
 * @returns The options.
 */
export const resumesQueryOptions = () =>
  queryOptions({
    queryKey: [...userDataKey, "resumes"] as const,
    queryFn: () => listResumes(),
    gcTime: listKeptFor,
    ...askedByItsPage,
  });

/**
 * The query options for the `getResume` operation, for `useQuery(resumeQueryOptions(resumeId))`: one resume, with what
 * is ticked and every order. The key starts with {@link userDataKey}.
 *
 * The answer stays in the cache until the session of its user ends, and not only as long as its page is open: changes
 * are sent after the page was left, and the last answer is what they stand on. It is small and holds no text of the
 * library.
 *
 * A read may be on its way while a change is answered. So a read that is older than the answer in the cache gives the
 * one in the cache, see {@link newerResume}.
 *
 * @param resumeId - The id of the resume.
 * @returns The options.
 */
export const resumeQueryOptions = (resumeId: string) =>
  queryOptions({
    queryKey: [...userDataKey, "resume", resumeId] as const,
    queryFn: async ({ client, queryKey }) => {
      const read = await getResume(resumeId);
      return newerResume(client.getQueryData<ResumeResponseDto>(queryKey), read);
    },
    gcTime: Infinity,
    ...askedByItsPage,
  });
