import { CancelledError, notifyManager } from "@tanstack/react-query";
import type { QueryClient, QueryState } from "@tanstack/react-query";
import {
  getAddBulletMutationOptions,
  getAddContactMutationOptions,
  getAddJobMutationOptions,
  getAddRoleMutationOptions,
  getDeleteBulletMutationOptions,
  getDeleteContactMutationOptions,
  getDeleteJobMutationOptions,
  getDeleteRoleMutationOptions,
  getEditBulletMutationOptions,
  getEditContactMutationOptions,
  getEditJobMutationOptions,
  getEditRoleMutationOptions,
  getLibrary,
  getOrderBulletsMutationOptions,
  getOrderContactsMutationOptions,
  getOrderJobsMutationOptions,
  getOrderRolesMutationOptions,
  getSaveProfileMutationOptions,
} from "./generated/endpoints/library/library";
import { libraryCall, sentCall, sessionAnsweredAfter } from "./library-call";
import { libraryQueryOptions } from "./library-query";
import type { LibraryResponseDto } from "./library-query";
import { userDataKey, watchUserData } from "./user-data";

export type { BulletResponseDto } from "./generated/model/bullet-response-dto.zod";
export type { ContactResponseDto } from "./generated/model/contact-response-dto.zod";
export { ContactType } from "./generated/model/contact-type.zod";
export type { JobResponseDto } from "./generated/model/job-response-dto.zod";
export type { ProfileResponseDto } from "./generated/model/profile-response-dto.zod";
export type { RoleResponseDto } from "./generated/model/role-response-dto.zod";
export type { SaveProfileRequestDto } from "./generated/model/save-profile-request-dto.zod";
export type { TextRunRequestDto } from "./generated/model/text-run-request-dto.zod";
export type { TextRunResponseDto } from "./generated/model/text-run-response-dto.zod";

/**
 * The call of the `saveProfile` operation, as a function whose argument is `{ data }` with the id of the library on
 * the page, the values and the version the user saw; a first profile has no version. After the server stored the
 * profile the library is read again, and the call resolves when the answer is in the cache: with `saved` and that
 * library, or with `savedNotRead` when the read failed. A profile the server did not store rejects with one of the api
 * module's errors, which carries the problem code and the field errors when the server sent them, and nothing is read.
 * After an answer that says the session is lost, the call rejects once the session is known again. The call is not
 * retried.
 *
 * @returns The function.
 */
export const useSaveProfile = libraryCall(() => getSaveProfileMutationOptions<Error>());

/**
 * The call of the `addContact` operation, as a function whose argument is `{ data }` with the id of the library on the
 * page and the values. The new contact goes to the end of the list. It ends as {@link useSaveProfile} does.
 *
 * @returns The function.
 */
export const useAddContact = libraryCall(() => getAddContactMutationOptions<Error>());

/**
 * The call of the `editContact` operation, as a function whose argument is `{ contactId, data }` with the version the
 * user saw and every value: a label that is left out is removed. It ends as {@link useSaveProfile} does.
 *
 * @returns The function.
 */
export const useEditContact = libraryCall(() => getEditContactMutationOptions<Error>());

/**
 * The call of the `deleteContact` operation, as a function whose argument is `{ contactId, params }` with the version
 * the user saw. It ends as {@link useSaveProfile} does, with no stored item.
 *
 * @returns The function.
 */
export const useDeleteContact = libraryCall(() => getDeleteContactMutationOptions<Error>());

/**
 * The call of the `orderContacts` operation, as a function whose argument is `{ data }` with the ids of every contact
 * in the new order. It reads nothing after it, because every end of a move reads the library in its own way: see {@link
 * readStoredLibrary}. An order the server did not store rejects with one of the api module's errors, after a lost
 * session once the session is known again. The call is not retried.
 *
 * @returns The function.
 */
export const useOrderContacts = sentCall(() => getOrderContactsMutationOptions<Error>());

