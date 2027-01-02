import { queryOptions } from "@tanstack/react-query";
import { useEffect } from "react";
import type { ComponentType } from "react";
import { libraryQueryOptions } from "@/api";
import type { LibraryResponseDto } from "@/api";
import { loadFormattedTextEditor } from "@/shared/formatted-text";
import { useTranslation } from "@/shared/i18n";
import {
  AnnouncementRegion,
  LoadBlock,
  SectionLinks,
  useAnnouncement,
  usePageLoad,
  useSectionAddress,
} from "@/shared/page-parts";
import type { Announcement } from "@/shared/page-parts";
import { PageTitle } from "@/shared/ui";
import { CertificationsSection } from "./certifications-section";
import { ContactsPart } from "./contacts-part";
import { EducationSection } from "./education-section";
import { LanguagesSection } from "./languages-section";
import { LibraryPart } from "./library-part";
import styles from "./library-screen.module.css";
import { librarySections } from "./library-sections";
import type { LibrarySection } from "./library-sections";
import { OwnSectionsSection } from "./own-sections-section";
import { ProfilePart } from "./profile-part";
import { ProjectsSection } from "./projects-section";
import { OpenForm } from "./open-form";
import type { PagePartProps } from "./library-page";
import { SkillsSection } from "./skills-section";
import { SummariesSection } from "./summaries-section";
import { useLeavingGuard } from "./use-leaving-guard";
import { useLibraryPage } from "./use-library-page";
import { WorkPart } from "./work-part";

/**
 * The page itself, for the links to its sections and for their addresses.
 */
const libraryRoute = { to: "/library" } as const;

/**
 * The props of {@link LibraryParts}.
 */
interface LibraryPartsProps {
  /** The library of the signed-in user. */
  readonly library: LibraryResponseDto;

  /** Puts a text into the announcement region. */
  readonly announce: Announcement["announce"];

  /** Says that a change was stored and the library could not be read after it. */
  readonly onSavedNotRead: () => void;
}

/**
 * The profile with the contacts inside it.
 */
const ProfileSection = ({ page }: PagePartProps) => {
  const { t } = useTranslation("library");

  return (
    <>
      <ProfilePart page={page} />
      <LibraryPart
        page={page}
        kind="contact"
        heading={t("contacts.heading")}
        empty={page.library.contacts.length > 0 ? undefined : t("contacts.empty")}
      >
        <ContactsPart page={page} />
      </LibraryPart>
    </>
  );
};

/**
 * What stands in each section of the page under its heading and the text of an empty section. Everything else of a
 * section, and its place on the page, is in {@link librarySections}.
 */
const sectionContents: Readonly<Record<LibrarySection["id"], ComponentType<PagePartProps>>> = {
  profile: ProfileSection,
  summaries: SummariesSection,
  experience: WorkPart,
  education: EducationSection,
  skills: SkillsSection,
  languages: LanguagesSection,
  projects: ProjectsSection,
  certifications: CertificationsSection,
  "own-sections": OwnSectionsSection,
};

/**
 * The sections of a library that was loaded, with the links to them above. Each part with nothing in it says so under
 * its heading. What is open on the page is kept here, so it leaves with the library, and the announcement region is
 * emptied then.
 *
 * @param props - The library and the functions that take what a change of it ended with.
 * @returns The links and the sections.
 */
const LibraryParts = ({ library, announce, onSavedNotRead }: LibraryPartsProps) => {
  const { t } = useTranslation("library");
  const page = useLibraryPage(library, { announce, onSavedNotRead });
  useLeavingGuard(page.openPart);

  useEffect(
    () => () => {
      announce("");
    },
    [announce],
  );

  return (
    <>
      <SectionLinks
        sections={librarySections.map(({ id, headingKey }) => ({ id, heading: t(headingKey) }))}
        label={t("sections.label")}
        route={libraryRoute}
      />
      {librarySections.map(({ id, kind, headingKey, emptyKey, hasItems }) => {
        const Content = sectionContents[id];
        return (
          <LibraryPart
            key={id}
            page={page}
            id={id}
            kind={kind}
            heading={t(headingKey)}
            empty={hasItems(page.library) ? undefined : t(emptyKey)}
          >
            <Content page={page} />
          </LibraryPart>
        );
      })}
      <OpenForm page={page} />
    </>
  );
};

/**
 * The load of the code of the editor, as a query, so a failed load is a failure of the page like any other one and is
 * tried again in the same way. The code holds nothing of a user and stays loaded.
 */
const editorQueryOptions = queryOptions({
  queryKey: ["formatted-text-editor"],
  queryFn: async () => {
    await loadFormattedTextEditor();
    return true;
  },
  staleTime: Infinity,
  retry: false,
});

/**
 * Names the account of an answer by the id of its library. The code of the editor belongs to none.
 */
const libraryIdOf = (answer: LibraryResponseDto | boolean | undefined): string | undefined =>
  typeof answer === "object" ? answer.libraryId : undefined;

/**
 * Tells whether a press on an element empties the announcement region of the page: the press of any button does.
 *
 * @param target - The element.
 * @returns Whether it is a button or in one.
 */
export const isAnyButton = (target: Element): boolean => target.closest("button") !== null;

/**
 * The library page at `/library`: its title, one sentence that says how the page works, and under them the links to the
 * sections and the sections of the library of the signed-in user. Until the library is there, and after a load that
 * failed, {@link LoadBlock} stands in the place of both: an empty part always means that the library is empty. With a
 * signed-out answer the page shows the title and the sentence only, and the guard of the route moves a visitor to the
 * sign-in page.
 *
 * The parts are keyed by the id of the library, so another library never gets what a part of the last one holds. The
 * announcement region stands directly after the title in every state of the page.
 *
 * @returns The section with the title, the sentence, and the parts or the load block.
 */
export const LibraryScreen = () => {
  const { t } = useTranslation("library");
  const openAtSection = useSectionAddress({ path: libraryRoute.to, sections: librarySections });
  const { answers, load, onSavedNotRead } = usePageLoad({
    requests: [libraryQueryOptions(), editorQueryOptions],
    accountIdOf: libraryIdOf,
    openAtSection,
  });
  const library = answers?.[0];
  const { announceRef, announce } = useAnnouncement();

  return (
    <section>
      <PageTitle>{t("page.title")}</PageTitle>
      <AnnouncementRegion announceRef={announceRef} emptiesOn={isAnyButton} />
      <p className={styles["sentence"]}>{t("page.sentence")}</p>
      {library === undefined ? null : (
        <LibraryParts key={library.libraryId} library={library} announce={announce} onSavedNotRead={onSavedNotRead} />
      )}
      {library !== undefined || load === undefined ? null : (
        <LoadBlock {...load} loadingText={t("load.loading")} savedText={t("load.savedNotShown")} />
      )}
    </section>
  );
};
