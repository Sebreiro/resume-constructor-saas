import { focusManager, useQuery, useQueryClient } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState } from "react";
import {
  answerTaker,
  ApiHttpError,
  libraryQueryOptions,
  markSessionStale,
  readStoredLibrary,
  resumeChangesOf,
  resumeQueryOptions,
  sessionQueryOptions,
  watchUserData,
} from "@/api";
import type { LibraryResponseDto, ResumeResponseDto } from "@/api";
import { useNewest, usePageLoad, useSectionAddress } from "@/shared/page-parts";
import type { PageLoading } from "@/shared/page-parts";
import type { ResumeChoices } from "@/shared/resume";
import { composerSections } from "./composer-sections";

/**
 * What an id of a resume looks like: the form in which the server writes one. The address may hold any text, and what
 * has another form names no resume, so nothing is asked for it. An id in capitals would be found by the server, but its
 * answer and the page would then call the resume by two names.
 */
const resumeIdPattern = /^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/u;

/**
 * The last answers of the server for a page, each of them only when it came since the page was opened.
 */
export interface StoredAnswers {
  /** The library of the signed-in user. */
  readonly library: LibraryResponseDto | undefined;

  /** The resume, without the changes that wait. */
  readonly resume: ResumeResponseDto | undefined;
}

/**
 * Reads the last answers about the library and a resume from the cache, and asks for nothing. The cache keeps a resume
 * after its page was left. That one is not given out, so a page that opens never shows a state of an earlier visit.
 *
 * @param resumeId - The id of the resume.
 * @returns The answers that are there.
 */
export const useStoredAnswers = (resumeId: string): StoredAnswers => {
  const { data: library } = useQuery({ ...libraryQueryOptions(), enabled: false });
  const { data: resume, isFetchedAfterMount } = useQuery({ ...resumeQueryOptions(resumeId), enabled: false });
  return { library, resume: isFetchedAfterMount ? resume : undefined };
};

const isNotFound = (error: unknown): boolean => error instanceof ApiHttpError && error.status === 404;

/**
 * Reads the library and the resume of an open page again, both at the same time, and lets the page take both answers
 * in one step. Both go aside first, so a read that fails takes nothing from the page. The resume has a key of its own
 * for that, in the data of the user and with no time in the cache. After a sign-out, and when another account signed
 * in, the reads are cancelled and nothing is stored.
 *
 * @param queryClient - The query client of the app.
 * @param resumeId - The id of the resume.
 * @param onGone - Runs when the server says that there is no such resume.
 * @returns A promise that settles when the page has both, and rejects with the error of the read that failed.
 */
const readStoredPage = async (queryClient: QueryClient, resumeId: string, onGone: () => void): Promise<void> => {
  const take = answerTaker(queryClient);
  const { queryKey } = resumeQueryOptions(`${resumeId} aside ${crypto.randomUUID()}`);
  const resume = queryClient.query({ ...resumeQueryOptions(resumeId), queryKey, gcTime: 0 });
  resume.catch((error: unknown) => {
    if (isNotFound(error)) {
      onGone();
    }
  });
  await readStoredLibrary(
    queryClient,
    (answer) => {
      if (answer !== undefined) {
        take(answer);
      }
    },
    resume,
  );
};

/**
 * Asks the session again, as the first step of a read after a refusal: the refusal can come from a session that is
 * over or belongs to somebody else by now.
 *
 * @param queryClient - The query client of the app.
 * @returns Whether the page still belongs to the same user. A session request that fails rejects with its error.
 */
const isSameUser = async (queryClient: QueryClient): Promise<boolean> => {
  const isDropped = watchUserData(queryClient);
  await markSessionStale(queryClient);
  const error = queryClient.getQueryState(sessionQueryOptions().queryKey)?.error;
  if (error) {
    throw error;
  }
  return !isDropped();
};

/**
 * Tells whether there is no such resume: the server said so in the load or in a later read, or the address holds no
 * id. Once it is gone it stays gone, and the changes that wait for it are dropped.
 *
 * @param resumeId - What the address holds.
 * @returns Whether it is gone, and the function that says so after a later read.
 */
