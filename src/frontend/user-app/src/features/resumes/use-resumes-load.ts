import { queryOptions, useQuery } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { libraryQueryOptions, resumesQueryOptions, userDataKey, watchUserData } from "@/api";
import type { LibraryResponseDto, ResumesResponseDto } from "@/api";
import { usePageLoad } from "@/shared/page-parts";
import type { LoadBlockProps } from "@/shared/page-parts";

/**
 * What the page knows of a library: whose it is, and whether a resume could show something of it.
 */
interface ListedLibrary {
  readonly libraryId: string;

  /** Whether there is an item to tick. The name and the location of the profile are none. */
  readonly hasItems: boolean;
}

/**
 * What {@link useResumesLoad} gives the page.
 */
export interface ResumesLoad {
  /** The list of the signed-in user; nothing until an answer came after the page was opened. */
  readonly list: ResumesResponseDto | undefined;

  /** Whether the library is known to hold nothing to tick. It is asked only for a user without a resume. */
  readonly isLibraryEmpty: boolean;

  /** What the load block gets; nothing for a visitor. */
  readonly load: Omit<LoadBlockProps, "loadingText" | "savedText"> | undefined;

  /** Takes that a change was stored and the list could not be read after it. */
  readonly onSavedNotRead: () => void;
}

const hasItems = (library: LibraryResponseDto): boolean =>
  Object.values(library).some((part) => Array.isArray(part) && part.length > 0);

/**
 * Asks for the library behind a list without a resume. The answer only picks a sentence, so a failure is an answer too:
 * it gives nothing, and the page says no failure.
 */
const listedLibraryOptions = queryOptions({
  queryKey: [...userDataKey, "library-of-resumes"] as const,
  queryFn: ({ client }): Promise<ListedLibrary | null> =>
    client.query(libraryQueryOptions()).then(
      (library) => ({ libraryId: library.libraryId, hasItems: hasItems(library) }),
      () => null,
    ),
  retry: false,
  refetchOnReconnect: false,
  refetchOnWindowFocus: false,
  gcTime: 0,
  staleTime: 0,
});

const libraryIdOf = (answer: ResumesResponseDto | ListedLibrary | null | undefined): string | undefined =>
  answer?.libraryId;

/**
 * Loads the page of the resumes: the session, the list, and the library only when the list is empty. The list stays in
 * the cache for a while after its page was left, and that one is never shown: a resume in it may be renamed or deleted
 * since. So the list is there once an answer came after the page was opened.
 *
 * @returns The list, what is known of the library, and what the load block gets.
 */
export const useResumesLoad = (): ResumesLoad => {
  const { data, isFetchedAfterMount } = useQuery({ ...resumesQueryOptions(), enabled: false });
  const isListEmpty = isFetchedAfterMount && data?.resumes.length === 0;
  const { answers, load, onSavedNotRead } = usePageLoad({
    requests: [resumesQueryOptions(), { ...listedLibraryOptions, enabled: isListEmpty }],
    accountIdOf: libraryIdOf,
  });

  return {
    list: isFetchedAfterMount ? answers?.[0] : undefined,
    isLibraryEmpty: answers?.[1]?.hasItems === false,
    load,
    onSavedNotRead,
  };
};

/**
 * Reads the list after the server refused a change because the resume is another one by now, and puts it on the page.
 * It is read beside the query of the page, so a read that fails takes neither the page nor a typed name away. A list
 * that came to the page meanwhile is the newer one and stays.
 *
 * @param queryClient - The query client of the app.
 * @returns The list, which can be the one of another account; nothing when the data of the user was dropped meanwhile.
 * It rejects when the list could not be read.
 */
export const readStoredResumes = async (queryClient: QueryClient): Promise<ResumesResponseDto | undefined> => {
  const isDropped = watchUserData(queryClient);
  const { queryKey, queryFn } = resumesQueryOptions();
  const readsBefore = queryClient.getQueryState(queryKey)?.dataUpdateCount;
  const list = await queryClient
    .query({
      queryKey: [...queryKey, "aside"] as const,
      queryFn: (context) => queryFn?.({ ...context, queryKey }) ?? null,
      retry: false,
      staleTime: 0,
      gcTime: 0,
    })
    .catch((error: unknown) => {
      if (isDropped()) {
        return null;
      }
      throw error;
    });
  if (list === null || isDropped()) {
    return undefined;
  }
  if (queryClient.getQueryState(queryKey)?.dataUpdateCount === readsBefore) {
    queryClient.setQueryData(queryKey, list);
  }
  return list;
};
