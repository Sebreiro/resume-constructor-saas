import { useQueryClient } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { ApiHttpError } from "./errors";
import { createResume, deleteResume, renameResume } from "./generated/endpoints/resumes/resumes";
import type { CreateResumeRequestDto } from "./generated/model/create-resume-request-dto.zod";
import type { DeleteResumeParams } from "./generated/model/delete-resume-params.zod";
import type { RenameResumeRequestDto } from "./generated/model/rename-resume-request-dto.zod";
import type { ResumeResponseDto } from "./generated/model/resume-response-dto.zod";
import { sentCall } from "./library-call";
import { resumeQueryOptions, resumesQueryOptions } from "./resume-query";
import type { ResumeListItemResponseDto, ResumesResponseDto } from "./resume-query";
import { answerTaker, resumeChangesOf } from "./resume-sending";
import { watchUserData } from "./user-data";

/**
 * How a call that makes, renames or deletes a resume ended, when it did not fail:
 *
 * - `saved`: the server stored it, and the cached list says so.
 * - `savedNotRead`: the server stored it, but the list could not be read after it, or no page shows the list.
 * - `dropped`: the data of its user was dropped while the call ran, because the user signed out or another one signed
 *   in. Nothing was stored in the app, whatever the server answered, and the caller has nothing to say or to do.
 *
 * A change the server did not store is no value of this type: its call rejects with one of the api module's errors.
 *
 * @typeParam Item - The resume as it is now; nothing for a deletion.
 */
export type ResumeCallEnd<Item = unknown> =
  | { readonly kind: "saved"; readonly item: Item }
  | { readonly kind: "savedNotRead"; readonly item: Item }
  | { readonly kind: "dropped" };

const dropped = { kind: "dropped" } as const;

/**
 * Runs a call of a user, and gives its end, whether it is an answer or an error, only while the data of this user is
 * there.
 */
const unlessDropped = async <Item>(
  queryClient: QueryClient,
  call: () => Promise<ResumeCallEnd<Item>>,
): Promise<ResumeCallEnd<Item>> => {
  const isDropped = watchUserData(queryClient);
  try {
    const end = await call();
    return isDropped() ? dropped : end;
  } catch (error) {
    if (isDropped()) {
      return dropped;
    }
    throw error;
  }
};

/**
 * Builds the hook of a call. The request is sent once. The end of the user is looked for twice: inside the mutation,
 * so an error that belongs to the last user does not make the app ask for the session of the next one, and around it,
 * because a lost session ends its user while the call waits for the new session answer.
 *
 * @param run - Sends the request and stores what it answers.
 * @returns The hook.
 */
const resumeCall = <Variables, Item>(
  run: (queryClient: QueryClient, variables: Variables) => Promise<ResumeCallEnd<Item>>,
) => {
  const useSend = sentCall<ResumeCallEnd<Item>, Variables>(() => {
    const queryClient = useQueryClient();
    return { mutationFn: (variables) => unlessDropped(queryClient, () => run(queryClient, variables)) };
  });

  return () => {
    const send = useSend();
    const queryClient = useQueryClient();
    return (variables: Variables): Promise<ResumeCallEnd<Item>> => unlessDropped(queryClient, () => send(variables));
  };
};

/**
 * Changes the cached list after an answer of the server. A read of the list that still runs is ended, because it may
 * have been answered before the change. Without a list there is nothing to change.
 */
const changeList = (
  queryClient: QueryClient,
  change: (resumes: readonly ResumeListItemResponseDto[]) => ResumeListItemResponseDto[],
): void => {
  const { queryKey } = resumesQueryOptions();
  const list = queryClient.getQueryData(queryKey);
  if (list !== undefined) {
    void queryClient.cancelQueries({ queryKey, exact: true });
    queryClient.setQueryData(queryKey, { ...list, resumes: change(list.resumes) });
  }
};

/**
 * Reads the list of the resumes again when a page shows it, and waits for the answer. A read that still runs is ended
 * first, because its answer may be older than what was done before.
 *
 * @param queryClient - The query client of the app.
 * @returns The list; nothing when the read failed, when no page shows the list, and when the data of the user was
 * dropped meanwhile.
 */
