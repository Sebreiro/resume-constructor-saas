import { useAddCustomSection, useEditCustomSection } from "@/api";
import type { CustomSectionResponseDto } from "@/api";
import { libraryKinds } from "./library-kinds";
import { oneLineForm } from "./one-line-form";
import type { LineCalls } from "./one-line-form";

const useSectionCalls = (): LineCalls<CustomSectionResponseDto> => {
  const [addSection, editSection] = [useAddCustomSection(), useEditCustomSection()];
  return {
    add: (title, libraryId) => addSection({ data: { libraryId, title } }),
    edit: (title, { id, version }) => editSection({ customSectionId: id, data: { version, title } }),
  };
};

/**
 * The form of a section of the user's own, a new one or a stored one: its title, in the words of the user. Its items
 * are items of their own and stay as they are. After a new section focus goes to its title, because its items come
 * next.
 */
export const OwnSectionForm = oneLineForm({
  place: libraryKinds.ownSection,
  newTitle: "ownSections.new",
  editTitle: "ownSections.edit",
  isHeaded: true,
  field: "title",
  named: (title) => ({ title }),
  textOf: ({ title }) => title,
  label: "field.sectionTitle",
  hint: "hint.sectionTitle",
  required: "sectionTitleRequired",
  useLineCalls: useSectionCalls,
});
