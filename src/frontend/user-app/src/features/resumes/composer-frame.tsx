import { Link } from "@tanstack/react-router";
import { useImperativeHandle } from "react";
import type { ReactNode, RefObject } from "react";
import { useTranslation } from "@/shared/i18n";
import { AnnouncementRegion, SectionLinks, useAnnouncement } from "@/shared/page-parts";
import type { ResolvedResume, ResumeChoices, ResumePress } from "@/shared/resume";
import { PageTitle, textLinkClassName } from "@/shared/ui";
import { useChoiceTexts } from "./choice-texts";
import { ChoicesPart } from "./choices-part";
import styles from "./composer-frame.module.css";
import { composerSections } from "./composer-sections";
import { ContentArea } from "./content-area";
import { SaveBar } from "./save-bar";
import { useJoinedAnnouncements, usePressAnnouncements } from "./use-joined-announcements";
import type { JoinedAnnouncements, SaveOutcome } from "./use-joined-announcements";
import { usePressInPlace } from "./use-press-in-place";

/**
 * What the composer shows of a resume that is there.
 */
export interface ComposerValues {
  /** Every item of the library as a choice. An equal value is the same object at the next drawing. */
  readonly choices: ResumeChoices;

  /** What the resume shows. */
  readonly content: ResolvedResume;

  /** What the changes of the resume are doing, from their queue. */
  readonly save: SaveOutcome;

  /** Takes a press in the choices. */
  readonly onPress: (press: ResumePress) => void;

  /** Sends the changes that failed once more. */
  readonly onTryAgain: () => void;

  /** Takes the word that the page was changed elsewhere away. */
  readonly onClose: () => void;
}

/**
 * What stands under the title and its links: the resume, or a node in its place, such as the load block.
 */
export type ComposerBody =
  { readonly kind: "instead"; readonly node: ReactNode } | ({ readonly kind: "loaded" } & ComposerValues);

/**
 * The props of {@link ComposerFrame}.
 */
export interface ComposerFrameProps {
  /** The title of the page: the name of the resume, or a text of the page until the name is known. */
  readonly title: string;

  /** The id of the resume, which stands in the address of the page. */
  readonly resumeId: string;

  /**
   * Takes the function that says a finished text, such as that the page shows newer changes. The text waits half a
   * second with the ones of the presses, and is said once when it comes twice in that time.
   */
  readonly announceRef: RefObject<((text: string) => void) | null>;

  /** What stands under the title and its links. */
  readonly body: ComposerBody;
}

/**
 * No press on the document empties the region: a press that changes nothing leaves it, and only the page knows which
 * one that is.
 */
const emptiesOnNoPress = (): boolean => false;

interface LoadedBodyProps extends ComposerValues {
  readonly resumeId: string;
  readonly announcements: JoinedAnnouncements;
}

const LoadedBody = ({
  resumeId,
  announcements,
  choices,
  content,
  save,
  onPress,
  onTryAgain,
  onClose,
}: LoadedBodyProps) => {
  const { t } = useTranslation("resumes");
  const { headingOf } = useChoiceTexts();
  const { onClickCapture, notePress, keeper } = usePressInPlace(choices);
  const noteForSaying = usePressAnnouncements({ choices, save, announcements });
  const press: ComposerValues["onPress"] = (given) => {
    notePress();
    noteForSaying(given);
    onPress(given);
  };
  const emptyingRegion = (action: () => void) => () => {
    announcements.add([]);
    action();
  };
  const links = (
    <SectionLinks
      sections={composerSections(choices, { head: t("head.heading"), headingOf })}
      label={t("choices.sections")}
      route={{ to: "/resumes/$resumeId", params: { resumeId } }}
    />
  );

  return (
    <>
      <SaveBar
        resumeId={resumeId}
        save={save}
        onTryAgain={emptyingRegion(onTryAgain)}
        onClose={emptyingRegion(onClose)}
      />
      <div className={styles["columns"]}>
        <div onClickCapture={onClickCapture}>
          <ChoicesPart choices={choices} person={content.head} sectionLinks={links} onPress={press} />
        </div>
        <ContentArea resume={content} />
      </div>
      {keeper}
    </>
  );
};

/**
 * The sentence under the title and the links to the two other pages. The address of the list is the beginning of the
 * address of a resume, so its link compares the whole path: it is never marked as the current page here.
 */
const Introduction = () => {
  const { t } = useTranslation("resumes");

  return (
    <>
      <p className={styles["sentence"]}>{t("composer.sentence")}</p>
      <p className={styles["links"]}>
        <Link to="/resumes" activeOptions={{ exact: true }} className={textLinkClassName()}>
          {t("composer.toList")}
        </Link>
        <Link to="/library" className={textLinkClassName()}>
          {t("composer.toLibrary")}
        </Link>
      </p>
    </>
  );
};

/**
 * The page of one resume from given values: it asks for nothing and stores nothing. The title, the announcement region,
 * the sentence and the two links are the same elements while the page waits, after a failure and when the resume is
 * there, so focus on the title stays. Under them stands what the body says: a node, or the bar with what is saved, the
 * choices and the content. From a window width of 960 px the choices and the content stand side by side.
 *
 * A press goes out through one function, and what it changes comes back with the next values. Then the page is put back
 * in its place, and half a second later the region says what the press did beside the press itself.
 *
 * @param props - The title, the id of the resume, the ref for announcements and the body.
 * @returns The page.
 */
export const ComposerFrame = ({ title, resumeId, announceRef, body }: ComposerFrameProps) => {
  const region = useAnnouncement();
  const announcements = useJoinedAnnouncements(region.announce);

  useImperativeHandle(
    announceRef,
    () => (text) => {
      announcements.add([{ about: text, text }]);
    },
    [announcements],
  );

  return (
    <section data-resume-id={resumeId}>
      <PageTitle>
        <bdi>{title}</bdi>
      </PageTitle>
      <AnnouncementRegion announceRef={region.announceRef} emptiesOn={emptiesOnNoPress} />
      <Introduction />
      {body.kind === "instead" ? body.node : <LoadedBody resumeId={resumeId} announcements={announcements} {...body} />}
    </section>
  );
};
