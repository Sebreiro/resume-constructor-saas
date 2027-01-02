import { useQueryClient } from "@tanstack/react-query";
import { useRef } from "react";
import { resumeQueryOptions, resumesQueryOptions } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { LoadBlock } from "@/shared/page-parts";
import { ComposerFrame } from "./composer-frame";
import type { ComposerBody } from "./composer-frame";
import { GonePage } from "./gone-page";
import { useComposerLoad, useStoredAnswers } from "./use-composer-load";
import { useResumeChanges } from "./use-resume-changes";

/**
 * The props of {@link ComposerScreen}.
 */
export interface ComposerScreenProps {
  /** The id of the resume, as the address of the page holds it. It does not prove that there is such a resume. */
  readonly resumeId: string;
}

/**
 * Gives the name that the app knows before the resume was read: the one in the list the user came from, which may be
 * newer, else the one of the last visit.
 */
const useKnownName = (resumeId: string): string | undefined => {
  const queryClient = useQueryClient();
  const list = queryClient.getQueryData(resumesQueryOptions().queryKey);
  const listed = list?.resumes.find(({ id }) => id === resumeId);
  return (listed ?? queryClient.getQueryData(resumeQueryOptions(resumeId).queryKey))?.name;
};

/**
 * The page of one resume at `/resumes/$resumeId`: every item of the library as a choice, and beside it what the resume
 * shows. A tick and a move are on the page at once and are saved without a button.
 *
 * It reads the library and the resume when it opens, when the browser shows the tab again, and after a change that was
 * refused: see {@link useComposerLoad}. What it shows comes out of {@link useResumeChanges}, where each press goes in.
 * Until everything is there, and after a load that failed, the load block stands in the place of the choices and the
 * content, under the same title and links. A resume that is not there has a page of its own: {@link GonePage}.
 *
 * @param props - The id of the resume.
 * @returns The page.
 */
export const ComposerScreen = ({ resumeId }: ComposerScreenProps) => {
  const { t } = useTranslation("resumes");
  const announceRef = useRef<((text: string) => void) | null>(null);
  const stored = useStoredAnswers(resumeId);
  const { shown, ...changes } = useResumeChanges({ resumeId, stored, announceRef });
  const { isShown, isGone, load } = useComposerLoad({ resumeId, stored, choices: shown?.choices });
  const knownName = useKnownName(resumeId);

  if (isGone) {
    return <GonePage />;
  }
  const loading = load === undefined ? null : <LoadBlock {...load} loadingText={t("composer.loading")} />;
  const body: ComposerBody =
    isShown && shown !== undefined
      ? { kind: "loaded", choices: shown.choices, content: shown.content, ...changes }
      : { kind: "instead", node: loading };

  return (
    <ComposerFrame
      title={(isShown ? shown?.resume.name : knownName) ?? t("composer.title")}
      resumeId={resumeId}
      announceRef={announceRef}
      body={body}
    />
  );
};