/**
 * The call of the `addJob` operation, as a function whose argument is `{ data }` with the id of the library on the
 * page, the values and the first role. The new job goes to the end of the list, and the answer names its id and the one
 * of its role. It ends as {@link useSaveProfile} does.
 *
 * @returns The function.
 */
export const useAddJob = libraryCall(() => getAddJobMutationOptions<Error>());

/**
 * The call of the `editJob` operation, as a function whose argument is `{ jobId, data }` with the version the user saw
 * and every value of the job itself: a description that is left out is removed. Its roles stay as they are. It ends as
 * {@link useSaveProfile} does.
 *
 * @returns The function.
 */
export const useEditJob = libraryCall(() => getEditJobMutationOptions<Error>());

/**
 * The call of the `deleteJob` operation, which also deletes the roles and the bullets of the job, as a function whose
 * argument is `{ jobId, params }` with the version the user saw. It ends as {@link useDeleteContact} does.
 *
 * @returns The function.
 */
export const useDeleteJob = libraryCall(() => getDeleteJobMutationOptions<Error>());

/**
 * The call of the `orderJobs` operation, as a function whose argument is `{ data }` with the ids of every job in the
 * new order. It ends as {@link useOrderContacts} does.
 *
 * @returns The function.
 */
export const useOrderJobs = sentCall(() => getOrderJobsMutationOptions<Error>());

/**
 * The call of the `addRole` operation, as a function whose argument is `{ jobId, data }` with the job and the values.
 * The new role goes to the end of the job. It ends as {@link useSaveProfile} does.
 *
 * @returns The function.
 */
export const useAddRole = libraryCall(() => getAddRoleMutationOptions<Error>());

/**
 * The call of the `editRole` operation, as a function whose argument is `{ roleId, data }` with the version the user
 * saw and every value of the role itself: an end or a location that is left out is removed. Its bullets stay as they
 * are. It ends as {@link useSaveProfile} does.
 *
 * @returns The function.
 */
export const useEditRole = libraryCall(() => getEditRoleMutationOptions<Error>());

/**
 * The call of the `deleteRole` operation, which also deletes the bullets of the role, as a function whose argument is
 * `{ roleId, params }` with the version the user saw. The only role of a job is refused with the code `LastRole`. It
 * ends as {@link useDeleteContact} does.
 *
 * @returns The function.
 */
export const useDeleteRole = libraryCall(() => getDeleteRoleMutationOptions<Error>());

/**
 * The call of the `orderRoles` operation, as a function whose argument is `{ jobId, data }` with the job and the ids of
 * all its roles in the new order. It ends as {@link useOrderContacts} does.
 *
 * @returns The function.
 */
export const useOrderRoles = sentCall(() => getOrderRolesMutationOptions<Error>());

/**
 * The call of the `addBullet` operation, as a function whose argument is `{ roleId, data }` with the role and the runs
 * of the text. The new bullet goes to the end of the role. It ends as {@link useSaveProfile} does.
 *
 * @returns The function.
 */
export const useAddBullet = libraryCall(() => getAddBulletMutationOptions<Error>());

/**
 * The call of the `editBullet` operation, as a function whose argument is `{ bulletId, data }` with the version the
 * user saw and the runs of the whole text. It ends as {@link useSaveProfile} does.
 *
 * @returns The function.
 */
export const useEditBullet = libraryCall(() => getEditBulletMutationOptions<Error>());

/**
 * The call of the `deleteBullet` operation, as a function whose argument is `{ bulletId, params }` with the version the
 * user saw. It ends as {@link useDeleteContact} does.
 *
 * @returns The function.
 */
export const useDeleteBullet = libraryCall(() => getDeleteBulletMutationOptions<Error>());

/**
 * The call of the `orderBullets` operation, as a function whose argument is `{ roleId, data }` with the role and the
 * ids of all its bullets in the new order. It ends as {@link useOrderContacts} does.
 *
 * @returns The function.
 */
