import { queryOptions, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState } from "react";
import type { ComponentType } from "react";
import { dropUserData, libraryQueryOptions, markSessionStale, sessionQueryOptions } from "@/api";
import type { LibraryResponseDto } from "@/api";
import { loadFormattedTextEditor } from "@/shared/formatted-text";
import { useKeptFailure } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { isFocusWith } from "@/shared/page-parts";
import { PageTitle, focusPageTitle } from "@/shared/ui";
import { AnnouncementRegion, useAnnouncement } from "./announcement-region";
import type { Announcement } from "./announcement-region";
import { CertificationsSection } from "./certifications-section";
import { ContactsPart } from "./contacts-part";
import { EducationSection } from "./education-section";
import { LanguagesSection } from "./languages-section";
import { LibraryLoad } from "./library-load";
import type { LibraryLoadProps } from "./library-load";
import { LibraryPart } from "./library-part";
import styles from "./library-screen.module.css";
import { librarySections } from "./library-sections";
import type { LibrarySection } from "./library-sections";
import { OwnSectionsSection } from "./own-sections-section";
import { ProfilePart } from "./profile-part";
import { ProjectsSection } from "./projects-section";
import { OpenForm } from "./open-form";
import type { PagePartProps } from "./library-page";
import { SectionLinks } from "./section-links";
import { SkillsSection } from "./skills-section";
import { SummariesSection } from "./summaries-section";
import { useLeavingGuard } from "./use-leaving-guard";
import { useLibraryPage } from "./use-library-page";
import { useSectionAddress } from "./use-section-address";
import { WorkPart } from "./work-part";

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
      <SectionLinks />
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
 * What {@link useLibraryLoad} gives the page.
 */
interface LibraryLoadState {
  /** The library, once everything the page waits for is there and while it is not known to be old. */
  readonly library: LibraryResponseDto | undefined;

  /** What the load block gets; nothing when a visitor has the page open, for whom nothing is loaded. */
  readonly load: LibraryLoadProps | undefined;

  /**
   * Takes that a change was stored and the library could not be read after it. The library in the cache at that time is
   * the old one, and not the one of the press: another read may have come between. One of another account is not old.
   */
  readonly onSavedNotRead: () => void;
}

/**
 * Asks the session and then the library of the signed-in user, and keeps the library of one account from the page of
 * another one. The page belongs to the library it got first. An answer with another `libraryId` means that another tab
 * of the browser signed in to another account. Then every answer with data of a user is dropped, and the session is
 * asked again; until it has answered, the page counts as not signed in and asks for no library. After that the page
 * belongs to the library it gets next.
 *
 * The library is asked only when the session answer says signed in, so a visitor never triggers a request for one.
 *
 * @returns The two queries, whether a library may be asked, and the library when it is the one of the page.
 */
const useOwnLibrary = () => {
  const queryClient = useQueryClient();
  const session = useQuery(sessionQueryOptions());
  const [libraryId, setLibraryId] = useState<string>();
  const [oldAnswerAt, setOldAnswerAt] = useState<number>();
  const isSignedIn = session.data?.state === "SignedIn" && session.dataUpdatedAt !== oldAnswerAt;
  const library = useQuery({ ...libraryQueryOptions(), enabled: isSignedIn });
  const answeredId = isSignedIn ? library.data?.libraryId : undefined;
  const isAnother = libraryId !== undefined && answeredId !== undefined && answeredId !== libraryId;

  if (isAnother) {
    setOldAnswerAt(session.dataUpdatedAt);
    setLibraryId(undefined);
  } else if (libraryId === undefined && answeredId !== undefined) {
    setLibraryId(answeredId);
  }

  useEffect(() => {
    if (oldAnswerAt !== undefined) {
      dropUserData(queryClient);
      void markSessionStale(queryClient);
    }
  }, [oldAnswerAt, queryClient]);

  return { session, library, isSignedIn, own: library.isSuccess && !isAnother ? library.data : undefined };
};

