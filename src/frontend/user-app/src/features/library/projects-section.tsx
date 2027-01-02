import { useDeleteProject, useOrderProjects } from "@/api";
import type { ProjectResponseDto } from "@/api";
import { isolatedName, useTranslation } from "@/shared/i18n";
import { ProjectDetails } from "@/shared/library-view";
import { ItemSection } from "./item-section";
import type { PagePartProps } from "./library-page";
import type { ListKind } from "./list-kind";

const projectList: ListKind<ProjectResponseDto> = {
  kind: "project",
  look: "headed",
  textOf: (project) => <ProjectDetails project={project} />,
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("projects.add"),
      nameOf: ({ name }) => name,
      questionOf: ({ name }) => t("delete.item", { name: isolatedName(name) }),
      confirmText: t("delete.confirmProject"),
    };
  },
  useListCalls: () => {
    const [deleteProject, orderProjects] = [useDeleteProject(), useOrderProjects()];
    return {
      remove: (projectId, params) => deleteProject({ projectId, params }),
      order: (data) => orderProjects({ data }),
    };
  },
};

/**
 * What stands under the heading "Projects": one card with every project in the order of the user, and after it "Add a
 * project", where the new one will be.
 *
 * @param props - The page.
 * @returns The list, and the button or the form.
 */
export const ProjectsSection = ({ page }: PagePartProps) => (
  <ItemSection page={page} kind={projectList} items={page.library.projects} />
);
