import {
  getAddCustomItemMutationOptions,
  getAddCustomSectionMutationOptions,
  getAddSkillGroupMutationOptions,
  getAddSkillMutationOptions,
  getDeleteCustomItemMutationOptions,
  getDeleteCustomSectionMutationOptions,
  getDeleteSkillGroupMutationOptions,
  getDeleteSkillMutationOptions,
  getEditCustomItemMutationOptions,
  getEditCustomSectionMutationOptions,
  getEditSkillGroupMutationOptions,
  getEditSkillMutationOptions,
  getOrderCustomItemsMutationOptions,
  getOrderCustomSectionsMutationOptions,
  getOrderSkillGroupsMutationOptions,
  getOrderSkillsMutationOptions,
} from "./generated/endpoints/library/library";
import { libraryCall, sentCall } from "./library-call";

export type { CustomItemResponseDto } from "./generated/model/custom-item-response-dto.zod";
export type { CustomSectionResponseDto } from "./generated/model/custom-section-response-dto.zod";
export type { SkillGroupResponseDto } from "./generated/model/skill-group-response-dto.zod";
export type { SkillResponseDto } from "./generated/model/skill-response-dto.zod";

/**
 * The call of the `addSkillGroup` operation, as a function whose argument is `{ data }` with the id of the library on
 * the page and the values. The new skill group goes to the end of the list. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useAddSkillGroup = libraryCall(() => getAddSkillGroupMutationOptions<Error>());

/**
 * The call of the `editSkillGroup` operation, as a function whose argument is `{ skillGroupId, data }` with the version
 * the user saw and its name. Its skills stay as they are. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useEditSkillGroup = libraryCall(() => getEditSkillGroupMutationOptions<Error>());

/**
 * The call of the `deleteSkillGroup` operation, which also deletes the skills of the group, as a function whose
 * argument is `{ skillGroupId, params }` with the version the user saw. It ends as `useDeleteContact` does.
 *
 * @returns The function.
 */
export const useDeleteSkillGroup = libraryCall(() => getDeleteSkillGroupMutationOptions<Error>());

/**
 * The call of the `orderSkillGroups` operation, as a function whose argument is `{ data }` with the ids of every skill
 * group in the new order. It ends as `useOrderContacts` does.
 *
 * @returns The function.
 */
export const useOrderSkillGroups = sentCall(() => getOrderSkillGroupsMutationOptions<Error>());

/**
 * The call of the `addSkill` operation, as a function whose argument is `{ skillGroupId, data }` with the group and the
 * values. The new skill goes to the end of the group. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useAddSkill = libraryCall(() => getAddSkillMutationOptions<Error>());

/**
 * The call of the `editSkill` operation, as a function whose argument is `{ skillId, data }` with the version the user
 * saw and its name. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useEditSkill = libraryCall(() => getEditSkillMutationOptions<Error>());

/**
 * The call of the `deleteSkill` operation, as a function whose argument is `{ skillId, params }` with the version the
 * user saw. It ends as `useDeleteContact` does.
 *
 * @returns The function.
 */
export const useDeleteSkill = libraryCall(() => getDeleteSkillMutationOptions<Error>());

/**
 * The call of the `orderSkills` operation, as a function whose argument is `{ skillGroupId, data }` with the group and
 * the ids of all its skills in the new order. It ends as `useOrderContacts` does.
 *
 * @returns The function.
 */
export const useOrderSkills = sentCall(() => getOrderSkillsMutationOptions<Error>());

/**
 * The call of the `addCustomSection` operation, as a function whose argument is `{ data }` with the id of the library
 * on the page and the values. The new own section goes to the end of the list. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useAddCustomSection = libraryCall(() => getAddCustomSectionMutationOptions<Error>());

/**
 * The call of the `editCustomSection` operation, as a function whose argument is `{ customSectionId, data }` with the
 * version the user saw and its title. Its items stay as they are. It ends as `useSaveProfile` does.
 *
 * @returns The function.
 */
export const useEditCustomSection = libraryCall(() => getEditCustomSectionMutationOptions<Error>());

/**
 * The call of the `deleteCustomSection` operation, which also deletes the items of the section, as a function whose
 * argument is `{ customSectionId, params }` with the version the user saw. It ends as `useDeleteContact` does.
 *
 * @returns The function.
 */
export const useDeleteCustomSection = libraryCall(() => getDeleteCustomSectionMutationOptions<Error>());

/**
 * The call of the `orderCustomSections` operation, as a function whose argument is `{ data }` with the ids of every own
 * section in the new order. It ends as `useOrderContacts` does.
 *
 * @returns The function.
 */
export const useOrderCustomSections = sentCall(() => getOrderCustomSectionsMutationOptions<Error>());

/**
 * The call of the `addCustomItem` operation, as a function whose argument is `{ customSectionId, data }` with the
 * section and the values. The new item of an own section goes to the end of the section. It ends as `useSaveProfile`
 * does.
 *
 * @returns The function.
 */
export const useAddCustomItem = libraryCall(() => getAddCustomItemMutationOptions<Error>());

/**
 * The call of the `editCustomItem` operation, as a function whose argument is `{ customItemId, data }` with the version
 * the user saw and every value: a subtitle, a date or a text that is left out is removed. It ends as `useSaveProfile`
 * does.
 *
 * @returns The function.
 */
export const useEditCustomItem = libraryCall(() => getEditCustomItemMutationOptions<Error>());

/**
 * The call of the `deleteCustomItem` operation, as a function whose argument is `{ customItemId, params }` with the
 * version the user saw. It ends as `useDeleteContact` does.
 *
 * @returns The function.
 */
export const useDeleteCustomItem = libraryCall(() => getDeleteCustomItemMutationOptions<Error>());

/**
 * The call of the `orderCustomItems` operation, as a function whose argument is `{ customSectionId, data }` with the
 * section and the ids of all its items in the new order. It ends as `useOrderContacts` does.
 *
 * @returns The function.
 */
export const useOrderCustomItems = sentCall(() => getOrderCustomItemsMutationOptions<Error>());
