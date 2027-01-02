import { useAddSkillGroup, useEditSkillGroup } from "@/api";
import type { SkillGroupResponseDto } from "@/api";
import { libraryKinds } from "./library-kinds";
import { oneLineForm } from "./one-line-form";

/**
 * The form of a skill group, a new one or a stored one: its name. Its skills are items of their own and stay as they
 * are. After a new group focus goes to its name, because its skills come next.
 */
export const SkillGroupForm = oneLineForm<SkillGroupResponseDto, "name">({
  place: libraryKinds.skillGroup,
  newTitle: "skillGroups.new",
  editTitle: "skillGroups.edit",
  isHeaded: true,
  field: "name",
  named: (name) => ({ name }),
  textOf: ({ name }) => name,
  label: "field.groupName",
  hint: "hint.groupName",
  required: "groupNameRequired",
  useLineCalls: () => {
    const [addGroup, editGroup] = [useAddSkillGroup(), useEditSkillGroup()];
    return {
      add: (name, libraryId) => addGroup({ data: { libraryId, name } }),
      edit: (name, { id, version }) => editGroup({ skillGroupId: id, data: { version, name } }),
    };
  },
});
