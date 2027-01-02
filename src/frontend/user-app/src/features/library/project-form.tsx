import { useRef } from "react";
import type { RefObject } from "react";
import { useAddProject, useEditProject } from "@/api";
import type { ProjectResponseDto } from "@/api";
import { unsentDatedTextOf, useDatedText } from "./dated-text";
import { useFieldErrorText } from "./field-texts";
import type { ItemFields, ItemKind } from "./item-kind";
import { KindForm } from "./kind-form";
import { libraryKinds } from "./library-kinds";
import type { OpenItemProps } from "./library-page";
import { ProjectFields, projectTexts } from "./project-fields";
import { checkProject, isSameProject, projectFields, projectFormValues, toProjectRequest } from "./project-values";
import type { ProjectField, ProjectFormValues } from "./project-values";
import { ProjectText } from "./project-view";

const useProjectFields = (): ItemFields<ProjectFormValues, ProjectField> => {
  const nameRef: RefObject<HTMLInputElement | null> = useRef(null);
  const linkRef: RefObject<HTMLInputElement | null> = useRef(null);
  const { settle, handleRef, ...dated } = useDatedText();
  const inputs = { name: nameRef, link: linkRef, ...dated.inputs };
  return {
    inputs,
    settle,
    draw: (state, save) => <ProjectFields {...state} inputs={inputs} handleRef={handleRef} onEnter={save} />,
  };
};

const projectKind: ItemKind<ProjectResponseDto, ProjectFormValues, ProjectField> = {
  place: libraryKinds.project,
  fields: projectFields,
  newTitle: "projects.new",
  editTitle: "projects.edit",
  isHeaded: false,
  isWide: true,
  valuesOf: projectFormValues,
  isSame: isSameProject,
  requestOf: (values) => ({ ...toProjectRequest(values), ...unsentDatedTextOf(values) }),
  check: checkProject,
  savedText: (project) => <ProjectText project={project} />,
  useErrorText: () => useFieldErrorText(projectTexts),
  useFields: useProjectFields,
  useCalls: () => {
    const [addProject, editProject] = [useAddProject(), useEditProject()];
    return {
      add: (values, libraryId) => addProject({ data: { libraryId, ...toProjectRequest(values) } }),
      edit: (values, { id, version }) => editProject({ projectId: id, data: { version, ...toProjectRequest(values) } }),
    };
  },
};

/**
 * The form of a project, a new one or a stored one: the name, the link, the dates and the description.
 *
 * @param props - The page and the name of the form.
 * @returns The form.
 */
export const ProjectForm = (props: OpenItemProps) => <KindForm {...props} kind={projectKind} />;
