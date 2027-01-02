import { useAddSkill, useEditSkill } from "@/api";
import type { SkillResponseDto } from "@/api";
import { libraryKinds } from "./library-kinds";
import { oneLineForm } from "./one-line-form";
import { SkillView } from "./skill-view";

/**
 * The form of a skill, a new one of a group or a stored one: one field. What is typed is one skill, also with a comma
 * in it. After a new skill focus goes back to "Add a skill", so the next one needs one key.
 */
export const SkillForm = oneLineForm<SkillResponseDto, "name">({
  place: libraryKinds.skill,
  newTitle: "skill.new",
  editTitle: "skill.edit",
  isHeaded: false,
  field: "name",
  named: (name) => ({ name }),
  textOf: ({ name }) => name,
  label: "field.skill",
  required: "skillRequired",
  savedText: (name) => <SkillView name={name} />,
  useLineCalls: () => {
    const [addSkill, editSkill] = [useAddSkill(), useEditSkill()];
    return {
      add: (name, skillGroupId) => addSkill({ skillGroupId, data: { name } }),
      edit: (name, { id, version }) => editSkill({ skillId: id, data: { version, name } }),
    };
  },
});
