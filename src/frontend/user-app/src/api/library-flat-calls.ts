import {
  getAddSpokenLanguageMutationOptions,
  getDeleteSpokenLanguageMutationOptions,
  getEditSpokenLanguageMutationOptions,
  getOrderSpokenLanguagesMutationOptions,
} from "./generated/endpoints/library/library";
import { libraryCall, sentCall } from "./library-call";

export { LanguageLevel } from "./generated/model/language-level.zod";
export type { SpokenLanguageResponseDto } from "./generated/model/spoken-language-response-dto.zod";

/**
 * The call of the `addSpokenLanguage` operation, as a function whose argument is `{ data }` with the id of the library
 * on the page and the values. The new language goes to the end of the list. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useAddSpokenLanguage = libraryCall(() => getAddSpokenLanguageMutationOptions<Error>());

/**
 * The call of the `editSpokenLanguage` operation, as a function whose argument is `{ spokenLanguageId, data }` with the
 * version the user saw and its name and its level. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useEditSpokenLanguage = libraryCall(() => getEditSpokenLanguageMutationOptions<Error>());

/**
 * The call of the `deleteSpokenLanguage` operation, as a function whose argument is `{ spokenLanguageId, params }` with
 * the version the user saw. It ends as `useDeleteContact` does.
 *
 * @returns The function.
 */
export const useDeleteSpokenLanguage = libraryCall(() => getDeleteSpokenLanguageMutationOptions<Error>());

/**
 * The call of the `orderSpokenLanguages` operation, as a function whose argument is `{ data }` with the ids of every
 * language in the new order. It ends as `useOrderContacts` does.
 *
 * @returns The function.
 */
export const useOrderSpokenLanguages = sentCall(() => getOrderSpokenLanguagesMutationOptions<Error>());
