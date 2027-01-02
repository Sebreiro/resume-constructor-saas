import { Link, useNavigate } from "@tanstack/react-router";
import { useCreateResume } from "@/api";
import { useIsOnPage } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { textLinkClassName } from "@/shared/ui";
import { OpenButton } from "./open-button";
import { ResumeNameForm } from "./resume-name-form";
import { problemCodeOf, toStoredName } from "./resume-problems";
import { ResumeRow } from "./resume-row";
import { newResumeId } from "./resumes-page";
import type { ResumesPage } from "./resumes-page";
import styles from "./resumes-screen.module.css";
import type { NameSaveOptions } from "./use-name-save";

/**
 * The props of {@link ResumeList}.
 */
export interface ResumeListProps {
  /** The page. */
  readonly page: ResumesPage;

  /** Whether the library is known to hold nothing to tick, which the page says when there is no resume. */
  readonly isLibraryEmpty: boolean;
}

/**
 * Gives the function that makes a resume and moves to its page. The move is not held, although the form still holds the
 * name.
 *
 * A server that does not find the library of the page can mean that the browser is signed in to another account now, so
 * the session is asked before anything is said. In another account nothing is said and the app stays: the page leaves
 * with everything of the last account. The same happens when the user signed out meanwhile.
 */
const useCreation = ({ list, openPart, isSameAccount }: ResumesPage): NameSaveOptions["send"] => {
  const create = useCreateResume();
  const navigate = useNavigate();
  const isOnPage = useIsOnPage();

  return async (name, _, latest) => {
    const end = await create({ data: { libraryId: list.libraryId, name } }).catch(async (error: unknown) => {
      if (problemCodeOf(error) === "NotFound" && !(await isSameAccount())) {
        return { kind: "dropped" } as const;
      }
      throw error;
    });
    if (end.kind === "dropped" || !isOnPage()) {
      return { kind: "closed" };
    }
    const { id } = end.item;
    if (toStoredName(latest()) === name) {
      await navigate({ to: "/resumes/$resumeId", params: { resumeId: id }, ignoreBlocker: true });
    } else {
      openPart.become({ spot: "edit", id, typedOn: latest() });
    }
    return { kind: "closed" };
  };
};

/**
 * The button "New resume", or in its place the form it opened.
 */
const NewResume = ({ page }: Pick<ResumeListProps, "page">) => {
  const { t } = useTranslation("resumes");
  const create = useCreation(page);
  const { openPart, closeTo } = page;
  const place = { spot: "add", id: newResumeId } as const;

  if (openPart.part?.spot === "add") {
    return (
      <div className={styles["card"]}>
        <ResumeNameForm
          page={page}
          title={t("list.new")}
          submitText={t("list.create")}
          send={create}
          onClose={() => {
            closeTo(place);
          }}
        />
      </div>
    );
  }
  return (
    <p className={styles["line"]}>
      <OpenButton page={page} place={place} variant="tonal">
        {t("list.new")}
      </OpenButton>
    </p>
  );
};

/**
 * What stands in the place of the card while there is no resume: what a resume is for, or that the library comes first.
 */
const NoResume = ({ isLibraryEmpty }: Pick<ResumeListProps, "isLibraryEmpty">) => {
  const { t } = useTranslation("resumes");

  return isLibraryEmpty ? (
    <>
      <p className={styles["line"]}>{t("list.emptyLibrary")}</p>
      <p className={styles["line"]}>
        <Link to="/library" className={textLinkClassName()}>
          {t("list.toLibrary")}
        </Link>
      </p>
    </>
  ) : (
    <p className={styles["line"]}>{t("list.empty")}</p>
  );
};

/**
 * The list of the resumes with "New resume" above it, because the new one will stand at its top. The resumes stand in
 * one card in the order of the answer, all of them at once.
 *
 * @param props - The page, and what is known of the library.
 * @returns The button or its form, and the card or the sentence in its place.
 */
export const ResumeList = ({ page, isLibraryEmpty }: ResumeListProps) => {
  const { resumes } = page.list;

  return (
    <>
      {resumes.length === 0 ? <NoResume isLibraryEmpty={isLibraryEmpty} /> : null}
      <NewResume page={page} />
      {resumes.length === 0 ? null : (
        <ul className={styles["card"]}>
          {resumes.map((resume) => (
            <ResumeRow key={resume.id} page={page} resume={resume} />
          ))}
        </ul>
      )}
    </>
  );
};
