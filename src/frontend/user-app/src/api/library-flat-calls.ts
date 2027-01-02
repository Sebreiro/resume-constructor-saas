import {
  getAddCertificationMutationOptions,
  getAddEducationMutationOptions,
  getAddProjectMutationOptions,
  getAddSpokenLanguageMutationOptions,
  getAddSummaryMutationOptions,
  getDeleteCertificationMutationOptions,
  getDeleteEducationMutationOptions,
  getDeleteProjectMutationOptions,
  getDeleteSpokenLanguageMutationOptions,
  getDeleteSummaryMutationOptions,
  getEditCertificationMutationOptions,
  getEditEducationMutationOptions,
  getEditProjectMutationOptions,
  getEditSpokenLanguageMutationOptions,
  getEditSummaryMutationOptions,
  getOrderCertificationsMutationOptions,
  getOrderEducationMutationOptions,
  getOrderProjectsMutationOptions,
  getOrderSpokenLanguagesMutationOptions,
  getOrderSummariesMutationOptions,
} from "./generated/endpoints/library/library";
import { libraryCall, sentCall } from "./library-call";

export type { CertificationResponseDto } from "./generated/model/certification-response-dto.zod";
export type { EducationResponseDto } from "./generated/model/education-response-dto.zod";
export { LanguageLevel } from "./generated/model/language-level.zod";
export type { ProjectResponseDto } from "./generated/model/project-response-dto.zod";
export type { SpokenLanguageResponseDto } from "./generated/model/spoken-language-response-dto.zod";
export type { SummaryResponseDto } from "./generated/model/summary-response-dto.zod";

/**
 * The call of the `addSummary` operation, as a function whose argument is `{ data }` with the id of the library on the
 * page and the values. The new summary goes to the end of the list. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useAddSummary = libraryCall(() => getAddSummaryMutationOptions<Error>());

/**
 * The call of the `editSummary` operation, as a function whose argument is `{ summaryId, data }` with the version the
 * user saw and every value: a label that is left out is removed, and the text must be there. It ends as
 * `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useEditSummary = libraryCall(() => getEditSummaryMutationOptions<Error>());

/**
 * The call of the `deleteSummary` operation, as a function whose argument is `{ summaryId, params }` with the version
 * the user saw. It ends as `useDeleteContact` does.
 *
 * @returns The function.
 */
export const useDeleteSummary = libraryCall(() => getDeleteSummaryMutationOptions<Error>());

/**
 * The call of the `orderSummaries` operation, as a function whose argument is `{ data }` with the ids of every summary
 * in the new order. It ends as `useOrderContacts` does.
 *
 * @returns The function.
 */
export const useOrderSummaries = sentCall(() => getOrderSummariesMutationOptions<Error>());

/**
 * The call of the `addEducation` operation, as a function whose argument is `{ data }` with the id of the library on
 * the page and the values. The new education entry goes to the end of the list. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useAddEducation = libraryCall(() => getAddEducationMutationOptions<Error>());

/**
 * The call of the `editEducation` operation, as a function whose argument is `{ educationId, data }` with the version
 * the user saw and every value: a location, a date or a text that is left out is removed. It ends as `useSaveProfile`
 * does.
 *
 * @returns The function.
 */
export const useEditEducation = libraryCall(() => getEditEducationMutationOptions<Error>());

/**
 * The call of the `deleteEducation` operation, as a function whose argument is `{ educationId, params }` with the
 * version the user saw. It ends as `useDeleteContact` does.
 *
 * @returns The function.
 */
export const useDeleteEducation = libraryCall(() => getDeleteEducationMutationOptions<Error>());

/**
 * The call of the `orderEducation` operation, as a function whose argument is `{ data }` with the ids of every
 * education entry in the new order. It ends as `useOrderContacts` does.
 *
 * @returns The function.
 */
export const useOrderEducation = sentCall(() => getOrderEducationMutationOptions<Error>());

/**
 * The call of the `addSpokenLanguage` operation, as a function whose argument is `{ data }` with the id of the library
 * on the page and the values. The new language goes to the end of the list. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useAddSpokenLanguage = libraryCall(() => getAddSpokenLanguageMutationOptions<Error>());

/**
 * The call of the `editSpokenLanguage` operation, as a function whose argument is `{ spokenLanguageId, data }` with the
 * version the user saw and both values. It ends as `useSaveProfile` does.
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

/**
 * The call of the `addProject` operation, as a function whose argument is `{ data }` with the id of the library on the
 * page and the values. The new project goes to the end of the list. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useAddProject = libraryCall(() => getAddProjectMutationOptions<Error>());

/**
 * The call of the `editProject` operation, as a function whose argument is `{ projectId, data }` with the version the
 * user saw and every value: a link, a date or a text that is left out is removed. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useEditProject = libraryCall(() => getEditProjectMutationOptions<Error>());

/**
 * The call of the `deleteProject` operation, as a function whose argument is `{ projectId, params }` with the version
 * the user saw. It ends as `useDeleteContact` does.
 *
 * @returns The function.
 */
export const useDeleteProject = libraryCall(() => getDeleteProjectMutationOptions<Error>());

/**
 * The call of the `orderProjects` operation, as a function whose argument is `{ data }` with the ids of every project
 * in the new order. It ends as `useOrderContacts` does.
 *
 * @returns The function.
 */
export const useOrderProjects = sentCall(() => getOrderProjectsMutationOptions<Error>());

/**
 * The call of the `addCertification` operation, as a function whose argument is `{ data }` with the id of the library
 * on the page and the values. The new certification goes to the end of the list. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useAddCertification = libraryCall(() => getAddCertificationMutationOptions<Error>());

/**
 * The call of the `editCertification` operation, as a function whose argument is `{ certificationId, data }` with the
 * version the user saw and every value: an issuer, a date or a link that is left out is removed. It ends as
 * `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useEditCertification = libraryCall(() => getEditCertificationMutationOptions<Error>());

/**
 * The call of the `deleteCertification` operation, as a function whose argument is `{ certificationId, params }` with
 * the version the user saw. It ends as `useDeleteContact` does.
 *
 * @returns The function.
 */
export const useDeleteCertification = libraryCall(() => getDeleteCertificationMutationOptions<Error>());

/**
 * The call of the `orderCertifications` operation, as a function whose argument is `{ data }` with the ids of every
 * certification in the new order. It ends as `useOrderContacts` does.
 *
 * @returns The function.
 */
export const useOrderCertifications = sentCall(() => getOrderCertificationsMutationOptions<Error>());