const useGoneResume = (resumeId: string) => {
  const queryClient = useQueryClient();
  const { data: session } = useQuery(sessionQueryOptions());
  const { error } = useQuery({ ...resumeQueryOptions(resumeId), enabled: false });
  const [isGone, setIsGone] = useState(false);
  const isMissing = isNotFound(error) || (session?.state === "SignedIn" && !resumeIdPattern.test(resumeId));

  if (isMissing && !isGone) {
    setIsGone(true);
  }

  useEffect(() => {
    if (isGone) {
      resumeChangesOf(queryClient).drop(resumeId);
    }
  }, [isGone, queryClient, resumeId]);

  return { isGone: isGone || isMissing, setIsGone };
};

/**
 * Runs a read each time the browser shows the tab again, as soon as the session is known anew. The query of the
 * session asks by itself then. A session request that fails is no answer, so nothing is read after it.
 *
 * @param read - The read.
 */
const useReadAtReturn = (read: () => void): void => {
  const { dataUpdatedAt } = useQuery(sessionQueryOptions());
  const readNow = useNewest(read);
  const isBackRef = useRef(false);

  useEffect(
    () =>
      focusManager.subscribe((isFocused) => {
        isBackRef.current = isFocused;
      }),
    [],
  );

  useEffect(() => {
    if (isBackRef.current) {
      isBackRef.current = false;
      readNow();
    }
  }, [dataUpdatedAt, readNow]);
};

/**
 * What {@link useComposerLoad} gets.
 */
export interface ComposerLoadOptions {
  /** What the address holds as the id of the resume. */
  readonly resumeId: string;

  /** The answers of {@link useStoredAnswers}. */
  readonly stored: StoredAnswers;

  /** The choices made of them; undefined while an answer is missing. */
  readonly choices: ResumeChoices | undefined;
}

/**
 * What {@link useComposerLoad} gives the page.
 */
export interface ComposerLoad {
  /** Whether the page shows the resume: everything it waits for is there and belongs to its account. */
  readonly isShown: boolean;

  /** Whether there is no such resume. */
  readonly isGone: boolean;

  /** What the load block gets; nothing for a visitor. */
  readonly load: PageLoading | undefined;
}

const libraryIdOf = (answer: LibraryResponseDto | ResumeResponseDto | undefined): string | undefined =>
  answer !== undefined && "libraryId" in answer ? answer.libraryId : undefined;

const noHeadings = { head: "", headingOf: () => "" };

/**
 * Lists the places of the page that an address can name: the sections that stand in the choices, and the two regions.
 * An empty library has no section on the page.
 */
const placesOf = (choices: ResumeChoices | undefined): readonly { readonly id: string }[] => {
  if (choices === undefined) {
    return [];
  }
  const sections = choices.isEmpty ? [] : composerSections(choices, noHeadings);
  return [...sections, { id: "choices" }, { id: "content" }];
};

/**
 * Loads the page of one resume, and keeps it up to date.
 *
 * - The session, the library and the resume are one wait and one failure: see `usePageLoad`. An address with a section
 *   opens the page there: see `useSectionAddress`.
 * - When the browser shows the tab again, the library and the resume are read after the session, and the page takes
 *   both in one step. A failure of this read is silent, and the page stays as it is.
 * - After a change that was refused, the queue of the changes reads the session, the library and the resume in the same
 *   way, and says how that went.
 *
 * @param options - The id, the answers that are there, and the choices made of them.
 * @returns What the page shows now.
 */
export const useComposerLoad = ({ resumeId, stored, choices }: ComposerLoadOptions): ComposerLoad => {
  const queryClient = useQueryClient();
  const { isGone, setIsGone } = useGoneResume(resumeId);
  const openAtSection = useSectionAddress({ path: `/resumes/${resumeId}`, sections: placesOf(choices) });
  const { answers, load } = usePageLoad({
    requests: [libraryQueryOptions(), { ...resumeQueryOptions(resumeId), enabled: !isGone }],
    accountIdOf: libraryIdOf,
    ...(stored.resume === undefined ? {} : { openAtSection }),
  });
  const isShown = answers !== undefined && choices !== undefined && !isGone;

  const read = useNewest(() =>
    readStoredPage(queryClient, resumeId, () => {
      setIsGone(true);
    }),
  );

  useReadAtReturn(() => {
    if (isShown) {
      read().catch(() => undefined);
    }
  });

  useEffect(
    () =>
      resumeChangesOf(queryClient).attach(resumeId, async () => {
        if (await isSameUser(queryClient)) {
          await read();
        }
      }),
    [queryClient, resumeId, read],
  );

  return { isShown, isGone, load };
};