/**
 * Loads what the library page needs: the session, and for a signed-in answer the library together with the code of
 * the editor, so a form opens without a wait. Everything counts as one load, with one failure: the failure stays while
 * it is asked again, through a wait for the session and the one for the library after it. A library whose last read
 * failed is not given out, because its rows may be old, and neither is one from before a change that was stored.
 *
 * "Try again" asks only what failed. When everything is there after it, keyboard focus goes to the title of the page,
 * because the button has left; a first load moves no focus. A read that failed after a stored change says so until a
 * library was read, however often that is tried again. Focus also goes to the title when a library leaves the
 * page, because an open form or a button that had it is gone. An address with a section has a place of its own for the
 * first library of a visit: see {@link useSectionAddress}. Focus that the user put into something else, such as the
 * header, is left there.
 *
 * @returns The library and what the load block gets.
 */
const useLibraryLoad = (): LibraryLoadState => {
  const queryClient = useQueryClient();
  const { session, library, isSignedIn, own } = useOwnLibrary();
  const editor = useQuery({ ...editorQueryOptions, enabled: isSignedIn });
  const [savedAfter, setSavedAfter] = useState<number>();
  const waitsForTitleRef = useRef(false);
  const wasShownRef = useRef(false);
  const openAtSection = useSectionAddress();

  const requests = isSignedIn ? [library, editor] : [session];
  const isAsking = requests.some(({ fetchStatus }) => fetchStatus !== "idle");
  const failure = useKeptFailure(requests.find(({ error }) => error !== null)?.error ?? null, isAsking);
  const isChangeSaved = savedAfter === library.dataUpdatedAt;
  const shown = isSignedIn && editor.isSuccess && !isChangeSaved ? own : undefined;
  const isShown = shown !== undefined;

  useEffect(() => {
    const isAtSection = isShown && openAtSection();
    const needsTitle = isShown ? waitsForTitleRef.current : wasShownRef.current;
    if (needsTitle && !isAtSection && isFocusWith()) {
      focusPageTitle();
    }
    waitsForTitleRef.current &&= !isShown;
    wasShownRef.current = isShown;
  }, [isShown, openAtSection]);

  const onTryAgain = (): void => {
    if (isAsking) {
      return;
    }
    waitsForTitleRef.current = true;
    requests.filter(({ isError }) => isError).forEach(({ refetch }) => void refetch({ cancelRefetch: false }));
  };

  const failedTimes = [session, library, editor].reduce((sum, { errorUpdateCount }) => sum + errorUpdateCount, 0);

  return {
    library: shown,
    load:
      session.data?.state === "SignedOut" ? undefined : { failure, failedTimes, isAsking, onTryAgain, isChangeSaved },
    onSavedNotRead: () => {
      const now = queryClient.getQueryState(libraryQueryOptions().queryKey);
      if (now?.data?.libraryId === library.data?.libraryId) {
        setSavedAfter(now?.dataUpdatedAt);
      }
    },
  };
};

/**
 * The library page at `/library`: its title, one sentence that says how the page works, and under them the links to the
 * sections and the sections of the library of the signed-in user. Until the library is there, and after a load that
 * failed, {@link LibraryLoad} stands in the place of both: an empty part always means that the library is empty. With a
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
  const { library, load, onSavedNotRead } = useLibraryLoad();
  const { announceRef, announce } = useAnnouncement();

  return (
    <section>
      <PageTitle>{t("page.title")}</PageTitle>
      <AnnouncementRegion announceRef={announceRef} />
      <p className={styles["sentence"]}>{t("page.sentence")}</p>
      {library === undefined ? null : (
        <LibraryParts key={library.libraryId} library={library} announce={announce} onSavedNotRead={onSavedNotRead} />
      )}
      {library !== undefined || load === undefined ? null : <LibraryLoad {...load} />}
    </section>
  );
};