export const useOrderBullets = sentCall(() => getOrderBulletsMutationOptions<Error>());

/**
 * Reads the library of the signed-in user aside: the answer goes to the caller alone. Each read is a request of its own
 * and never the answer of one that started earlier, which may be older than the change before it.
 */
const readLibraryAside = (queryClient: QueryClient): Promise<LibraryResponseDto> =>
  queryClient.query({
    queryKey: [...userDataKey, "library-aside", crypto.randomUUID()],
    queryFn: () => getLibrary(),
    staleTime: 0,
    gcTime: 0,
    retry: false,
  });

/**
 * Counts the reads of a query that ended, with an answer or without one.
 */
const endedReads = (state?: QueryState): number => (state?.dataUpdateCount ?? 0) + (state?.errorUpdateCount ?? 0);

/**
 * Reads the library after a change that was refused, or that the page shows already, and puts it on the page. The read
 * goes aside first, so one that fails takes nothing from the page. A page that was left gets nothing.
 *
 * The page never goes back to an older library: a read of the page itself that runs is waited for, and when one ended
 * meanwhile, this one is read once more. A read that failed counts too: the page reads after each change that was
 * stored, so this library may be older than that change.
 *
 * Nothing is asked and nothing is stored once the data of the user was dropped: the library belongs to somebody who is
 * gone.
 *
 * @typeParam Beside - What the caller reads at the same time.
 * @param queryClient - The query client of the app.
 * @param onRead - Runs when the library was read and the page does not show it yet, so the caller can make its own
 * change of the page part of the same step. It gets what was read beside the library.
 * @param beside - A read that runs at the same time and whose answer belongs to the library. The page takes neither
 * before both are there, and a failure of it is a failure of the whole.
 * @returns The library as the server holds it now, once the page has taken it. A failed read rejects with one of the
 * api module's errors, after a lost session once the session is known again.
 */
export const readStoredLibrary = async <Beside>(
  queryClient: QueryClient,
  onRead: (beside: Beside | undefined) => void = () => undefined,
  beside?: Promise<Beside>,
): Promise<LibraryResponseDto> => {
  const isDropped = watchUserData(queryClient);
  const options = libraryQueryOptions();
  const shown = queryClient.getQueryCache().find({ queryKey: options.queryKey, exact: true, type: "active" });

  if (shown?.state.fetchStatus === "fetching") {
    await queryClient.query(options).catch(() => undefined);
  }
  if (isDropped()) {
    throw new CancelledError();
  }
  const readsBefore = endedReads(shown?.state);
  const reading = readLibraryAside(queryClient).catch(async (error: unknown) => {
    await sessionAnsweredAfter(queryClient, error);
    throw error;
  });
  const [library, readBeside] = await Promise.all([reading, beside]);
  if (isDropped() || shown?.isActive() !== true) {
    return library;
  }
  if (shown.state.fetchStatus === "fetching" || endedReads(shown.state) !== readsBefore) {
    return readStoredLibrary(queryClient, onRead, beside);
  }
  onRead(readBeside);
  queryClient.setQueryData(options.queryKey, library);
  await new Promise<void>((resolve) => {
    notifyManager.schedule(resolve);
  });
  return library;
};

/**
 * Brings the page up to date after a change that got no answer: the server may have stored it all the same. The library
 * is read as {@link readStoredLibrary} does it, so a read that fails takes nothing from the page. A page that was left
 * asks for nothing.
 *
 * @param queryClient - The query client of the app.
 * @returns A promise that settles when the page shows the library or keeps the one it has, and never rejects.
 */
export const showStoredLibrary = async (queryClient: QueryClient): Promise<void> => {
  const { queryKey } = libraryQueryOptions();
  if (queryClient.getQueryCache().find({ queryKey, exact: true, type: "active" }) !== undefined) {
    await readStoredLibrary(queryClient).catch(() => undefined);
  }
};
