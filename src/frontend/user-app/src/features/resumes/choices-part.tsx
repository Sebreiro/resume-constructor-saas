import { Link } from "@tanstack/react-router";
import { useId, useMemo, useRef } from "react";
import type { ReactNode } from "react";
import { useTranslation } from "@/shared/i18n";
import { useNewest } from "@/shared/page-parts";
import type { ResolvedHead, ResumeChoices, ResumePress } from "@/shared/resume";
import { textLinkClassName } from "@/shared/ui";
import type { ActionWords } from "./choice-actions";
import { ChoiceList } from "./choice-list";
import type { ChoiceDrawing } from "./choice-list";
import { ChoiceSection, HeadedSection } from "./choice-section";
import { boxIdOf, notShownKeys, useChoiceTexts } from "./choice-texts";
import styles from "./choices-part.module.css";
import { NewItemsLine } from "./new-items-line";
import { contactsName } from "./section-names";

/**
 * The name and the location of the person, which every resume shows.
 */
type PersonLines = Pick<ResolvedHead, "name" | "location">;

/**
 * The props of {@link ChoicesPart}.
 */
export interface ChoicesPartProps {
  /** Every item of the library as a choice, from `choicesOf`. */
  readonly choices: ResumeChoices;

  /** The name and the location, from the head of the resolved resume. */
  readonly person: PersonLines;

  /** The links to the sections, which stand over the first one; nothing of them is drawn for an empty library. */
  readonly sectionLinks: ReactNode;

  /** Takes a press in the choices. It may be another function at each drawing. */
  readonly onPress: (press: ResumePress) => void;
}

const LibraryLink = () => {
  const { t } = useTranslation("resumes");

  return (
    <p className={styles["line"]}>
      <Link to="/library" className={textLinkClassName()}>
        {t("composer.toLibrary")}
      </Link>
    </p>
  );
};

/**
 * The lines of the head that have no box, because every resume shows them.
 */
const PersonText = ({ name, location }: PersonLines) => {
  const { t } = useTranslation("resumes");

  return (
    <>
      {name === undefined ? (
        <p className={styles["person"]}>{t("head.noName")}</p>
      ) : (
        <p className={styles["person"]} dir="auto">
          {name}
        </p>
      )}
      {location === undefined ? null : (
        <p className={styles["person"]} dir="auto">
          {location}
        </p>
      )}
    </>
  );
};

type HeadChoicesProps = Pick<ChoicesPartProps, "choices" | "person"> & { readonly drawing: ChoiceDrawing };

const HeadChoices = ({ choices: { contacts }, person, drawing }: HeadChoicesProps) => {
  const { t } = useTranslation("resumes");

  return (
    <HeadedSection address={contactsName.address} heading={t("head.heading")} actions={undefined}>
      <p className={styles["line"]}>{t("head.text")}</p>
      <div className={styles["card"]}>
        <PersonText {...person} />
        {contacts.length === 0 ? null : (
          <div className={styles["contacts"]}>
            <ChoiceList choices={contacts} parentName={undefined} drawing={drawing} />
          </div>
        )}
      </div>
    </HeadedSection>
  );
};

/**
 * Gives the words of the place for actions. They are another object only when the language is another one, so a row
 * that gets them is not drawn again for them.
 */
const useActionWords = (): ActionWords => {
  const { t } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");

  return useMemo(
    () => ({
      moveUp: libraryText("action.moveUp"),
      moveDown: libraryText("action.moveDown"),
      leaveOut: t("new.leaveOut"),
      mark: t("new.mark"),
    }),
    [t, libraryText],
  );
};

/**
 * The region "Choose items" of the composer: every item of the library as a checkbox, in the order of the resume. First
 * the head with the contacts, then section by section. It gets one value and gives one press; what a press does, and
 * which item is shown, is new or can be moved, is no matter of it. No item is folded or left out, so the search of the
 * browser and the headings of a screen reader reach each one. Over the sections stands the line on new items, as soon
 * as there is one, and the links to the sections.
 *
 * An empty library has nothing to tick: then a sentence and the link to the library stand in the place of everything.
 *
 * Its id is the address of the link that leads to it, each section has the one it has on the library page, and an own
 * section has `section-` with its id.
 *
 * @param props - The choices, the lines of the person, the links to the sections, and the function for a press.
 * @returns The region.
 */
export const ChoicesPart = ({ choices, person, sectionLinks, onPress }: ChoicesPartProps) => {
  const { t } = useTranslation("resumes");
  const headingId = useId();
  const headingRef = useRef<HTMLHeadingElement>(null);
  const texts = useChoiceTexts();
  const words = useActionWords();
  const press = useNewest(onPress);
  const drawing = {
    texts,
    sentenceOf: (reason) => t(notShownKeys[reason]),
    words,
    onPress: press,
  } satisfies ChoiceDrawing;

  return (
    <section id="choices" className={styles["region"]} aria-labelledby={headingId}>
      <h2 ref={headingRef} id={headingId} className={styles["heading"]} tabIndex={-1}>
        {t("choices.heading")}
      </h2>
      {choices.isEmpty ? (
        <p className={styles["line"]}>{t("choices.emptyLibrary")}</p>
      ) : (
        <>
          <NewItemsLine
            count={choices.newItemIds.length}
            onFirst={() => {
              document.getElementById(boxIdOf(choices.newItemIds[0] ?? ""))?.focus();
            }}
            onLeaveOutAll={() => {
              headingRef.current?.focus();
              press({ kind: "leaveOutNew" });
            }}
          />
          {sectionLinks}
          <HeadChoices choices={choices} person={person} drawing={drawing} />
          {choices.sections.map((section) => (
            <ChoiceSection
              key={section.kind === "Own" ? section.own.id : section.kind}
              section={section}
              drawing={drawing}
            />
          ))}
          <p className={styles["line"]}>{t("choices.fromLibrary")}</p>
        </>
      )}
      <LibraryLink />
    </section>
  );
};