export const readPageResumes = async (queryClient: QueryClient): Promise<ResumesResponseDto | undefined> => {
  const { queryKey } = resumesQueryOptions();
  const shown = { queryKey, exact: true, type: "active" } as const;
  const isDropped = watchUserData(queryClient);
  if (queryClient.getQueryCache().find(shown) === undefined) {
    return undefined;
  }
  const isRead = await queryClient.refetchQueries(shown, { throwOnError: true }).then(
    () => !isDropped(),
    () => false,
  );
  return isRead ? queryClient.getQueryData(queryKey) : undefined;
};

/**
 * Reads the list after a change that was stored, and tells how the call ends.
 */
const endAfterRead = async <Item>(queryClient: QueryClient, item: Item): Promise<ResumeCallEnd<Item>> => {
  const list = await readPageResumes(queryClient);
  return { kind: list === undefined ? "savedNotRead" : "saved", item };
};

const listItemOf = ({ id, name, version, createdAt }: ResumeResponseDto): ResumeListItemResponseDto => ({
  id,
  name,
  version,
  createdAt,
});

/**
 * The call of the `createResume` operation, as a function whose argument is `{ data }` with the id of the library on
 * the page and the name. The new resume is in the cache and the first of the cached list when the call ends, so its
 * page knows it at once. The list is not read again, so the call ends as `saved` or `dropped`. A resume the server did
 * not make rejects with one of the api module's errors, after a lost session once the session is known again. The call
 * is not retried.
 *
 * @returns The function.
 */
export const useCreateResume = resumeCall(
  async (
    queryClient,
    { data }: { readonly data: CreateResumeRequestDto },
  ): Promise<ResumeCallEnd<ResumeResponseDto>> => {
    const take = answerTaker(queryClient);
    const resume = take(await createResume(data));
    if (resume === undefined) {
      return dropped;
    }
    changeList(queryClient, (resumes) => [listItemOf(resume), ...resumes.filter(({ id }) => id !== resume.id)]);
    return { kind: "saved", item: resume };
  },
);

/**
 * The call of the `renameResume` operation, as a function whose argument is `{ resumeId, data }` with the version the
 * user saw and the name. The new name is in the cache, and then the list is read again when a page shows it. The call
 * ends as a {@link ResumeCallEnd} or rejects as {@link useCreateResume} does.
 *
 * @returns The function.
 */
export const useRenameResume = resumeCall(
  async (
    queryClient,
    { resumeId, data }: { readonly resumeId: string; readonly data: RenameResumeRequestDto },
  ): Promise<ResumeCallEnd<ResumeResponseDto>> => {
    const take = answerTaker(queryClient);
    const resume = take(await renameResume(resumeId, data));
    if (resume === undefined) {
      return dropped;
    }
    changeList(queryClient, (resumes) => resumes.map((one) => (one.id === resume.id ? listItemOf(resume) : one)));
    return endAfterRead(queryClient, resume);
  },
);

const isGone = (error: unknown): boolean => error instanceof ApiHttpError && error.status === 404;

/**
 * The call of the `deleteResume` operation, as a function whose argument is `{ resumeId, params }` with the version the
 * user saw. A resume that is not there any more is as good as deleted. Then the resume leaves the cache and the cached
 * list, every change the app still holds for it is dropped, and the list is read again when a page shows it. After a
 * refusal or a failure nothing is dropped. The call ends as {@link useRenameResume} does, with no item.
 *
 * @returns The function.
 */
export const useDeleteResume = resumeCall(
  async (
    queryClient,
    { resumeId, params }: { readonly resumeId: string; readonly params: DeleteResumeParams },
  ): Promise<ResumeCallEnd<undefined>> => {
    const isDropped = watchUserData(queryClient);
    await deleteResume(resumeId, params).catch((error: unknown) => {
      if (!isGone(error)) {
        throw error;
      }
    });
    if (isDropped()) {
      return dropped;
    }
    resumeChangesOf(queryClient).drop(resumeId);
    queryClient.removeQueries({ queryKey: resumeQueryOptions(resumeId).queryKey });
    changeList(queryClient, (resumes) => resumes.filter(({ id }) => id !== resumeId));
    return endAfterRead(queryClient, undefined);
  },
);
